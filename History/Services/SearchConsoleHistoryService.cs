using System.Globalization;
using Microsoft.Extensions.Logging;
using OrchardCore.Modules;
using PV.GoogleSearchConsoleModule.History.Indexes;
using PV.GoogleSearchConsoleModule.History.Models;
using PV.GoogleSearchConsoleModule.Models;
using PV.GoogleSearchConsoleModule.Services;
using YesSql;

namespace PV.GoogleSearchConsoleModule.History.Services
{
    /// <summary>
    /// Zámek synchronizace historie (singleton tenantu): ruční synchronizace a úloha na pozadí neběží současně.
    /// </summary>
    public sealed class SearchConsoleHistoryCoordinator : IDisposable
    {
        /// <summary>Zámek.</summary>
        internal SemaphoreSlim Lock { get; } = new(1, 1);

        /// <inheritdoc/>
        public void Dispose() => Lock.Dispose();
    }

    /// <summary>
    /// Výsledek synchronizace.
    /// </summary>
    public enum SearchConsoleHistorySyncResult
    {
        /// <summary>Data se načetla a uložila.</summary>
        Synced,

        /// <summary>Search Console není nastavená.</summary>
        NotConfigured,

        /// <summary>Volání API selhalo (hláška je v <see cref="SearchConsoleHistoryState.LastError"/>).</summary>
        Failed,

        /// <summary>Synchronizace právě běží.</summary>
        Busy,
    }

    /// <summary>
    /// Souhrn metrik za období (měsíc nebo rok).
    /// </summary>
    /// <param name="Start">První den období.</param>
    /// <param name="Days">Počet dní s daty.</param>
    /// <param name="DaysInPeriod">Počet dní v období (méně dní s daty = neúplné období).</param>
    /// <param name="Clicks">Kliknutí.</param>
    /// <param name="Impressions">Zobrazení.</param>
    /// <param name="Position">Průměrná pozice vážená zobrazeními, nebo <c>null</c> bez zobrazení.</param>
    public sealed record SearchConsoleHistoryPeriod(DateOnly Start, int Days, int DaysInPeriod, long Clicks, long Impressions, double? Position)
    {
        /// <summary>CTR (0–1), nebo <c>null</c> bez zobrazení.</summary>
        public double? Ctr => Impressions > 0 ? (double)Clicks / Impressions : null;

        /// <summary>Zda období nemá data za všechny dny.</summary>
        public bool IsPartial => Days < DaysInPeriod;
    }

    /// <summary>
    /// Historie metrik ve vyhledávání: denní souhrnné metriky webu a měsíční snímky nejlepších stránek a dotazů (typ Web,
    /// finální data) ukládané natrvalo, aby šly porovnávat i období starší než 16 měsíců, které uchovává Search Console.
    /// První synchronizace načte celých 16 měsíců zpětně, další doplní nové dny (posledních <see cref="RefreshDays"/> dní
    /// načte znovu) a snímky nově ukončených měsíců.
    /// </summary>
    public sealed class SearchConsoleHistoryService
    {
        /// <summary>Jak často se synchronizuje na pozadí.</summary>
        public static readonly TimeSpan SyncInterval = TimeSpan.FromHours(20);

        /// <summary>Kolik posledních uložených dní se při synchronizaci načte znovu (Google je může ještě upravit).</summary>
        public const int RefreshDays = 7;

        /// <summary>Kolik měsíců zpětně načte první synchronizace (tolik uchovává Search Console).</summary>
        public const int BackfillMonths = SearchConsoleDateRange.RetentionMonths;

        /// <summary>Dimenze měsíčních snímků.</summary>
        public static readonly string[] SnapshotDimensions = [SearchConsoleDimensions.Page, SearchConsoleDimensions.Query];

