using Microsoft.Extensions.Logging;
using OrchardCore.Modules;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Indexing.Indexes;
using PV.GoogleSearchConsoleModule.Indexing.Models;
using PV.GoogleSearchConsoleModule.Models;
using PV.GoogleSearchConsoleModule.Services;
using YesSql;

namespace PV.GoogleSearchConsoleModule.Indexing.Services
{
    /// <summary>
    /// Výsledek dávky kontrol nebo jedné kontroly.
    /// </summary>
    public enum IndexingRunOutcome
    {
        /// <summary>Kontroly proběhly.</summary>
        Completed,

        /// <summary>Žádná stránka nečeká na kontrolu.</summary>
        NothingDue,

        /// <summary>Modul není nakonfigurovaný (property, klíč, zapnutí).</summary>
        NotConfigured,

        /// <summary>Automatická kontrola je v nastavení vypnutá (jen úloha na pozadí).</summary>
        Disabled,

        /// <summary>Právě probíhá jiná kontrola nebo synchronizace.</summary>
        Busy,

        /// <summary>Denní limit z nastavení je vyčerpaný, nebo Google ohlásil vyčerpanou kvótu.</summary>
        QuotaExhausted,

        /// <summary>Kontroly se zastavily kvůli chybě (viz <see cref="IndexingRunResult.Error"/>).</summary>
        Stopped,

        /// <summary>Stránka není mezi sledovanými.</summary>
        PageNotFound,
    }

    /// <summary>
    /// Souhrn dávky kontrol.
    /// </summary>
    /// <param name="Outcome">Výsledek.</param>
    /// <param name="Inspected">Počet úspěšně zkontrolovaných stránek.</param>
    /// <param name="Error">
    /// Druh chyby, kvůli které se kontroly zastavily (název <see cref="GoogleSearchConsoleErrorKind"/> nebo
    /// <see cref="IndexingState.BaseUrlMissingError"/>), jinak <c>null</c>.
    /// </param>
    public sealed record IndexingRunResult(IndexingRunOutcome Outcome, int Inspected = 0, string? Error = null);

    /// <summary>
    /// Kontroluje sledované stránky přes URL Inspection API: vybírá je podle priority (nové, změněné, nejdéle
    /// nekontrolované), hlídá denní kvótu a ukládá výsledky.
    /// </summary>
    public sealed class IndexingInspector
    {
        /// <summary>Kolik stránek nejvýše zkontroluje ruční spuštění z administrace.</summary>
        public const int ManualBatchSize = 20;

        /// <summary>Jak často se sledované stránky synchronizují s publikovaným obsahem při běhu na pozadí.</summary>
        public static readonly TimeSpan SyncInterval = TimeSpan.FromHours(1);

        /// <summary>Za jak dlouho se znovu zkusí stránka, jejíž kontrola selhala.</summary>
        public static readonly TimeSpan ErrorRetryInterval = TimeSpan.FromDays(1);

        /// <summary>Jak dlouho ruční akce čeká, než doběhne jiná kontrola.</summary>
        private static readonly TimeSpan ManualWaitTimeout = TimeSpan.FromSeconds(30);

        /// <summary>Pauza mezi kontrolami (Google povoluje 600 kontrol za minutu).</summary>
        private static readonly TimeSpan DelayBetweenInspections = TimeSpan.FromMilliseconds(500);

        private readonly ISession _session;
        private readonly ISiteService _siteService;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly IGoogleSearchConsoleClientProvider _clientProvider;
        private readonly IndexingPageSync _sync;
        private readonly IndexingCoordinator _coordinator;
        private readonly IClock _clock;
        private readonly ILogger<IndexingInspector> _logger;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="session">YesSql session.</param>
        /// <param name="siteService">Nastavení webu (nastavení kontroly indexace).</param>
        /// <param name="settingsService">Nastavení modulu (property, klíč).</param>
        /// <param name="clientProvider">Klient Search Console API.</param>
        /// <param name="sync">Synchronizace sledovaných stránek.</param>
        /// <param name="coordinator">Zámek kontrol v tenantu.</param>
        /// <param name="clock">Hodiny.</param>
        /// <param name="logger">Logger.</param>
        public IndexingInspector(
            ISession session,
            ISiteService siteService,
            IGoogleSearchConsoleSettingsService settingsService,
            IGoogleSearchConsoleClientProvider clientProvider,
            IndexingPageSync sync,
            IndexingCoordinator coordinator,
            IClock clock,
            ILogger<IndexingInspector> logger)
        {
            _session = session;
            _siteService = siteService;
            _settingsService = settingsService;
            _clientProvider = clientProvider;
            _sync = sync;
            _coordinator = coordinator;
            _clock = clock;
            _logger = logger;
        }

