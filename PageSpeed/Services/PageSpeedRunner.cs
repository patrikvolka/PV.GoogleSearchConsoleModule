using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Localization;
using OrchardCore.Modules;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.PageSpeed.Indexes;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;
using YesSql;

namespace PV.GoogleSearchConsoleModule.PageSpeed.Services
{
    /// <summary>
    /// Jeden běh měření: všechny stránky z nastavení pro mobil i počítač, uložení výsledků, smazání starých
    /// výsledků a zápis stavu. Volá ho <see cref="PageSpeedLauncher"/> (ručně) a úloha na pozadí (podle plánu).
    /// </summary>
    public sealed class PageSpeedRunner
    {
        /// <summary>Pauza mezi voláními API.</summary>
        private static readonly TimeSpan DelayBetweenRequests = TimeSpan.FromSeconds(1);

        /// <summary>Tolerance plánu: běh na pozadí se spustí i o něco dřív, aby se termín neposouval o hodinu.</summary>
        private static readonly TimeSpan ScheduleTolerance = TimeSpan.FromHours(1);

        /// <summary>Pauza mezi voláními CrUX History API (limit 150 dotazů za minutu).</summary>
        private static readonly TimeSpan DelayBetweenCruxRequests = TimeSpan.FromMilliseconds(500);

        /// <summary>Za jak dlouho se historie CrUX načte znovu (Google ji aktualizuje jednou týdně).</summary>
        public static readonly TimeSpan CruxRefreshInterval = TimeSpan.FromDays(3);

        /// <summary>Kolik starých měření se smaže najednou.</summary>
        private const int DeleteBatchSize = 200;

        private readonly ISession _session;
        private readonly ISiteService _siteService;
        private readonly PageSpeedApiKeyProtector _keyProtector;
        private readonly PageSpeedCoordinator _coordinator;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IServiceProvider _serviceProvider;
        private readonly IClock _clock;
        private readonly ILogger<PageSpeedRunner> _logger;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="session">YesSql session.</param>
        /// <param name="siteService">Nastavení webu.</param>
        /// <param name="keyProtector">Dešifrování API klíče.</param>
        /// <param name="coordinator">Průběh měření.</param>
        /// <param name="httpClientFactory">HTTP klienti.</param>
        /// <param name="serviceProvider">Kontejner (volitelná služba lokalizace).</param>
        /// <param name="clock">Hodiny.</param>
        /// <param name="logger">Logger.</param>
        public PageSpeedRunner(
            ISession session,
            ISiteService siteService,
            PageSpeedApiKeyProtector keyProtector,
            PageSpeedCoordinator coordinator,
            IHttpClientFactory httpClientFactory,
            IServiceProvider serviceProvider,
            IClock clock,
            ILogger<PageSpeedRunner> logger)
        {
            _session = session;
            _siteService = siteService;
            _keyProtector = keyProtector;
            _coordinator = coordinator;
            _httpClientFactory = httpClientFactory;
            _serviceProvider = serviceProvider;
            _clock = clock;
            _logger = logger;
        }

        /// <summary>
        /// Načte stav měření (jediný dokument), nebo vytvoří nový.
        /// </summary>
        /// <returns>Stav.</returns>
        public async Task<PageSpeedState> LoadStateAsync()
            => await _session.Query<PageSpeedState>().FirstOrDefaultAsync() ?? new PageSpeedState();

        /// <summary>
        /// Načte uložené historie Chrome UX Report (jediný dokument), nebo vytvoří prázdné úložiště.
        /// </summary>
        /// <returns>Úložiště historií.</returns>
        public async Task<PageSpeedCruxHistoryStore> LoadCruxStoreAsync()
            => await _session.Query<PageSpeedCruxHistoryStore>().FirstOrDefaultAsync() ?? new PageSpeedCruxHistoryStore();

        /// <summary>
        /// Zda je podle plánu v nastavení čas na automatické měření.
        /// </summary>
        /// <returns><c>true</c>, když je plán zapnutý a od posledního běhu uplynul nastavený počet dní.</returns>
        public async Task<bool> IsDueAsync()
        {
            var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<PageSpeedSettings>();
            if (settings.ScheduleDays <= 0)
            {
                return false;
            }

            var state = await LoadStateAsync();
            return state.LastRunUtc == null
                || state.LastRunUtc.Value.AddDays(Math.Min(settings.ScheduleDays, PageSpeedSettings.MaxScheduleDays)) - ScheduleTolerance <= _clock.UtcNow;
        }