        private readonly ISession _session;
        private readonly IGoogleSearchConsoleService _searchConsoleService;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly IGoogleSearchConsoleErrorLocalizer _errorLocalizer;
        private readonly SearchConsoleHistoryCoordinator _coordinator;
        private readonly IClock _clock;
        private readonly ILogger<SearchConsoleHistoryService> _logger;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="session">YesSql session.</param>
        /// <param name="searchConsoleService">Dotazy na Search Analytics API.</param>
        /// <param name="settingsService">Nastavení Search Console (property).</param>
        /// <param name="errorLocalizer">Hlášky chyb API.</param>
        /// <param name="coordinator">Zámek synchronizace.</param>
        /// <param name="clock">Hodiny.</param>
        /// <param name="logger">Logger.</param>
        public SearchConsoleHistoryService(
            ISession session,
            IGoogleSearchConsoleService searchConsoleService,
            IGoogleSearchConsoleSettingsService settingsService,
            IGoogleSearchConsoleErrorLocalizer errorLocalizer,
            SearchConsoleHistoryCoordinator coordinator,
            IClock clock,
            ILogger<SearchConsoleHistoryService> logger)
        {
            _session = session;
            _searchConsoleService = searchConsoleService;
            _settingsService = settingsService;
            _errorLocalizer = errorLocalizer;
            _coordinator = coordinator;
            _clock = clock;
            _logger = logger;
        }

        /// <summary>
        /// Načte stav (jediný dokument), nebo vytvoří nový.
        /// </summary>
        /// <returns>Stav.</returns>
        public async Task<SearchConsoleHistoryState> LoadStateAsync()
            => await _session.Query<SearchConsoleHistoryState>().FirstOrDefaultAsync() ?? new SearchConsoleHistoryState();

        /// <summary>
        /// Zda je čas na synchronizaci na pozadí: Search Console je nastavená, property se změnila, nebo od posledního
        /// pokusu uplynulo <see cref="SyncInterval"/>.
        /// </summary>
        /// <returns><c>true</c>, když se má synchronizovat.</returns>
        public async Task<bool> IsDueAsync()
        {
            if (!await _settingsService.IsConfiguredAsync())
            {
                return false;
            }

            var property = await GetPropertyAsync();
            var state = await LoadStateAsync();
            return state.LastAttemptUtc == null
                || !string.Equals(state.Property, property, StringComparison.Ordinal)
                || state.LastAttemptUtc.Value + SyncInterval <= _clock.UtcNow;
        }

        /// <summary>
        /// Načte denní metriky ze Search Console a uloží je: bez uložených dat za posledních 16 měsíců, jinak od
        /// posledního uloženého dne minus <see cref="RefreshDays"/>. Existující dny přepíše, žádné nemaže.
        /// </summary>
        /// <param name="wait">Jak dlouho čekat na zámek (úloha na pozadí nečeká).</param>
        /// <returns>Výsledek a počet uložených dní.</returns>
        public async Task<(SearchConsoleHistorySyncResult Result, int Days)> SyncAsync(TimeSpan wait)
        {
            if (!await _settingsService.IsConfiguredAsync())
            {
                return (SearchConsoleHistorySyncResult.NotConfigured, 0);
            }

            if (!await _coordinator.Lock.WaitAsync(wait))
            {
                return (SearchConsoleHistorySyncResult.Busy, 0);
            }

            try
            {
                var property = await GetPropertyAsync();
                var state = await LoadStateAsync();
                state.LastAttemptUtc = _clock.UtcNow;
                state.Property = property;

                var end = SearchConsoleDateRange.ForLastDays(1).End;
                var latest = await GetLatestDateAsync(property);
                var start = latest is { } last
                    ? DateOnly.FromDateTime(last).AddDays(-RefreshDays)
                    : end.AddMonths(-BackfillMonths);
                if (start > end)
                {
                    start = end;
                }

                IReadOnlyList<SearchConsoleRow> rows;
                try
                {
                    rows = await _searchConsoleService.QueryRowsAsync(new SearchConsoleQuery
                    {
                        Range = new SearchConsoleDateRange(start, end),
                        Dimensions = [SearchConsoleDimensions.Date],
                        DataState = SearchConsoleDataState.Final,
                        MaxRows = end.DayNumber - start.DayNumber + 1,
                    });
                }
                catch (GoogleSearchConsoleException ex)
                {
                    _logger.LogWarning(ex, "Historii metrik Search Console se nepodařilo načíst.");
                    state.LastError = _errorLocalizer.GetMessage(ex);
                    await _session.SaveAsync(state);
                    await _session.SaveChangesAsync();
                    return (SearchConsoleHistorySyncResult.Failed, 0);
                }

                var saved = await SaveRowsAsync(property, start, rows);
                await _session.SaveChangesAsync();

                int snapshots;
                try
                {
                    snapshots = await SyncSnapshotsAsync(property, end);
                }
                catch (GoogleSearchConsoleException ex)
                {
                    // Denní data jsou uložená, snímky se doplní při další synchronizaci.
                    _logger.LogWarning(ex, "Měsíční snímky Search Console se nepodařilo načíst.");
                    state.LastError = _errorLocalizer.GetMessage(ex);
                    await _session.SaveAsync(state);
                    await _session.SaveChangesAsync();
                    return (SearchConsoleHistorySyncResult.Failed, saved);
                }

                state.LastSyncUtc = state.LastAttemptUtc;
                state.LastError = null;
                await _session.SaveAsync(state);
                await _session.SaveChangesAsync();

                _logger.LogInformation(
                    "Historie metrik Search Console: uloženo {Days} dní ({Start} – {End}) a {Snapshots} měsíčních snímků.",
                    saved, start, end, snapshots);
                return (SearchConsoleHistorySyncResult.Synced, saved);
            }
            finally
            {
                _coordinator.Lock.Release();
            }
        }

