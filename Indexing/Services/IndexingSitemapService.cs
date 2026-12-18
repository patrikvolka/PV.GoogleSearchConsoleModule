using System.IO.Compression;
using Google.Apis.SearchConsole.v1;
using Google.Apis.SearchConsole.v1.Data;
using Microsoft.Extensions.Logging;
using OrchardCore.Modules;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Audit.Services;
using PV.GoogleSearchConsoleModule.Indexing.Indexes;
using PV.GoogleSearchConsoleModule.Indexing.Models;
using PV.GoogleSearchConsoleModule.Services;
using YesSql;

namespace PV.GoogleSearchConsoleModule.Indexing.Services
{
    /// <summary>
    /// Výsledek kontroly sitemap.
    /// </summary>
    public enum IndexingSitemapRefreshOutcome
    {
        /// <summary>Kontrola proběhla (případnou chybu Search Console obsahuje report).</summary>
        Completed,

        /// <summary>Modul není nakonfigurovaný.</summary>
        NotConfigured,

        /// <summary>Nejde určit adresu webu (property typu doména bez základní URL webu).</summary>
        BaseUrlMissing,

        /// <summary>Právě probíhá jiná kontrola.</summary>
        Busy,

        /// <summary>Kontrola na pozadí není potřeba (automatika vypnutá nebo report je čerstvý).</summary>
        NotDue,
    }

    /// <summary>
    /// Výsledek odeslání sitemapy.
    /// </summary>
    public enum IndexingSitemapSubmitOutcome
    {
        /// <summary>Sitemapa byla odeslána.</summary>
        Submitted,

        /// <summary>Odesílání sitemap není v nastavení povolené.</summary>
        NotAllowed,

        /// <summary>Modul není nakonfigurovaný.</summary>
        NotConfigured,

        /// <summary>Adresa není mezi sitemapami z poslední kontroly.</summary>
        UnknownSitemap,

        /// <summary>Právě probíhá jiná kontrola.</summary>
        Busy,

        /// <summary>Google odeslání odmítl (viz chyba).</summary>
        Failed,
    }

    /// <summary>
    /// Kontrola sitemap: načte sitemapy odeslané v Search Console (Sitemaps API), stáhne sitemapy webu (robots.txt,
    /// Search Console, jinak <c>sitemap.xml</c>) a porovná jejich adresy se sledovanými stránkami. Volitelně odešle
    /// sitemapu do Search Console.
    /// </summary>
    public sealed class IndexingSitemapService
    {
        /// <summary>Název HTTP klienta pro stahování sitemap webu.</summary>
        public const string HttpClientName = "PV.GoogleSearchConsoleModule.Indexing.Sitemaps";

        /// <summary>Hlavička User-Agent při stahování sitemap.</summary>
        public const string UserAgent = "PVSearchConsoleSitemaps/3.0.1 (Orchard Core)";

        /// <summary>Jak často kontrolu sitemap spouští úloha na pozadí.</summary>
        public static readonly TimeSpan RefreshInterval = TimeSpan.FromDays(1);

        /// <summary>Kolik souborů sitemap se nejvýše stáhne (včetně sitemap z indexů).</summary>
        private const int MaxSitemapFiles = 50;

        /// <summary>Kolik adres stránek ze sitemap se nejvýše načte.</summary>
        private const int MaxSitemapUrls = 100_000;

        /// <summary>Jak dlouho ruční akce čeká, než doběhne jiná kontrola.</summary>
        private static readonly TimeSpan ManualWaitTimeout = TimeSpan.FromSeconds(30);

        private readonly ISession _session;
        private readonly ISiteService _siteService;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly IGoogleSearchConsoleClientProvider _clientProvider;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IndexingCoordinator _coordinator;
        private readonly IClock _clock;
        private readonly ILogger<IndexingSitemapService> _logger;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="session">YesSql session.</param>
        /// <param name="siteService">Nastavení webu (základní URL, nastavení indexace).</param>
        /// <param name="settingsService">Nastavení modulu (property, klíč).</param>
        /// <param name="clientProvider">Klienti Search Console API.</param>
        /// <param name="httpClientFactory">HTTP klienti (stahování sitemap webu).</param>
        /// <param name="coordinator">Zámek kontrol v tenantu.</param>
        /// <param name="clock">Hodiny.</param>
        /// <param name="logger">Logger.</param>
        public IndexingSitemapService(
            ISession session,
            ISiteService siteService,
            IGoogleSearchConsoleSettingsService settingsService,
            IGoogleSearchConsoleClientProvider clientProvider,
            IHttpClientFactory httpClientFactory,
            IndexingCoordinator coordinator,
            IClock clock,
            ILogger<IndexingSitemapService> logger)
        {
            _session = session;
            _siteService = siteService;
            _settingsService = settingsService;
            _clientProvider = clientProvider;
            _httpClientFactory = httpClientFactory;
            _coordinator = coordinator;
            _clock = clock;
            _logger = logger;
        }

