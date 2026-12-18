using Microsoft.Extensions.Logging;
using OrchardCore.Modules;
using PV.GoogleSearchConsoleModule.SeoTasks.Indexes;
using PV.GoogleSearchConsoleModule.SeoTasks.Models;
using YesSql;

namespace PV.GoogleSearchConsoleModule.SeoTasks.Services
{
    /// <summary>
    /// Zámek přepočtu SEO úkolů (singleton tenantu): ruční přepočet a úloha na pozadí neběží současně.
    /// </summary>
    public sealed class SeoTaskCoordinator : IDisposable
    {
        /// <summary>Zámek.</summary>
        internal SemaphoreSlim Lock { get; } = new(1, 1);

        /// <inheritdoc/>
        public void Dispose() => Lock.Dispose();
    }

    /// <summary>
    /// Filtr seznamu úkolů.
    /// </summary>
    /// <param name="Status">Stav, nebo <c>null</c> = všechny.</param>
    /// <param name="Source">Zdroj, nebo <c>null</c> = všechny.</param>
    /// <param name="Severity">Závažnost, nebo <c>null</c> = všechny.</param>
    /// <param name="Search">Hledaný text v adrese nebo názvu stránky, nebo <c>null</c>.</param>
    public sealed record SeoTaskFilter(SeoTaskStatus? Status, SeoTaskSource? Source, SeoTaskSeverity? Severity, string? Search);

    /// <summary>
    /// Počty úkolů.
    /// </summary>
    /// <param name="OpenBySeverity">Otevřené úkoly podle závažnosti.</param>
    /// <param name="OpenBySource">Otevřené úkoly podle zdroje.</param>
    /// <param name="Resolved">Vyřešené úkoly.</param>
    /// <param name="Ignored">Ignorované úkoly.</param>
    public sealed record SeoTaskCounts(
        IReadOnlyDictionary<SeoTaskSeverity, int> OpenBySeverity,
        IReadOnlyDictionary<SeoTaskSource, int> OpenBySource,
        int Resolved,
        int Ignored)
    {
        /// <summary>Počet otevřených úkolů.</summary>
        public int Open => OpenBySeverity.Values.Sum();
    }

    /// <summary>
    /// Výsledek přepočtu.
    /// </summary>
    /// <param name="Created">Nově založené úkoly.</param>
    /// <param name="Reopened">Znovu otevřené úkoly (problém trvá, i když byl úkol označený jako vyřešený).</param>
    /// <param name="Resolved">Automaticky vyřešené úkoly (problém zmizel).</param>
    public sealed record SeoTaskRefreshResult(int Created, int Reopened, int Resolved);

    /// <summary>
    /// SEO úkoly: přepočet z problémů zdrojů, změna stavu uživatelem, dotazy a stav se skóre.
    /// </summary>
    public sealed class SeoTaskService
    {
        /// <summary>Jak často se úkoly přepočítávají na pozadí.</summary>
        public static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(6);

        /// <summary>Za jak dlouho se smažou vyřešené úkoly, jejichž problém se už neobjevil.</summary>
        public static readonly TimeSpan ResolvedRetention = TimeSpan.FromDays(180);

        /// <summary>Kolik úkolů se při přepočtu načítá najednou.</summary>
        private const int BatchSize = 500;

        private readonly ISession _session;
        private readonly SeoTaskCollector _collector;
        private readonly SeoTaskCoordinator _coordinator;
        private readonly IClock _clock;
        private readonly ILogger<SeoTaskService> _logger;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="session">YesSql session.</param>
        /// <param name="collector">Sběr problémů.</param>
        /// <param name="coordinator">Zámek přepočtu.</param>
        /// <param name="clock">Hodiny.</param>
        /// <param name="logger">Logger.</param>
        public SeoTaskService(ISession session, SeoTaskCollector collector, SeoTaskCoordinator coordinator, IClock clock, ILogger<SeoTaskService> logger)
        {
            _session = session;
            _collector = collector;
            _coordinator = coordinator;
            _clock = clock;
            _logger = logger;
        }