        /// <summary>
        /// Načte uložené denní metriky aktuální property od nejstaršího dne.
        /// </summary>
        /// <returns>Denní metriky; bez nastavené property prázdný seznam.</returns>
        public async Task<List<SearchConsoleDailyMetric>> GetDailyAsync()
        {
            var property = await GetPropertyAsync();
            if (string.IsNullOrEmpty(property))
            {
                return [];
            }

            var key = SearchConsoleDailyMetricIndexProvider.Truncate(property);
            return (await _session.Query<SearchConsoleDailyMetric, SearchConsoleDailyMetricIndex>(x => x.Property == key)
                .OrderBy(x => x.Date)
                .ListAsync()).ToList();
        }

        /// <summary>
        /// Souhrn uložených dní za období, pokud historie pokrývá všechny jeho dny.
        /// </summary>
        /// <param name="start">První den.</param>
        /// <param name="end">Poslední den.</param>
        /// <returns>Souhrn, nebo <c>null</c>, když některý den chybí nebo property není nastavená.</returns>
        public async Task<SearchConsoleTotals?> TryGetTotalsAsync(DateOnly start, DateOnly end)
        {
            var property = await GetPropertyAsync();
            if (string.IsNullOrEmpty(property) || end < start)
            {
                return null;
            }

            var key = SearchConsoleDailyMetricIndexProvider.Truncate(property);
            var from = start.ToDateTime(TimeOnly.MinValue);
            var to = end.ToDateTime(TimeOnly.MinValue);
            var days = await _session.Query<SearchConsoleDailyMetric, SearchConsoleDailyMetricIndex>(x => x.Property == key && x.Date >= from && x.Date <= to)
                .ListAsync();

            var list = days.ToList();
            if (list.Select(d => d.Date).Distinct().Count() < end.DayNumber - start.DayNumber + 1)
            {
                return null;
            }

            var clicks = list.Sum(d => d.Clicks);
            var impressions = list.Sum(d => d.Impressions);
            return new SearchConsoleTotals(
                clicks,
                impressions,
                impressions > 0 ? (double)clicks / impressions : 0,
                impressions > 0 ? list.Sum(d => d.Position * d.Impressions) / impressions : 0);
        }