        /// <summary>
        /// Načte poslední report kontroly sitemap.
        /// </summary>
        /// <returns>Report, nebo <c>null</c>, když kontrola ještě neproběhla.</returns>
        public async Task<IndexingSitemapReport?> GetReportAsync()
            => await _session.Query<IndexingSitemapReport>().FirstOrDefaultAsync();

        /// <summary>
        /// Běh úlohy na pozadí: se zapnutou automatickou kontrolou obnoví report jednou za <see cref="RefreshInterval"/>.
        /// Nečeká na zámek.
        /// </summary>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Výsledek.</returns>
        public async Task<IndexingSitemapRefreshOutcome> RunScheduledAsync(CancellationToken cancellationToken)
        {
            var indexingSettings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<IndexingSettings>();
            if (!indexingSettings.AutoInspect)
            {
                return IndexingSitemapRefreshOutcome.NotDue;
            }

            var report = await GetReportAsync();
            if (report != null && report.CheckedUtc > _clock.UtcNow - RefreshInterval)
            {
                return IndexingSitemapRefreshOutcome.NotDue;
            }

            return await RefreshAsync(TimeSpan.Zero, cancellationToken);
        }

        /// <summary>
        /// Ruční kontrola sitemap z administrace.
        /// </summary>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Výsledek.</returns>
        public Task<IndexingSitemapRefreshOutcome> RefreshNowAsync(CancellationToken cancellationToken)
            => RefreshAsync(ManualWaitTimeout, cancellationToken);