        /// <summary>
        /// Provede měření. Volající musí držet zámek <see cref="PageSpeedCoordinator"/>.
        /// </summary>
        /// <param name="cancellationToken">Zrušení (uživatel nebo ukončení aplikace).</param>
        /// <returns>Úloha.</returns>
        /// <exception cref="OperationCanceledException">Měření bylo zastaveno (hotové výsledky zůstanou uložené).</exception>
        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var site = await _siteService.GetSiteSettingsAsync();
            var settings = site.GetOrCreate<PageSpeedSettings>();
            var pages = PageSpeedPages.Parse(settings.Pages, site.BaseUrl, out _);
            var apiKey = _keyProtector.Unprotect(settings.ApiKey);
            var locale = await GetLocaleAsync();
            var httpClient = _httpClientFactory.CreateClient(PageSpeedClient.HttpClientName);

            var state = await LoadStateAsync();
            state.LastRunUtc = _clock.UtcNow;
            state.LastRunMeasured = 0;
            state.LastRunFailed = 0;
            state.LastError = null;

            var jobs = pages.SelectMany(page => new[] { (Page: page, Strategy: PageSpeedStrategy.Mobile), (Page: page, Strategy: PageSpeedStrategy.Desktop) }).ToList();
            _logger.LogInformation("Měření rychlosti: {Count} měření ({Pages} stránek)", jobs.Count, pages.Count);