        /// <summary>
        /// Běh úlohy na pozadí: jednou za <see cref="SyncInterval"/> synchronizuje stránky a zkontroluje díl denního
        /// limitu (<see cref="IndexingQuota.GetPerRunAllowance"/>). Nečeká na zámek.
        /// </summary>
        /// <param name="cancellationToken">Zrušení (ukončení aplikace).</param>
        /// <returns>Souhrn běhu.</returns>
        public Task<IndexingRunResult> RunScheduledAsync(CancellationToken cancellationToken)
            => RunAsync(manual: false, cancellationToken);

        /// <summary>
        /// Ruční spuštění z administrace: synchronizuje stránky a hned zkontroluje až <see cref="ManualBatchSize"/>
        /// stránek z fronty (i při vypnuté automatické kontrole, v rámci denního limitu).
        /// </summary>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Souhrn běhu.</returns>
        public Task<IndexingRunResult> RunNowAsync(CancellationToken cancellationToken)
            => RunAsync(manual: true, cancellationToken);

        /// <summary>
        /// Synchronizuje sledované stránky s publikovaným obsahem bez kontrol.
        /// </summary>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Souhrn změn, nebo <c>null</c>, když právě probíhá jiná kontrola.</returns>
        public async Task<IndexingSyncResult?> SyncNowAsync(CancellationToken cancellationToken)
        {
            if (!await _coordinator.TryEnterAsync(ManualWaitTimeout, cancellationToken))
            {
                return null;
            }

            try
            {
                var state = await LoadStateAsync();
                var result = await _sync.SyncAsync(state, cancellationToken);
                await _session.SaveAsync(state);
                await _session.SaveChangesAsync();
                return result;
            }
            finally
            {
                _coordinator.Exit();
            }
        }

        /// <summary>
        /// Hned zkontroluje jednu sledovanou stránku (v rámci denního limitu).
        /// </summary>
        /// <param name="contentItemId">Id položky obsahu.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Souhrn (<see cref="IndexingRunResult.Inspected"/> = 1 po úspěšné kontrole).</returns>
        public async Task<IndexingRunResult> InspectPageAsync(string contentItemId, CancellationToken cancellationToken)
        {
            if (!await _coordinator.TryEnterAsync(ManualWaitTimeout, cancellationToken))
            {
                return new IndexingRunResult(IndexingRunOutcome.Busy);
            }

            try
            {
                var settings = await _settingsService.GetSettingsAsync();
                if (!await _settingsService.IsConfiguredAsync())
                {
                    return new IndexingRunResult(IndexingRunOutcome.NotConfigured);
                }

                var page = await _session.Query<IndexingPage, IndexingPageIndex>(x => x.ContentItemId == contentItemId)
                    .FirstOrDefaultAsync();
                if (page == null)
                {
                    return new IndexingRunResult(IndexingRunOutcome.PageNotFound);
                }

                var now = _clock.UtcNow;
                var state = await LoadStateAsync();
                IndexingQuota.Refresh(state, now);
                var indexingSettings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<IndexingSettings>();

                IndexingRunResult result;
                if (IndexingQuota.GetRemaining(state, indexingSettings.DailyLimit, now) == 0)
                {
                    result = new IndexingRunResult(IndexingRunOutcome.QuotaExhausted);
                }
                else
                {
                    result = await InspectPagesAsync(settings, state, [page], cancellationToken);
                }

                await _session.SaveAsync(state);
                await _session.SaveChangesAsync();
                return result;
            }
            finally
            {
                _coordinator.Exit();
            }
        }