        /// <summary>
        /// Odešle sitemapu do Search Console (scope <c>webmasters</c>) a obnoví seznam sitemap z Search Console.
        /// Odeslat jde jen sitemapu z poslední kontroly (sitemapa webu nebo už odeslaná sitemapa).
        /// </summary>
        /// <param name="sitemapUrl">Adresa sitemapy.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Výsledek a u <see cref="IndexingSitemapSubmitOutcome.Failed"/> druh chyby.</returns>
        public async Task<(IndexingSitemapSubmitOutcome Outcome, GoogleSearchConsoleErrorKind? Error)> SubmitAsync(
            string sitemapUrl, CancellationToken cancellationToken)
        {
            var indexingSettings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<IndexingSettings>();
            if (!indexingSettings.AllowSitemapSubmit)
            {
                return (IndexingSitemapSubmitOutcome.NotAllowed, null);
            }

            if (!await _settingsService.IsConfiguredAsync())
            {
                return (IndexingSitemapSubmitOutcome.NotConfigured, null);
            }

            if (!await _coordinator.TryEnterAsync(ManualWaitTimeout, cancellationToken))
            {
                return (IndexingSitemapSubmitOutcome.Busy, null);
            }

            try
            {
                var report = await GetReportAsync();
                var known = report != null && (
                    report.SiteSitemaps.Any(s => s.Source != IndexingSitemapSource.Index && string.Equals(s.Url, sitemapUrl, StringComparison.Ordinal))
                    || report.GoogleSitemaps.Any(s => string.Equals(s.Path, sitemapUrl, StringComparison.Ordinal)));
                if (!known)
                {
                    return (IndexingSitemapSubmitOutcome.UnknownSitemap, null);
                }

                var settings = await _settingsService.GetSettingsAsync();
                try
                {
                    var writeClient = await _clientProvider.GetWriteClientAsync(settings.ServiceAccountKey!);
                    await writeClient.Sitemaps.Submit(settings.SiteUrl!, sitemapUrl).ExecuteAsync(cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    var error = GoogleSearchConsoleException.From(ex);
                    _logger.LogWarning("Odeslání sitemapy {Url} do Search Console selhalo: {Kind} ({Message})", sitemapUrl, error.Kind, error.Message);
                    return (IndexingSitemapSubmitOutcome.Failed, error.Kind);
                }

                _logger.LogInformation("Sitemapa {Url} odeslána do Search Console", sitemapUrl);

                // Seznam z Search Console se obnoví hned, sitemapy webu zůstanou z poslední kontroly.
                await LoadGoogleSitemapsAsync(report!, settings.ServiceAccountKey!, settings.SiteUrl!, cancellationToken);
                await _session.SaveAsync(report!);
                await _session.SaveChangesAsync();
                return (IndexingSitemapSubmitOutcome.Submitted, null);
            }
            finally
            {
                _coordinator.Exit();
            }
        }

        /// <summary>
        /// Porovnávací klíč adresy: cesta bez procentového kódování a lomítka na konci a dotaz. Schéma a host se
        /// neporovnávají (adresy s jiným hostem počítá report zvlášť).
        /// </summary>
        /// <param name="uri">Absolutní adresa.</param>
        /// <returns>Klíč.</returns>
        internal static string Key(Uri uri)
            => Uri.UnescapeDataString(uri.AbsolutePath).TrimEnd('/') + uri.Query;

        /// <summary>
        /// Kontrola sitemap pod zámkem kontrol.
        /// </summary>
        /// <param name="wait">Jak dlouho čekat na zámek.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Výsledek.</returns>
        private async Task<IndexingSitemapRefreshOutcome> RefreshAsync(TimeSpan wait, CancellationToken cancellationToken)
        {
            if (!await _settingsService.IsConfiguredAsync())
            {
                return IndexingSitemapRefreshOutcome.NotConfigured;
            }

            if (!await _coordinator.TryEnterAsync(wait, cancellationToken))
            {
                return IndexingSitemapRefreshOutcome.Busy;
            }

            try
            {
                var settings = await _settingsService.GetSettingsAsync();
                var site = await _siteService.GetSiteSettingsAsync();
                var home = IndexingAddressBuilder.Create(settings.SiteUrl, site.BaseUrl)?.Build(null, isHome: true);
                if (home == null || !Uri.TryCreate(home, UriKind.Absolute, out var homeUri))
                {
                    return IndexingSitemapRefreshOutcome.BaseUrlMissing;
                }

                var report = await GetReportAsync() ?? new IndexingSitemapReport();
                report.CheckedUtc = _clock.UtcNow;

                await LoadGoogleSitemapsAsync(report, settings.ServiceAccountKey!, settings.SiteUrl!, cancellationToken);
                var sitemapUrls = await LoadSiteSitemapsAsync(report, homeUri, cancellationToken);
                await CompareAsync(report, homeUri, sitemapUrls);

                await _session.SaveAsync(report);
                await _session.SaveChangesAsync();
                return IndexingSitemapRefreshOutcome.Completed;
            }
            finally
            {
                _coordinator.Exit();
            }
        }

        /// <summary>
        /// Načte seznam sitemap z Search Console do reportu; chybu zapíše do <see cref="IndexingSitemapReport.GoogleError"/>.
        /// </summary>
        /// <param name="report">Report (mění se).</param>
        /// <param name="serviceAccountKey">Klíč servisního účtu.</param>
        /// <param name="siteUrl">Property v Search Console.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Úloha.</returns>
        private async Task LoadGoogleSitemapsAsync(IndexingSitemapReport report, string serviceAccountKey, string siteUrl, CancellationToken cancellationToken)
        {
            try
            {
                var client = await _clientProvider.GetClientAsync(serviceAccountKey);
                var response = await client.Sitemaps.List(siteUrl).ExecuteAsync(cancellationToken);
                report.GoogleSitemaps = response.Sitemap?
                    .Where(s => !string.IsNullOrEmpty(s.Path))
                    .Select(Map)
                    .OrderBy(s => s.Path, StringComparer.Ordinal)
                    .ToList() ?? [];
                report.GoogleError = null;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                var error = GoogleSearchConsoleException.From(ex);
                report.GoogleError = error.Kind.ToString();
                _logger.LogWarning("Načtení sitemap ze Search Console selhalo: {Kind} ({Message})", error.Kind, error.Message);
            }
        }

        /// <summary>
        /// Převede sitemapu ze Sitemaps API.
        /// </summary>
        /// <param name="sitemap">Sitemapa z API.</param>
        /// <returns>Uložená sitemapa.</returns>
        private static IndexingGoogleSitemap Map(WmxSitemap sitemap) => new()
        {
            Path = sitemap.Path,
            Type = sitemap.Type,
            IsIndex = sitemap.IsSitemapsIndex ?? false,
            IsPending = sitemap.IsPending ?? false,
            LastSubmittedUtc = sitemap.LastSubmittedDateTimeOffset?.UtcDateTime,
            LastDownloadedUtc = sitemap.LastDownloadedDateTimeOffset?.UtcDateTime,
            Errors = sitemap.Errors ?? 0,
            Warnings = sitemap.Warnings ?? 0,
            Submitted = sitemap.Contents?.Sum(c => c.Submitted ?? 0) ?? 0,
        };

        /// <summary>
        /// Najde sitemapy webu (robots.txt na kořeni hostu, sitemapy ze Search Console na stejném hostu, bez nich
        /// <c>sitemap.xml</c> u domovské stránky), stáhne je včetně sitemap z indexů a vrátí adresy stránek.
        /// </summary>
        /// <param name="report">Report (doplní se <see cref="IndexingSitemapReport.SiteSitemaps"/>).</param>
        /// <param name="home">Adresa domovské stránky webu.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Adresy stránek ze sitemap bez duplicit (podle absolutní adresy).</returns>
        private async Task<List<Uri>> LoadSiteSitemapsAsync(IndexingSitemapReport report, Uri home, CancellationToken cancellationToken)
        {
            var httpClient = _httpClientFactory.CreateClient(HttpClientName);
            var pending = new Queue<(Uri Uri, IndexingSitemapSource Source)>();
            var queued = new HashSet<string>(StringComparer.Ordinal);

            void Enqueue(Uri uri, IndexingSitemapSource source)
            {
                if (queued.Add(uri.AbsoluteUri))
                {
                    pending.Enqueue((uri, source));
                }
            }

            foreach (var sitemap in (await LoadRobotsAsync(httpClient, home, cancellationToken)).Sitemaps)
            {
                if (Uri.TryCreate(sitemap, UriKind.Absolute, out var uri) && IsSameHost(uri, home))
                {
                    Enqueue(uri, IndexingSitemapSource.RobotsTxt);
                }
            }

            var fromRobots = pending.Count > 0;
            foreach (var sitemap in report.GoogleSitemaps)
            {
                if (Uri.TryCreate(sitemap.Path, UriKind.Absolute, out var uri) && IsSameHost(uri, home))
                {
                    Enqueue(uri, IndexingSitemapSource.SearchConsole);
                }
            }

            if (!fromRobots)
            {
                Enqueue(new Uri(home, "sitemap.xml"), IndexingSitemapSource.Default);
            }

            var sitemaps = new List<IndexingSiteSitemap>();
            var urls = new List<Uri>();
            var seenUrls = new HashSet<string>(StringComparer.Ordinal);
            report.LimitReached = false;

            while (pending.Count > 0)
            {
                if (sitemaps.Count >= MaxSitemapFiles || urls.Count >= MaxSitemapUrls)
                {
                    report.LimitReached = true;
                    break;
                }

                var (sitemapUri, source) = pending.Dequeue();
                var entry = new IndexingSiteSitemap { Url = sitemapUri.AbsoluteUri, Source = source };
                sitemaps.Add(entry);

                try
                {
                    using var response = await httpClient.GetAsync(sitemapUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                    entry.StatusCode = (int)response.StatusCode;
                    if (!response.IsSuccessStatusCode)
                    {
                        continue;
                    }

                    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    await using var content = sitemapUri.AbsolutePath.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
                        ? new GZipStream(stream, CompressionMode.Decompress)
                        : stream;
                    var parsed = SitemapParser.Parse(content, MaxSitemapUrls);
                    entry.IsIndex = parsed.IsIndex;
                    entry.UrlCount = parsed.Locations.Count;

                    foreach (var location in parsed.Locations)
                    {
                        if (!Uri.TryCreate(sitemapUri, location, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                        {
                            continue;
                        }

                        if (parsed.IsIndex)
                        {
                            Enqueue(uri, IndexingSitemapSource.Index);
                        }
                        else if (urls.Count < MaxSitemapUrls && seenUrls.Add(uri.AbsoluteUri))
                        {
                            urls.Add(uri);
                        }
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or InvalidDataException)
                {
                    entry.StatusCode = 0;
                    _logger.LogWarning(ex, "Kontrola sitemap: sitemapu {Url} se nepodařilo stáhnout", sitemapUri);
                }
            }

            report.SiteSitemaps = sitemaps;
            return urls;
        }

        /// <summary>
        /// Stáhne robots.txt z kořene hostu webu (jen ten čte Google).
        /// </summary>
        /// <param name="httpClient">HTTP klient.</param>
        /// <param name="home">Adresa domovské stránky.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Pravidla; bez souboru nebo při chybě prázdná.</returns>
        private async Task<RobotsTxtRules> LoadRobotsAsync(HttpClient httpClient, Uri home, CancellationToken cancellationToken)
        {
            var robotsUri = new Uri(home, "/robots.txt");
            try
            {
                using var response = await httpClient.GetAsync(robotsUri, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    return RobotsTxtRules.Parse(await response.Content.ReadAsStringAsync(cancellationToken), "Googlebot");
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                _logger.LogWarning(ex, "Kontrola sitemap: robots.txt {Url} se nepodařilo stáhnout", robotsUri);
            }

            return RobotsTxtRules.AllowAll;
        }

        /// <summary>
        /// Porovná adresy ze sitemap se sledovanými stránkami (jen index, bez dokumentů).
        /// </summary>
        /// <param name="report">Report (doplní se výsledky porovnání).</param>
        /// <param name="home">Adresa domovské stránky (host a schéma webu).</param>
        /// <param name="sitemapUrls">Adresy stránek ze sitemap.</param>
        /// <returns>Úloha.</returns>
        private async Task CompareAsync(IndexingSitemapReport report, Uri home, List<Uri> sitemapUrls)
        {
            var tracked = (await _session.QueryIndex<IndexingPageIndex>().ListAsync()).ToList();

            report.TrackedCount = tracked.Count;
            report.SitemapUrlCount = sitemapUrls.Count;
            report.Compared = sitemapUrls.Count > 0;

            var otherHost = sitemapUrls
                .Where(uri => !IsSameHost(uri, home) || !string.Equals(uri.Scheme, home.Scheme, StringComparison.OrdinalIgnoreCase))
                .ToList();
            report.OtherHostCount = otherHost.Count;
            report.OtherHostExample = otherHost.FirstOrDefault()?.AbsoluteUri;

            if (!report.Compared)
            {
                report.MissingCount = 0;
                report.Missing = [];
                report.NotTrackedCount = 0;
                report.NotTracked = [];
                return;
            }

            // Autoroute rozlišuje cesty bez ohledu na velikost písmen, porovnání proto také.
            var sitemapKeys = new HashSet<string>(sitemapUrls.Select(Key), StringComparer.OrdinalIgnoreCase);
            var trackedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var missing = new List<IndexingPageIndex>();

            foreach (var row in tracked)
            {
                if (!Uri.TryCreate(row.Url, UriKind.Absolute, out var uri))
                {
                    continue;
                }

                var key = Key(uri);
                trackedKeys.Add(key);
                if (!sitemapKeys.Contains(key))
                {
                    missing.Add(row);
                }
            }

            var notTracked = sitemapUrls
                .Where(uri => !trackedKeys.Contains(Key(uri)))
                .Select(uri => uri.AbsoluteUri)
                .OrderBy(url => url, StringComparer.Ordinal)
                .ToList();

            report.MissingCount = missing.Count;
            report.Missing = missing
                .OrderBy(row => row.Url, StringComparer.Ordinal)
                .Take(IndexingSitemapReport.MaxListedPages)
                .Select(row => new IndexingSitemapPage { ContentItemId = row.ContentItemId, DisplayText = row.DisplayText, Url = row.Url })
                .ToList();
            report.NotTrackedCount = notTracked.Count;
            report.NotTracked = notTracked.Take(IndexingSitemapReport.MaxListedPages).ToList();
        }

        /// <summary>
        /// Zda má adresa stejný host jako web (bez ohledu na velikost písmen a schéma).
        /// </summary>
        /// <param name="uri">Adresa.</param>
        /// <param name="home">Adresa domovské stránky.</param>
        /// <returns><c>true</c> při stejném hostu.</returns>
        private static bool IsSameHost(Uri uri, Uri home)
            => string.Equals(uri.Host, home.Host, StringComparison.OrdinalIgnoreCase);
    }
}