        /// <summary>
        /// Měsíce, pro které je uložený snímek dimenze, od nejnovějšího.
        /// </summary>
        /// <param name="dimension"><c>page</c> nebo <c>query</c>.</param>
        /// <returns>První dny měsíců.</returns>
        public async Task<List<DateOnly>> GetSnapshotMonthsAsync(string dimension)
        {
            var property = await GetPropertyAsync();
            if (string.IsNullOrEmpty(property))
            {
                return [];
            }

            var key = SearchConsoleDailyMetricIndexProvider.Truncate(property);
            var rows = await _session.QueryIndex<SearchConsoleMonthlySnapshotIndex>(x => x.Property == key && x.Dimension == dimension)
                .OrderByDescending(x => x.Month)
                .ListAsync();
            return rows.Select(x => DateOnly.FromDateTime(x.Month)).Distinct().ToList();
        }

        /// <summary>
        /// Načte snímek dimenze za měsíc.
        /// </summary>
        /// <param name="dimension"><c>page</c> nebo <c>query</c>.</param>
        /// <param name="month">První den měsíce.</param>
        /// <returns>Snímek, nebo <c>null</c>.</returns>
        public async Task<SearchConsoleMonthlySnapshot?> GetSnapshotAsync(string dimension, DateOnly month)
        {
            var property = await GetPropertyAsync();
            if (string.IsNullOrEmpty(property))
            {
                return null;
            }

            var key = SearchConsoleDailyMetricIndexProvider.Truncate(property);
            var date = month.ToDateTime(TimeOnly.MinValue);
            return await _session.Query<SearchConsoleMonthlySnapshot, SearchConsoleMonthlySnapshotIndex>(
                    x => x.Property == key && x.Dimension == dimension && x.Month == date)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Sečte denní metriky po měsících nebo po letech.
        /// </summary>
        /// <param name="daily">Denní metriky seřazené podle dne.</param>
        /// <param name="byYear"><c>true</c> = po letech, jinak po měsících.</param>
        /// <returns>Období od nejstaršího.</returns>
        public static List<SearchConsoleHistoryPeriod> Aggregate(IEnumerable<SearchConsoleDailyMetric> daily, bool byYear)
            => daily
                .GroupBy(d => byYear ? new DateOnly(d.Date.Year, 1, 1) : new DateOnly(d.Date.Year, d.Date.Month, 1))
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    long impressions = g.Sum(d => (long)d.Impressions);
                    var weighted = g.Sum(d => d.Position * d.Impressions);
                    var daysInPeriod = byYear
                        ? (DateTime.IsLeapYear(g.Key.Year) ? 366 : 365)
                        : DateTime.DaysInMonth(g.Key.Year, g.Key.Month);
                    return new SearchConsoleHistoryPeriod(
                        g.Key,
                        g.Count(),
                        daysInPeriod,
                        g.Sum(d => (long)d.Clicks),
                        impressions,
                        impressions > 0 ? weighted / impressions : null);
                })
                .ToList();