        /// <summary>
        /// Načte stav (jediný dokument), nebo vytvoří nový.
        /// </summary>
        /// <returns>Stav.</returns>
        public async Task<SeoTaskState> LoadStateAsync()
            => await _session.Query<SeoTaskState>().FirstOrDefaultAsync() ?? new SeoTaskState();

        /// <summary>
        /// Zda je čas na přepočet na pozadí (od posledního uplynulo <see cref="RefreshInterval"/>).
        /// </summary>
        /// <returns><c>true</c>, když se má přepočítat.</returns>
        public async Task<bool> IsDueAsync()
        {
            var state = await LoadStateAsync();
            return state.LastRefreshUtc == null || state.LastRefreshUtc.Value + RefreshInterval <= _clock.UtcNow;
        }

        /// <summary>
        /// Přepočítá úkoly: nové problémy založí, u existujících aktualizuje návštěvnost a dopad, úkol označený jako
        /// vyřešený znovu otevře, když problém trvá, a otevřený úkol vyřeší, když problém zmizel. Ignorované úkoly
        /// stav nemění. Úkoly zdrojů, které nejsou k dispozici, zůstanou beze změny. Spočítá SEO skóre.
        /// </summary>
        /// <param name="wait">Jak dlouho čekat na zámek (úloha na pozadí nečeká).</param>
        /// <returns>Výsledek, nebo <c>null</c>, když už přepočet běží.</returns>
        public async Task<SeoTaskRefreshResult?> RefreshAsync(TimeSpan wait)
        {
            if (!await _coordinator.Lock.WaitAsync(wait))
            {
                return null;
            }

            try
            {
                return await RefreshCoreAsync();
            }
            finally
            {
                _coordinator.Lock.Release();
            }
        }