            try
            {
                for (var i = 0; i < jobs.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var (page, strategy) = jobs[i];
                    _coordinator.Report(i, jobs.Count, page.Url);

                    if (i > 0)
                    {
                        await Task.Delay(DelayBetweenRequests, cancellationToken);
                    }

                    PageSpeedMeasurement measurement;
                    try
                    {
                        measurement = await PageSpeedClient.MeasureAsync(httpClient, apiKey, page, strategy, locale, _clock.UtcNow, cancellationToken);
                    }
                    catch (PageSpeedException ex) when (ex.StopsRun)
                    {
                        state.LastError = ex.Kind.ToString();
                        _logger.LogWarning("Měření rychlosti zastaveno: {Kind}", ex.Kind);
                        break;
                    }
                    catch (PageSpeedException ex)
                    {
                        _logger.LogWarning("Měření rychlosti stránky {Url} ({Strategy}) selhalo: {Message}", page.Url, strategy, ex.Message);
                        measurement = new PageSpeedMeasurement
                        {
                            Url = page.Url,
                            Label = page.Label,
                            Strategy = strategy,
                            MeasuredUtc = _clock.UtcNow,
                            Error = ex.Kind.ToString(),
                            ErrorDetail = ex.Detail,
                        };
                        state.LastRunFailed++;
                    }

                    state.LastRunMeasured++;
                    await _session.SaveAsync(measurement);
                    await _session.SaveChangesAsync();
                }

                if (!string.IsNullOrEmpty(apiKey) && state.LastError is not (nameof(PageSpeedErrorKind.InvalidKey) or nameof(PageSpeedErrorKind.ApiNotEnabled)))
                {
                    await RefreshCruxAsync(pages, apiKey, httpClient, state, jobs.Count, cancellationToken);
                }
                else
                {
                    state.CruxError = null;
                }

                _coordinator.Report(jobs.Count, jobs.Count, null);
                await DeleteOldAsync(settings.KeepDays);
            }
            finally
            {
                await _session.SaveAsync(state);
                await _session.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Načte historii Chrome UX Report pro všechny stránky a jejich weby (mobil i počítač). Historie novější než
        /// <see cref="CruxRefreshInterval"/> se nenačítají znovu, historie stránek, které už nejsou v nastavení, se smažou.
        /// Chyba klíče, nezapnutého API nebo kvóty načítání ukončí a uloží se do <see cref="PageSpeedState.CruxError"/>.
        /// </summary>
        /// <param name="pages">Měřené stránky.</param>
        /// <param name="apiKey">API klíč.</param>
        /// <param name="httpClient">HTTP klient.</param>
        /// <param name="state">Stav běhu.</param>
        /// <param name="progress">Počet hotových měření pro průběh.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Úloha.</returns>
        private async Task RefreshCruxAsync(
            IReadOnlyList<PageSpeedPage> pages,
            string apiKey,
            HttpClient httpClient,
            PageSpeedState state,
            int progress,
            CancellationToken cancellationToken)
        {
            state.CruxError = null;
            var store = await LoadCruxStoreAsync();

            var targets = new List<(string Target, bool IsOrigin, PageSpeedStrategy Strategy)>();
            foreach (var strategy in new[] { PageSpeedStrategy.Mobile, PageSpeedStrategy.Desktop })
            {
                targets.AddRange(pages.Select(page => (page.Url, false, strategy)));
                targets.AddRange(pages
                    .Select(page => PageSpeedCruxClient.GetOrigin(page.Url))
                    .OfType<string>()
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Select(origin => (origin, true, strategy)));
            }

            var keys = targets.Select(t => PageSpeedCruxHistory.MakeKey(t.Target, t.IsOrigin, t.Strategy)).ToHashSet(StringComparer.Ordinal);
            foreach (var stale in store.Entries.Keys.Where(key => !keys.Contains(key)).ToList())
            {
                store.Entries.Remove(stale);
            }

            var fetched = 0;
            try
            {
                foreach (var (target, isOrigin, strategy) in targets)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var existing = store.Find(target, isOrigin, strategy);
                    if (existing is { Error: null } && existing.FetchedUtc + CruxRefreshInterval > _clock.UtcNow)
                    {
                        continue;
                    }

                    _coordinator.Report(progress, progress, target);
                    if (fetched++ > 0)
                    {
                        await Task.Delay(DelayBetweenCruxRequests, cancellationToken);
                    }

                    PageSpeedCruxHistory history;
                    try
                    {
                        history = await PageSpeedCruxClient.QueryAsync(httpClient, apiKey, target, isOrigin, strategy, _clock.UtcNow, cancellationToken);
                    }
                    catch (PageSpeedException ex) when (ex.StopsRun)
                    {
                        state.CruxError = ex.Kind.ToString();
                        _logger.LogWarning("Načítání historie CrUX zastaveno: {Kind}", ex.Kind);
                        break;
                    }
                    catch (PageSpeedException ex)
                    {
                        _logger.LogWarning("Historie CrUX pro {Target} ({Strategy}) se nenačetla: {Message}", target, strategy, ex.Message);

                        // Starší data zůstanou, jen se označí chybou (zkusí se znovu při příštím běhu).
                        history = existing ?? new PageSpeedCruxHistory { Target = target, IsOrigin = isOrigin, Strategy = strategy };
                        history.FetchedUtc = _clock.UtcNow;
                        history.Error = ex.Kind.ToString();
                    }

                    store.Entries[PageSpeedCruxHistory.MakeKey(target, isOrigin, strategy)] = history;
                }
            }
            finally
            {
                await _session.SaveAsync(store);
                await _session.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Smaže měření starší než doba uchování z nastavení.
        /// </summary>
        /// <param name="keepDays">Doba uchování (dny).</param>
        /// <returns>Úloha.</returns>
        private async Task DeleteOldAsync(int keepDays)
        {
            var cutoff = _clock.UtcNow.AddDays(-Math.Clamp(keepDays, PageSpeedSettings.MinKeepDays, PageSpeedSettings.MaxKeepDays));
            var deleted = 0;
            while (true)
            {
                // Smazané řádky z dotazu zmizí, proto stačí brát vždy první dávku.
                var old = (await _session.Query<PageSpeedMeasurement, PageSpeedMeasurementIndex>(x => x.MeasuredUtc < cutoff)
                    .Take(DeleteBatchSize)
                    .ListAsync()).ToList();
                if (old.Count == 0)
                {
                    break;
                }

                foreach (var measurement in old)
                {
                    _session.Delete(measurement);
                }

                await _session.SaveChangesAsync();
                deleted += old.Count;
            }

            if (deleted > 0)
            {
                _logger.LogInformation("Měření rychlosti: smazáno {Count} starých výsledků", deleted);
            }
        }

        /// <summary>
        /// Jazyk textů Lighthouse podle výchozí kultury webu (bez modulu Localization angličtina).
        /// </summary>
        /// <returns>Název kultury, např. <c>cs-CZ</c>.</returns>
        private async Task<string> GetLocaleAsync()
        {
            try
            {
                if (_serviceProvider.GetService<ILocalizationService>() is { } localization
                    && await localization.GetDefaultCultureAsync() is { Length: > 0 } culture)
                {
                    return CultureInfo.GetCultureInfo(culture).Name;
                }
            }
            catch (CultureNotFoundException)
            {
                // Neznámá kultura: použije se angličtina.
            }

            return "en";
        }
    }
}