        /// <summary>
        /// Načte stav kontroly indexace (jediný dokument), nebo vytvoří nový.
        /// </summary>
        /// <returns>Stav.</returns>
        public async Task<IndexingState> LoadStateAsync()
            => await _session.Query<IndexingState>().FirstOrDefaultAsync() ?? new IndexingState();

        /// <summary>
        /// Společný běh dávky (na pozadí i ručně).
        /// </summary>
        /// <param name="manual">Ruční spuštění (čeká na zámek, ignoruje vypnutou automatiku, větší dávka).</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Souhrn běhu.</returns>
        private async Task<IndexingRunResult> RunAsync(bool manual, CancellationToken cancellationToken)
        {
            if (!await _coordinator.TryEnterAsync(manual ? ManualWaitTimeout : TimeSpan.Zero, cancellationToken))
            {
                return new IndexingRunResult(IndexingRunOutcome.Busy);
            }

            try
            {
                if (!await _settingsService.IsConfiguredAsync())
                {
                    return new IndexingRunResult(IndexingRunOutcome.NotConfigured);
                }

                var indexingSettings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<IndexingSettings>();
                if (!manual && !indexingSettings.AutoInspect)
                {
                    return new IndexingRunResult(IndexingRunOutcome.Disabled);
                }

                var settings = await _settingsService.GetSettingsAsync();
                var now = _clock.UtcNow;
                var state = await LoadStateAsync();
                IndexingQuota.Refresh(state, now);

                var result = await RunCoreAsync(manual, settings, indexingSettings, state, now, cancellationToken);

                state.LastRunUtc = now;
                await _session.SaveAsync(state);
                await _session.SaveChangesAsync();
                return result;
            }
            finally
            {
                _coordinator.Exit();
            }
        }

        /// <summary>
        /// Synchronizace (podle potřeby), výběr stránek z fronty a jejich kontrola.
        /// </summary>
        /// <param name="manual">Ruční spuštění.</param>
        /// <param name="settings">Nastavení modulu.</param>
        /// <param name="indexingSettings">Nastavení kontroly indexace.</param>
        /// <param name="state">Stav (mění se, ukládá volající).</param>
        /// <param name="now">Aktuální čas (UTC).</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Souhrn běhu.</returns>
        private async Task<IndexingRunResult> RunCoreAsync(
            bool manual,
            GoogleSearchConsoleSettings settings,
            IndexingSettings indexingSettings,
            IndexingState state,
            DateTime now,
            CancellationToken cancellationToken)
        {
            if (manual || state.LastSyncUtc == null || state.LastSyncUtc < now - SyncInterval)
            {
                var sync = await _sync.SyncAsync(state, cancellationToken);
                if (!sync.Succeeded)
                {
                    _logger.LogWarning("Kontrola indexace: nejde sestavit adresy stránek, chybí základní URL webu");
                    return new IndexingRunResult(IndexingRunOutcome.Stopped, Error: IndexingState.BaseUrlMissingError);
                }
            }

            var remaining = IndexingQuota.GetRemaining(state, indexingSettings.DailyLimit, now);
            var allowance = manual
                ? Math.Min(ManualBatchSize, remaining)
                : IndexingQuota.GetPerRunAllowance(indexingSettings.DailyLimit, remaining);
            if (allowance <= 0)
            {
                return new IndexingRunResult(IndexingRunOutcome.QuotaExhausted);
            }

            var pages = await GetDueAsync(allowance, now, indexingSettings.RecheckDays);
            if (pages.Count == 0)
            {
                return new IndexingRunResult(IndexingRunOutcome.NothingDue);
            }

            return await InspectPagesAsync(settings, state, pages, cancellationToken);
        }