        /// <summary>
        /// Uloží snímky stránek a dotazů za ukončené měsíce, které ještě nejsou uložené: měsíce celé v dosahu dat
        /// Search Console (16 měsíců) a končící nejpozději posledním dnem s finálními daty.
        /// </summary>
        /// <param name="property">Property.</param>
        /// <param name="end">Poslední den s finálními daty.</param>
        /// <returns>Počet nově uložených snímků.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo (dosud uložené snímky zůstanou).</exception>
        private async Task<int> SyncSnapshotsAsync(string property, DateOnly end)
        {
            var available = end.AddMonths(-BackfillMonths);
            var first = new DateOnly(available.Year, available.Month, 1);
            if (first < available)
            {
                first = first.AddMonths(1);
            }

            var key = SearchConsoleDailyMetricIndexProvider.Truncate(property);
            var existing = (await _session.QueryIndex<SearchConsoleMonthlySnapshotIndex>(x => x.Property == key).ListAsync())
                .Select(x => (x.Dimension, DateOnly.FromDateTime(x.Month)))
                .ToHashSet();

            var saved = 0;
            for (var month = first; month.AddMonths(1).AddDays(-1) <= end; month = month.AddMonths(1))
            {
                foreach (var dimension in SnapshotDimensions)
                {
                    if (existing.Contains((dimension, month)))
                    {
                        continue;
                    }

                    var result = await _searchConsoleService.QueryAsync(new SearchConsoleQuery
                    {
                        Range = new SearchConsoleDateRange(month, month.AddMonths(1).AddDays(-1)),
                        Dimensions = [dimension],
                        DataState = SearchConsoleDataState.Final,
                        MaxRows = SearchConsoleMonthlySnapshot.MaxRows,
                    });

                    await _session.SaveAsync(new SearchConsoleMonthlySnapshot
                    {
                        Property = property,
                        Month = month.ToDateTime(TimeOnly.MinValue),
                        Dimension = dimension,
                        IsTruncated = result.IsTruncated,
                        UpdatedUtc = _clock.UtcNow,
                        Rows = result.Rows
                            .Where(r => r.Keys.Count > 0)
                            .Select(r => new SearchConsoleSnapshotRow { Key = r.Keys[0], Clicks = r.Clicks, Impressions = r.Impressions, Position = r.Position })
                            .ToList(),
                    });

                    // Uložit hned: při chybě dalšího dotazu zůstanou hotové snímky.
                    await _session.SaveChangesAsync();
                    saved++;
                }
            }

            return saved;
        }

        /// <summary>
        /// Uloží řádky API jako denní metriky (existující dny přepíše).
        /// </summary>
        /// <param name="property">Property.</param>
        /// <param name="start">První den načteného rozsahu.</param>
        /// <param name="rows">Řádky s dimenzí <c>date</c>.</param>
        /// <returns>Počet uložených dní.</returns>
        private async Task<int> SaveRowsAsync(string property, DateOnly start, IReadOnlyList<SearchConsoleRow> rows)
        {
            var key = SearchConsoleDailyMetricIndexProvider.Truncate(property);
            var from = start.ToDateTime(TimeOnly.MinValue);
            var existing = (await _session.Query<SearchConsoleDailyMetric, SearchConsoleDailyMetricIndex>(x => x.Property == key && x.Date >= from)
                .ListAsync())
                .GroupBy(x => x.Date)
                .ToDictionary(g => g.Key, g => g.First());

            var now = _clock.UtcNow;
            var saved = 0;
            foreach (var row in rows)
            {
                if (row.Keys.Count == 0
                    || !DateOnly.TryParseExact(row.Keys[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
                {
                    continue;
                }

                var date = day.ToDateTime(TimeOnly.MinValue);
                if (!existing.TryGetValue(date, out var metric))
                {
                    metric = new SearchConsoleDailyMetric { Property = property, Date = date };
                }

                metric.Clicks = row.Clicks;
                metric.Impressions = row.Impressions;
                metric.Position = row.Position;
                metric.UpdatedUtc = now;
                await _session.SaveAsync(metric);
                saved++;
            }

            return saved;
        }

        /// <summary>
        /// Poslední uložený den property.
        /// </summary>
        /// <param name="property">Property.</param>
        /// <returns>Den, nebo <c>null</c> bez uložených dat.</returns>
        private async Task<DateTime?> GetLatestDateAsync(string property)
        {
            var key = SearchConsoleDailyMetricIndexProvider.Truncate(property);
            var latest = await _session.QueryIndex<SearchConsoleDailyMetricIndex>(x => x.Property == key)
                .OrderByDescending(x => x.Date)
                .FirstOrDefaultAsync();
            return latest?.Date;
        }

        /// <summary>
        /// Property z nastavení (normalizovaná: bez mezer na okrajích).
        /// </summary>
        /// <returns>Property, nebo prázdný text.</returns>
        private async Task<string> GetPropertyAsync()
            => (await _settingsService.GetSettingsAsync()).SiteUrl?.Trim() ?? string.Empty;
    }
}