        /// <summary>
        /// Změní stav úkolu (uživatel).
        /// </summary>
        /// <param name="id">Id dokumentu úkolu.</param>
        /// <param name="status">Nový stav.</param>
        /// <param name="userName">Uživatel.</param>
        /// <returns><c>true</c>, když úkol existuje.</returns>
        public async Task<bool> SetStatusAsync(long id, SeoTaskStatus status, string? userName)
        {
            var task = await _session.GetAsync<SeoTask>(id);
            if (task == null)
            {
                return false;
            }

            task.Status = status;
            task.Reopened = false;
            task.AutoResolved = false;
            task.ResolvedUtc = status == SeoTaskStatus.Resolved ? _clock.UtcNow : null;
            task.StatusChangedUtc = _clock.UtcNow;
            task.StatusChangedBy = userName;
            await _session.SaveAsync(task);
            await _session.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Úkoly podle filtru seřazené podle dopadu.
        /// </summary>
        /// <param name="filter">Filtr.</param>
        /// <param name="skip">Kolik přeskočit.</param>
        /// <param name="take">Kolik vrátit.</param>
        /// <returns>Úkoly a celkový počet.</returns>
        public async Task<(List<SeoTask> Items, int Total)> GetTasksAsync(SeoTaskFilter filter, int skip, int take)
        {
            var query = _session.Query<SeoTask, SeoTaskIndex>();
            if (filter.Status is { } status)
            {
                var value = (int)status;
                query = query.Where(x => x.Status == value);
            }

            if (filter.Source is { } source)
            {
                var value = (int)source;
                query = query.Where(x => x.Source == value);
            }

            if (filter.Severity is { } severity)
            {
                var value = (int)severity;
                query = query.Where(x => x.Severity == value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(x => x.Url.Contains(text) || x.PageTitle!.Contains(text));
            }

            var total = await query.CountAsync();
            var items = (await query.OrderByDescending(x => x.Impact).ThenBy(x => x.Id).Skip(skip).Take(take).ListAsync()).ToList();
            return (items, total);
        }

        /// <summary>
        /// Počty úkolů podle stavu, závažnosti a zdroje (čte jen index).
        /// </summary>
        /// <returns>Počty.</returns>
        public async Task<SeoTaskCounts> GetCountsAsync()
        {
            var open = (int)SeoTaskStatus.Open;
            var rows = await _session.QueryIndex<SeoTaskIndex>(x => x.Status == open).ListAsync();
            var bySeverity = Enum.GetValues<SeoTaskSeverity>().ToDictionary(s => s, s => rows.Count(r => r.Severity == (int)s));
            var bySource = Enum.GetValues<SeoTaskSource>().ToDictionary(s => s, s => rows.Count(r => r.Source == (int)s));

            var resolved = (int)SeoTaskStatus.Resolved;
            var ignored = (int)SeoTaskStatus.Ignored;
            return new SeoTaskCounts(
                bySeverity,
                bySource,
                await _session.QueryIndex<SeoTaskIndex>(x => x.Status == resolved).CountAsync(),
                await _session.QueryIndex<SeoTaskIndex>(x => x.Status == ignored).CountAsync());
        }

        /// <summary>
        /// Vlastní přepočet (volající drží zámek).
        /// </summary>
        /// <returns>Výsledek.</returns>
        private async Task<SeoTaskRefreshResult> RefreshCoreAsync()
        {
            var now = _clock.UtcNow;
            var collection = await _collector.CollectAsync();
            var (traffic, trafficFailed) = await _collector.LoadTrafficAsync();

            // Jeden problém může audit nahlásit u stejné adresy víckrát (např. více rozbitých odkazů): stačí první.
            var problems = new Dictionary<string, SeoTaskProblem>(StringComparer.Ordinal);
            foreach (var problem in collection.Problems)
            {
                problems.TryAdd(problem.Key, problem);
            }

            int created = 0, reopened = 0, resolved = 0;
            var toDelete = new List<SeoTask>();

            foreach (var source in collection.CollectedSources)
            {
                var sourceValue = (int)source;
                for (var skip = 0; ; skip += BatchSize)
                {
                    var tasks = (await _session.Query<SeoTask, SeoTaskIndex>(x => x.Source == sourceValue)
                        .OrderBy(x => x.Id)
                        .Skip(skip)
                        .Take(BatchSize)
                        .ListAsync()).ToList();

                    foreach (var task in tasks)
                    {
                        if (problems.Remove(task.Key, out var problem))
                        {
                            var changed = Apply(task, problem, traffic, trafficFailed);
                            if (task.Status == SeoTaskStatus.Resolved)
                            {
                                task.Status = SeoTaskStatus.Open;
                                task.Reopened = !task.AutoResolved;
                                task.AutoResolved = false;
                                task.ResolvedUtc = null;
                                reopened++;
                                changed = true;
                            }

                            if (changed)
                            {
                                await _session.SaveAsync(task);
                            }
                        }
                        else if (task.Status == SeoTaskStatus.Open)
                        {
                            task.Status = SeoTaskStatus.Resolved;
                            task.AutoResolved = true;
                            task.Reopened = false;
                            task.ResolvedUtc = now;
                            resolved++;
                            await _session.SaveAsync(task);
                        }
                        else if (task.Status == SeoTaskStatus.Resolved && task.ResolvedUtc + ResolvedRetention < now)
                        {
                            toDelete.Add(task);
                        }
                    }

                    await _session.SaveChangesAsync();
                    if (tasks.Count < BatchSize)
                    {
                        break;
                    }
                }
            }

            foreach (var problem in problems.Values)
            {
                var task = new SeoTask
                {
                    Key = problem.Key,
                    Source = problem.Source,
                    Code = problem.Code,
                    Url = problem.Url,
                    Status = SeoTaskStatus.Open,
                    FirstSeenUtc = now,
                };
                Apply(task, problem, traffic, trafficFailed);
                await _session.SaveAsync(task);
                if (++created % BatchSize == 0)
                {
                    await _session.SaveChangesAsync();
                }
            }

            foreach (var task in toDelete)
            {
                _session.Delete(task);
            }

            var state = await LoadStateAsync();
            state.LastRefreshUtc = now;
            state.AuditScore = collection.AuditScore;
            state.AuditRunUtc = collection.AuditRunUtc;
            state.IndexedPercent = collection.IndexedPercent;
            state.IndexingInspected = collection.IndexingInspected;
            state.SpeedScore = collection.SpeedScore;
            state.SpeedMeasured = collection.SpeedMeasured;
            state.TrafficLoaded = traffic != null && !trafficFailed;
            state.TrafficFailed = trafficFailed;
            state.Score = SeoTaskScoring.Combine(state.AuditScore, state.IndexedPercent, state.SpeedScore);
            AddHistory(state, now);
            await _session.SaveAsync(state);
            await _session.SaveChangesAsync();

            _logger.LogInformation(
                "SEO úkoly přepočítány: nové {Created}, znovu otevřené {Reopened}, vyřešené {Resolved}, smazané {Deleted}, skóre {Score}",
                created, reopened, resolved, toDelete.Count, state.Score);

            return new SeoTaskRefreshResult(created, reopened, resolved);
        }

        /// <summary>
        /// Přenese údaje problému a návštěvnost do úkolu.
        /// </summary>
        /// <param name="task">Úkol.</param>
        /// <param name="problem">Problém.</param>
        /// <param name="traffic">Návštěvnost podle klíče adresy; <c>null</c> = Search Console není nastavená.</param>
        /// <param name="trafficFailed">Návštěvnost se nenačetla (ponechá se předchozí).</param>
        /// <returns><c>true</c>, když se úkol změnil.</returns>
        private static bool Apply(SeoTask task, SeoTaskProblem problem, Dictionary<string, (int Clicks, int Impressions)>? traffic, bool trafficFailed)
        {
            var (clicks, impressions) = (task.Clicks, task.Impressions);
            if (!trafficFailed)
            {
                (clicks, impressions) = traffic != null && SeoTaskScoring.TrafficKey(problem.Url) is { } key && traffic.TryGetValue(key, out var value)
                    ? value
                    : (0, 0);
            }

            var impact = SeoTaskScoring.GetImpact(problem.Severity, impressions);
            var changed = task.Severity != problem.Severity
                || task.Clicks != clicks
                || task.Impressions != impressions
                || task.Impact != impact
                || task.PageTitle != problem.PageTitle
                || task.ContentItemId != problem.ContentItemId
                || task.AuditRunId != problem.AuditRunId
                || task.CoverageState != problem.CoverageState
                || task.Strategy != problem.Strategy
                || task.PerformanceScore != problem.PerformanceScore
                || task.FieldCategory != problem.FieldCategory
                || task.AuditIssue?.Detail != problem.AuditIssue?.Detail
                || task.AuditIssue?.Related != problem.AuditIssue?.Related;

            task.Severity = problem.Severity;
            task.Clicks = clicks;
            task.Impressions = impressions;
            task.Impact = impact;
            task.PageTitle = problem.PageTitle;
            task.ContentItemId = problem.ContentItemId;
            task.AuditIssue = problem.AuditIssue;
            task.AuditRunId = problem.AuditRunId;
            task.CoverageState = problem.CoverageState;
            task.Strategy = problem.Strategy;
            task.PerformanceScore = problem.PerformanceScore;
            task.FieldCategory = problem.FieldCategory;
            return changed;
        }

        /// <summary>
        /// Zapíše skóre do historie (jeden bod za den, starší body nad <see cref="SeoTaskState.MaxHistory"/> se zahodí).
        /// </summary>
        /// <param name="state">Stav.</param>
        /// <param name="now">Čas přepočtu (UTC).</param>
        private static void AddHistory(SeoTaskState state, DateTime now)
        {
            if (state.Score is not { } score)
            {
                return;
            }

            var day = now.Date;
            if (state.History.Count > 0 && state.History[^1].DateUtc == day)
            {
                state.History[^1].Score = score;
            }
            else
            {
                state.History.Add(new SeoScorePoint { DateUtc = day, Score = score });
            }

            if (state.History.Count > SeoTaskState.MaxHistory)
            {
                state.History.RemoveRange(0, state.History.Count - SeoTaskState.MaxHistory);
            }
        }
    }
}