        /// <summary>
        /// Vybere stránky ke kontrole: nové, změněné, po chybě starší než <see cref="ErrorRetryInterval"/> a ty, které
        /// se nekontrolovaly déle než <paramref name="recheckDays"/> dní. Řazení podle priority a nejstarší kontroly.
        /// </summary>
        /// <param name="count">Kolik stránek nejvýše.</param>
        /// <param name="now">Aktuální čas (UTC).</param>
        /// <param name="recheckDays">Interval opakované kontroly z nastavení.</param>
        /// <returns>Stránky ke kontrole.</returns>
        private async Task<List<IndexingPage>> GetDueAsync(int count, DateTime now, int recheckDays)
        {
            var regular = (int)IndexingPriority.Regular;
            var recheckCutoff = now.AddDays(-Math.Clamp(recheckDays, 1, IndexingSettings.MaxRecheckDays));
            var errorCutoff = now - ErrorRetryInterval;

            // Nikdy nekontrolované stránky mají v indexu IndexingPageIndexProvider.NeverInspected (a prioritu New).
            return (await _session.Query<IndexingPage, IndexingPageIndex>(x =>
                    x.Priority < regular
                    || x.LastInspectedUtc < recheckCutoff
                    || (x.HasError && x.LastInspectedUtc < errorCutoff))
                .OrderBy(x => x.Priority)
                .ThenBy(x => x.LastInspectedUtc)
                .Take(count)
                .ListAsync()).ToList();
        }

        /// <summary>
        /// Zkontroluje stránky jednu po druhé a uloží výsledky. Při vyčerpané kvótě nebo chybě, která by se opakovala
        /// u všech stránek (klíč, oprávnění, API, výpadek), se zastaví.
        /// </summary>
        /// <param name="settings">Nastavení modulu (property, klíč).</param>
        /// <param name="state">Stav (počítadlo kvóty, poslední chyba).</param>
        /// <param name="pages">Stránky ke kontrole.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Souhrn.</returns>
        private async Task<IndexingRunResult> InspectPagesAsync(
            GoogleSearchConsoleSettings settings,
            IndexingState state,
            IReadOnlyList<IndexingPage> pages,
            CancellationToken cancellationToken)
        {
            var inspected = 0;
            for (var i = 0; i < pages.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (i > 0)
                {
                    await Task.Delay(DelayBetweenInspections, cancellationToken);
                }

                var page = pages[i];
                var now = _clock.UtcNow;
                try
                {
                    var client = await _clientProvider.GetClientAsync(settings.ServiceAccountKey!);
                    page.Result = await UrlInspectionClient.InspectAsync(client, settings.SiteUrl!, page.Url, now, cancellationToken);
                    page.LastError = null;
                    page.LastInspectedUtc = now;
                    page.Priority = IndexingPriority.Regular;
                    await _session.SaveAsync(page);

                    state.QuotaUsed++;
                    state.LastError = null;
                    state.LastErrorUtc = null;
                    inspected++;
                }
                catch (GoogleSearchConsoleException ex) when (ex.Kind == GoogleSearchConsoleErrorKind.QuotaExceeded)
                {
                    state.QuotaBlockedUntilUtc = IndexingQuota.GetNextReset(now);
                    _logger.LogWarning("Kontrola indexace: Google ohlásil vyčerpanou kvótu URL Inspection API, pokračuje se po {ResetUtc:u}", state.QuotaBlockedUntilUtc);
                    return new IndexingRunResult(IndexingRunOutcome.QuotaExhausted, inspected);
                }
                catch (GoogleSearchConsoleException ex) when (ex.Kind == GoogleSearchConsoleErrorKind.Unknown)
                {
                    // Chyba jen této adresy (např. neplatná adresa): zapíše se ke stránce a pokračuje se dál.
                    page.LastError = ex.Kind.ToString();
                    page.LastInspectedUtc = now;
                    page.Priority = IndexingPriority.Regular;
                    await _session.SaveAsync(page);
                    state.QuotaUsed++;
                    _logger.LogWarning(ex, "Kontrola indexace adresy {Url} selhala", page.Url);
                }
                catch (GoogleSearchConsoleException ex)
                {
                    state.LastError = ex.Kind.ToString();
                    state.LastErrorUtc = now;
                    _logger.LogWarning("Kontrola indexace zastavena: {Kind} ({Message})", ex.Kind, ex.Message);
                    return new IndexingRunResult(IndexingRunOutcome.Stopped, inspected, state.LastError);
                }
            }

            return new IndexingRunResult(IndexingRunOutcome.Completed, inspected);
        }
    }
}
