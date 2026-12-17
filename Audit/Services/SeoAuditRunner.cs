using Microsoft.Extensions.Logging;
using OrchardCore;
using OrchardCore.Modules;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Audit.Indexes;
using PV.GoogleSearchConsoleModule.Audit.Models;
using YesSql;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Provede jeden běh SEO auditu: založí běh, projde web (<see cref="SeoAuditCrawler"/>), průběžně ukládá výsledky
    /// stránek, zapíše souhrn a smaže staré běhy. Spouští ho <see cref="SeoAuditLauncher"/> ve vlastním scope tenantu.
    /// </summary>
    public sealed class SeoAuditRunner
    {
        /// <summary>Název pojmenovaného HTTP klienta auditu (bez automatického přesměrování).</summary>
        public const string HttpClientName = "PV.GoogleSearchConsoleModule.Audit";

        /// <summary>Po kolika stránkách se ukládají změny do databáze.</summary>
        private const int SaveBatchSize = 25;

        /// <summary>Počet výsledků mazaných najednou při úklidu starých běhů.</summary>
        private const int DeleteBatchSize = 500;

        private readonly ISession _session;
        private readonly ISiteService _siteService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IClock _clock;
        private readonly SeoAuditCoordinator _coordinator;
        private readonly SeoAuditAnalysisService _analysis;
        private readonly ILogger<SeoAuditRunner> _logger;

        /// <summary>
        /// Vytvoří runner.
        /// </summary>
        /// <param name="session">Session YesSql scope běhu.</param>
        /// <param name="siteService">Nastavení webu (nastavení auditu, základní URL).</param>
        /// <param name="httpClientFactory">Továrna HTTP klientů.</param>
        /// <param name="clock">Hodiny.</param>
        /// <param name="coordinator">Průběh pro administraci.</param>
        /// <param name="analysis">Vyhodnocení pravidel po procházení.</param>
        /// <param name="logger">Logger.</param>
        public SeoAuditRunner(
            ISession session,
            ISiteService siteService,
            IHttpClientFactory httpClientFactory,
            IClock clock,
            SeoAuditCoordinator coordinator,
            SeoAuditAnalysisService analysis,
            ILogger<SeoAuditRunner> logger)
        {
            _session = session;
            _siteService = siteService;
            _httpClientFactory = httpClientFactory;
            _clock = clock;
            _coordinator = coordinator;
            _analysis = analysis;
            _logger = logger;
        }

        /// <summary>
        /// Zjistí úvodní adresu auditu: z nastavení auditu, jinak základní URL webu.
        /// </summary>
        /// <param name="settings">Nastavení auditu.</param>
        /// <param name="siteBaseUrl">Základní URL webu z nastavení OrchardCore.</param>
        /// <returns>Absolutní adresa <c>http</c>/<c>https</c>, nebo <c>null</c>.</returns>
        public static Uri? ResolveStartUri(SeoAuditSettings settings, string? siteBaseUrl)
        {
            var value = !string.IsNullOrWhiteSpace(settings.StartUrl) ? settings.StartUrl : siteBaseUrl;
            if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return null;
            }

            // Normalizace sjednotí host a port s adresami nalezenými při procházení.
            return SeoAuditUrl.Normalize(uri.AbsoluteUri, uri);
        }

        /// <summary>
        /// Provede běh.
        /// </summary>
        /// <param name="trigger">Co běh spustilo.</param>
        /// <param name="startedBy">Uživatel (u ručního spuštění).</param>
        /// <param name="userCancellation">Zrušení uživatelem.</param>
        /// <param name="applicationStopping">Vypínání aplikace (běh se označí jako přerušený).</param>
        /// <returns>Úloha běhu.</returns>
        public async Task RunAsync(SeoAuditTrigger trigger, string? startedBy, CancellationToken userCancellation, CancellationToken applicationStopping)
        {
            var site = await _siteService.GetSiteSettingsAsync();
            var settings = site.GetOrCreate<SeoAuditSettings>();
            var startUri = ResolveStartUri(settings, site.BaseUrl);

            var run = new SeoAuditRun
            {
                RunId = IdGenerator.GenerateId(),
                Status = SeoAuditRunStatus.Running,
                Trigger = trigger,
                StartedBy = startedBy,
                StartedUtc = _clock.UtcNow,
                StartUrl = startUri?.AbsoluteUri ?? settings.StartUrl ?? string.Empty,
            };

            if (startUri == null)
            {
                run.Status = SeoAuditRunStatus.Failed;
                run.Error = "Start URL is not set";
                run.FinishedUtc = _clock.UtcNow;
                await _session.SaveAsync(run);
                await _session.SaveChangesAsync();
                return;
            }

            await _session.SaveAsync(run);
            await _session.SaveChangesAsync();
            _coordinator.Report(run.RunId, 0, 0, null);

            var options = new SeoAuditCrawlOptions(
                startUri,
                settings.UseSitemap,
                Uri.TryCreate(settings.SitemapUrl?.Trim(), UriKind.Absolute, out var sitemapUri) ? sitemapUri : null,
                settings.FollowLinks,
                Math.Clamp(settings.MaxPages, SeoAuditSettings.MinPages, SeoAuditSettings.MaxPagesLimit),
                Math.Clamp(settings.MaxDepth, 1, SeoAuditSettings.MaxDepthLimit),
                TimeSpan.FromMilliseconds(Math.Clamp(settings.DelayMs, SeoAuditSettings.MinDelayMs, SeoAuditSettings.MaxDelayMs)));

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(userCancellation, applicationStopping);
            var pending = new List<SeoAuditPage>();
            var crawler = new SeoAuditCrawler(_httpClientFactory.CreateClient(HttpClientName), _logger);

            try
            {
                var summary = await crawler.CrawlAsync(
                    options,
                    async page =>
                    {
                        page.RunId = run.RunId;
                        run.PagesCrawled++;
                        if (page.BlockedByRobots)
                        {
                            run.PagesBlocked++;
                        }
                        else if (page.StatusCode == 0 || page.StatusCode >= 400)
                        {
                            run.PagesWithErrors++;
                        }

                        await _session.SaveAsync(page);
                        pending.Add(page);
                        if (pending.Count >= SaveBatchSize)
                        {
                            await FlushAsync(run, pending);
                        }
                    },
                    progress => _coordinator.Report(run.RunId, progress.Processed, progress.Queued, progress.CurrentUrl),
                    linked.Token);

                run.RobotsStatusCode = summary.RobotsStatusCode;
                run.SitemapUrls = summary.SitemapUrls;
                run.LimitReached = summary.LimitReached;
                run.Status = SeoAuditRunStatus.Completed;
            }
            catch (OperationCanceledException) when (linked.IsCancellationRequested)
            {
                run.Status = applicationStopping.IsCancellationRequested ? SeoAuditRunStatus.Interrupted : SeoAuditRunStatus.Cancelled;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SEO audit {RunId} selhal", run.RunId);
                run.Status = SeoAuditRunStatus.Failed;
                run.Error = ex.Message;
            }

            run.FinishedUtc = _clock.UtcNow;
            await FlushAsync(run, pending);

            // Vyhodnocení pravidel i u zastaveného běhu (nad tím, co se stihlo projít).
            if (run.Status is SeoAuditRunStatus.Completed or SeoAuditRunStatus.Cancelled && run.PagesCrawled > 0)
            {
                try
                {
                    await _analysis.AnalyzeAsync(run, applicationStopping);
                }
                catch (OperationCanceledException) when (applicationStopping.IsCancellationRequested)
                {
                    // Vyhodnocení lze spustit znovu z administrace.
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SEO audit {RunId}: vyhodnocení pravidel selhalo", run.RunId);
                }
            }

            try
            {
                await DeleteOldRunsAsync(Math.Clamp(settings.KeepRuns, 1, SeoAuditSettings.MaxKeepRuns));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SEO audit: úklid starých běhů selhal");
            }
        }

        /// <summary>
        /// Uloží rozpracované výsledky a stav běhu a uvolní uložené výsledky ze session (kvůli paměti).
        /// </summary>
        /// <param name="run">Běh.</param>
        /// <param name="pending">Výsledky uložené od posledního zápisu.</param>
        private async Task FlushAsync(SeoAuditRun run, List<SeoAuditPage> pending)
        {
            await _session.SaveAsync(run);
            await _session.SaveChangesAsync();

            foreach (var page in pending)
            {
                _session.Detach(page);
            }

            pending.Clear();
        }

        /// <summary>
        /// Smaže běhy nad počet uchovávaných i s jejich výsledky (nejstarší první).
        /// </summary>
        /// <param name="keepRuns">Počet uchovávaných běhů.</param>
        private async Task DeleteOldRunsAsync(int keepRuns)
        {
            var oldRuns = (await _session.Query<SeoAuditRun, SeoAuditRunIndex>()
                .OrderByDescending(x => x.StartedUtc)
                .Skip(keepRuns)
                .ListAsync()).ToList();

            foreach (var oldRun in oldRuns)
            {
                var runId = oldRun.RunId;
                while (true)
                {
                    var pages = (await _session.Query<SeoAuditPage, SeoAuditPageIndex>(x => x.RunId == runId)
                        .Take(DeleteBatchSize)
                        .ListAsync()).ToList();

                    if (pages.Count == 0)
                    {
                        break;
                    }

                    foreach (var page in pages)
                    {
                        _session.Delete(page);
                    }

                    await _session.SaveChangesAsync();
                }

                _session.Delete(oldRun);
                await _session.SaveChangesAsync();
            }
        }
    }
}
