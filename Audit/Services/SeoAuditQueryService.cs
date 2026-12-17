using OrchardCore.Modules;
using PV.GoogleSearchConsoleModule.Audit.Indexes;
using PV.GoogleSearchConsoleModule.Audit.Models;
using YesSql;
using YesSql.Services;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Filtr výsledků stránek v detailu běhu.
    /// </summary>
    public enum SeoAuditPageFilter
    {
        /// <summary>Všechny adresy.</summary>
        All,

        /// <summary>Stav 2xx.</summary>
        Success,

        /// <summary>Přesměrování (3xx).</summary>
        Redirects,

        /// <summary>Chyby klienta (4xx, např. 404).</summary>
        ClientErrors,

        /// <summary>Chyby serveru (5xx).</summary>
        ServerErrors,

        /// <summary>Nenačtené adresy (chyba spojení, vypršení času).</summary>
        Failed,

        /// <summary>Adresy zakázané v <c>robots.txt</c>.</summary>
        Blocked,

        /// <summary>Adresy jen ze sitemapy, na které nevede žádný procházený odkaz.</summary>
        SitemapOnly,
    }

    /// <summary>
    /// Čtení běhů a výsledků SEO auditu pro administraci.
    /// </summary>
    public sealed class SeoAuditQueryService
    {
        private readonly ISession _session;
        private readonly SeoAuditCoordinator _coordinator;
        private readonly IClock _clock;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="session">Session YesSql.</param>
        /// <param name="coordinator">Stav běžícího auditu.</param>
        /// <param name="clock">Hodiny.</param>
        public SeoAuditQueryService(ISession session, SeoAuditCoordinator coordinator, IClock clock)
        {
            _session = session;
            _coordinator = coordinator;
            _clock = clock;
        }

        /// <summary>
        /// Vrátí poslední běhy (nejnovější první).
        /// </summary>
        /// <param name="take">Počet běhů.</param>
        /// <returns>Běhy.</returns>
        public async Task<IReadOnlyList<SeoAuditRun>> GetRunsAsync(int take)
            => (await _session.Query<SeoAuditRun, SeoAuditRunIndex>()
                .OrderByDescending(x => x.StartedUtc)
                .Take(take)
                .ListAsync()).ToList();

        /// <summary>
        /// Vrátí běh podle identifikátoru.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <returns>Běh, nebo <c>null</c>.</returns>
        public Task<SeoAuditRun?> GetRunAsync(string runId)
            => _session.Query<SeoAuditRun, SeoAuditRunIndex>(x => x.RunId == runId).FirstOrDefaultAsync()!;

        /// <summary>
        /// Vrátí stránku výsledků běhu.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <param name="filter">Filtr stavu.</param>
        /// <param name="search">Hledaný text v adrese.</param>
        /// <param name="skip">Počet přeskočených výsledků.</param>
        /// <param name="take">Počet výsledků.</param>
        /// <returns>Výsledky (v pořadí procházení) a jejich celkový počet.</returns>
        public async Task<(IReadOnlyList<SeoAuditPage> Items, int Total)> GetPagesAsync(
            string runId, SeoAuditPageFilter filter, string? search, int skip, int take)
        {
            var query = _session.Query<SeoAuditPage, SeoAuditPageIndex>(x => x.RunId == runId);

            query = filter switch
            {
                SeoAuditPageFilter.Success => query.Where(x => x.StatusCode >= 200 && x.StatusCode < 300),
                SeoAuditPageFilter.Redirects => query.Where(x => x.StatusCode >= 300 && x.StatusCode < 400),
                SeoAuditPageFilter.ClientErrors => query.Where(x => x.StatusCode >= 400 && x.StatusCode < 500),
                SeoAuditPageFilter.ServerErrors => query.Where(x => x.StatusCode >= 500),
                SeoAuditPageFilter.Failed => query.Where(x => x.StatusCode == 0 && !x.BlockedByRobots),
                SeoAuditPageFilter.Blocked => query.Where(x => x.BlockedByRobots),
                SeoAuditPageFilter.SitemapOnly => query.Where(x => x.Depth < 0),
                _ => query,
            };

            if (!string.IsNullOrWhiteSpace(search))
            {
                var text = search.Trim();
                query = query.Where(x => x.Url.Contains(text));
            }

            var total = await query.CountAsync();

            // Pořadí uložení = pořadí procházení (Id dokumentu roste).
            var items = await query.OrderBy(x => x.Id).Skip(skip).Take(take).ListAsync();
            return (items.ToList(), total);
        }

        /// <summary>
        /// Vrátí stránku výsledků s nálezem daného pravidla.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <param name="ruleId">Identifikátor pravidla.</param>
        /// <param name="search">Hledaný text v adrese.</param>
        /// <param name="skip">Počet přeskočených výsledků.</param>
        /// <param name="take">Počet výsledků.</param>
        /// <returns>Výsledky (v pořadí procházení) a jejich celkový počet.</returns>
        public async Task<(IReadOnlyList<SeoAuditPage> Items, int Total)> GetIssuePagesAsync(
            string runId, string ruleId, string? search, int skip, int take)
        {
            // Index stránek (jeden řádek na dokument) slouží k hledání v adrese a řazení.
            IQuery<SeoAuditPage> issues = _session.Query<SeoAuditPage, SeoAuditIssueIndex>(x => x.RunId == runId && x.RuleId == ruleId);
            var text = search?.Trim();
            var query = string.IsNullOrEmpty(text)
                ? issues.With<SeoAuditPageIndex>()
                : issues.With<SeoAuditPageIndex>(x => x.Url.Contains(text));

            var total = await query.CountAsync();
            var items = await query.OrderBy(x => x.Id).Skip(skip).Take(take).ListAsync();
            return (items.ToList(), total);
        }

        /// <summary>
        /// Vrátí předchozí vyhodnocený běh (podle času začátku) pro srovnání.
        /// </summary>
        /// <param name="run">Běh.</param>
        /// <returns>Předchozí vyhodnocený běh, nebo <c>null</c>.</returns>
        public async Task<SeoAuditRun?> GetPreviousAnalyzedRunAsync(SeoAuditRun run)
        {
            var started = run.StartedUtc;
            var candidates = await _session.Query<SeoAuditRun, SeoAuditRunIndex>(x => x.StartedUtc < started)
                .OrderByDescending(x => x.StartedUtc)
                .Take(20)
                .ListAsync();

            return candidates.FirstOrDefault(r => r.AnalyzedUtc != null && r.RunId != run.RunId);
        }

        /// <summary>
        /// Vrátí poslední vyhodnocený běh (pro nálezy v panelu editoru obsahu).
        /// </summary>
        /// <returns>Běh, nebo <c>null</c>.</returns>
        public async Task<SeoAuditRun?> GetLatestAnalyzedRunAsync()
            => (await GetRunsAsync(20)).FirstOrDefault(r => r.AnalyzedUtc != null && r.Status != SeoAuditRunStatus.Running);

        /// <summary>
        /// Projde všechny stránky běhu (případně jen s nálezem pravidla) po dávkách v pořadí procházení a po každé
        /// dávce je uvolní ze session. Stránky se nesmí měnit.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <param name="ruleId">Pravidlo; <c>null</c> = všechny stránky.</param>
        /// <param name="action">Zpracování dávky.</param>
        /// <param name="batchSize">Velikost dávky.</param>
        /// <returns>Úloha.</returns>
        public async Task ForEachPageBatchAsync(string runId, string? ruleId, Func<IReadOnlyList<SeoAuditPage>, Task> action, int batchSize = 200)
        {
            for (var skip = 0; ; skip += batchSize)
            {
                var pages = ruleId == null
                    ? await _session.Query<SeoAuditPage, SeoAuditPageIndex>(x => x.RunId == runId).OrderBy(x => x.Id).Skip(skip).Take(batchSize).ListAsync()
                    : await _session.Query<SeoAuditPage, SeoAuditIssueIndex>(x => x.RunId == runId && x.RuleId == ruleId).OrderBy(x => x.Id).Skip(skip).Take(batchSize).ListAsync();

                var list = pages.ToList();
                await action(list);
                foreach (var page in list)
                {
                    _session.Detach(page);
                }

                if (list.Count < batchSize)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Vrátí výsledek jedné adresy běhu.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <param name="url">Adresa.</param>
        /// <returns>Výsledek, nebo <c>null</c>.</returns>
        public async Task<SeoAuditPage?> GetPageAsync(string runId, string url)
        {
            var key = url.Length > SeoAuditPageIndexProvider.MaxUrlLength ? url[..SeoAuditPageIndexProvider.MaxUrlLength] : url;
            var candidates = await _session.Query<SeoAuditPage, SeoAuditPageIndex>(x => x.RunId == runId && x.Url == key).ListAsync();
            return candidates.FirstOrDefault(p => string.Equals(p.Url, url, StringComparison.Ordinal));
        }

        /// <summary>
        /// Označí běhy, které jsou v databázi jako běžící, ale v tomto procesu žádný audit neběží (restart aplikace),
        /// jako přerušené. Zároveň smaže duplicitní kopie běhů ze starší verze modulu (ponechá nejnovější).
        /// </summary>
        /// <returns>Počet opravených běhů.</returns>
        public async Task<int> MarkInterruptedRunsAsync()
        {
            if (_coordinator.IsRunning)
            {
                return 0;
            }

            var runs = (await _session.Query<SeoAuditRun, SeoAuditRunIndex>().ListAsync()).ToList();

            // Úklid po starší verzi, kdy dokument běhu neměl Id a každé uložení vložilo novou kopii:
            // ponechá se nejnovější kopie (poslední uložený stav).
            var duplicates = runs.GroupBy(r => r.RunId).SelectMany(g => g.OrderByDescending(r => r.Id).Skip(1)).ToList();
            foreach (var duplicate in duplicates)
            {
                _session.Delete(duplicate);
                runs.Remove(duplicate);
            }

            var stale = runs.Where(r => r.Status == SeoAuditRunStatus.Running).ToList();
            foreach (var run in stale)
            {
                run.Status = SeoAuditRunStatus.Interrupted;
                run.FinishedUtc ??= _clock.UtcNow;
                await _session.SaveAsync(run);
            }

            if (stale.Count > 0 || duplicates.Count > 0)
            {
                await _session.SaveChangesAsync();
            }

            return stale.Count;
        }
    }
}
