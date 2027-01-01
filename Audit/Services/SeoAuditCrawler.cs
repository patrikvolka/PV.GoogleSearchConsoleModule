using System.Diagnostics;
using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using PV.GoogleSearchConsoleModule.Audit.Models;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Parametry jednoho procházení webu.
    /// </summary>
    /// <param name="StartUri">Úvodní adresa.</param>
    /// <param name="UseSitemap">Zda brát adresy i ze sitemapy.</param>
    /// <param name="SitemapUri">Adresa sitemapy; <c>null</c> = z <c>robots.txt</c>, jinak <c>/sitemap.xml</c>.</param>
    /// <param name="FollowLinks">Zda procházet odkazy.</param>
    /// <param name="MaxPages">Nejvyšší počet zpracovaných adres.</param>
    /// <param name="MaxDepth">Nejvyšší hloubka prokliku.</param>
    /// <param name="Delay">Prodleva mezi požadavky.</param>
    public sealed record SeoAuditCrawlOptions(
        Uri StartUri,
        bool UseSitemap,
        Uri? SitemapUri,
        bool FollowLinks,
        int MaxPages,
        int MaxDepth,
        TimeSpan Delay);

    /// <summary>
    /// Souhrn procházení.
    /// </summary>
    /// <param name="RobotsStatusCode">HTTP stav <c>robots.txt</c>; 0 = nepodařilo se načíst.</param>
    /// <param name="SitemapUrls">Počet adres webu ve sitemapě.</param>
    /// <param name="LimitReached">Zda procházení skončilo na limitu stránek a zůstaly neprojité adresy.</param>
    public sealed record SeoAuditCrawlSummary(int RobotsStatusCode, int SitemapUrls, bool LimitReached);

    /// <summary>
    /// Průběh procházení.
    /// </summary>
    /// <param name="Processed">Zpracované adresy.</param>
    /// <param name="Queued">Adresy ve frontě.</param>
    /// <param name="CurrentUrl">Naposledy zpracovaná adresa.</param>
    public sealed record SeoAuditCrawlProgress(int Processed, int Queued, string CurrentUrl);

    /// <summary>
    /// Prochází web jako vyhledávací robot: respektuje <c>robots.txt</c>, začne úvodní adresou, prochází odkazy do šířky
    /// (hloubka = počet prokliků) a nakonec adresy ze sitemapy, na které žádný odkaz nevedl. Požadavky posílá po jednom
    /// s prodlevou, přesměrování sleduje ručně (kvůli řetězcům). S databází nepracuje: každý výsledek předá volajícímu.
    /// </summary>
    public sealed class SeoAuditCrawler
    {
        /// <summary>Název robota v <c>robots.txt</c> (produktový token hlavičky User-Agent).</summary>
        public const string RobotName = "PVSeoAudit";

        /// <summary>Hlavička User-Agent požadavků auditu.</summary>
        public const string UserAgent = RobotName + "/3.0.2 (Orchard Core SEO audit)";

        /// <summary>Nejvyšší počet přesměrování v řetězci.</summary>
        private const int MaxRedirects = 10;

        /// <summary>Největší načítaná velikost HTML stránky (bajty); delší se zkrátí.</summary>
        private const int MaxHtmlBytes = 5 * 1024 * 1024;

        /// <summary>Nejvyšší počet načtených souborů sitemap (včetně indexů).</summary>
        private const int MaxSitemapFiles = 20;

        /// <summary>Nejdelší respektovaná prodleva <c>Crawl-delay</c>.</summary>
        private static readonly TimeSpan _maxCrawlDelay = TimeSpan.FromSeconds(10);

        private readonly HttpClient _httpClient;
        private readonly ILogger _logger;

        /// <summary>
        /// Vytvoří crawler.
        /// </summary>
        /// <param name="httpClient">HTTP klient bez automatického přesměrování (pojmenovaný klient auditu).</param>
        /// <param name="logger">Logger.</param>
        public SeoAuditCrawler(HttpClient httpClient, ILogger logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        /// <summary>
        /// Projde web.
        /// </summary>
        /// <param name="options">Parametry.</param>
        /// <param name="onPage">Zpracování výsledku jedné adresy (uložení); volá se postupně, nikdy souběžně.</param>
        /// <param name="onProgress">Hlášení průběhu.</param>
        /// <param name="cancellationToken">Zrušení (uživatelem nebo při vypínání aplikace).</param>
        /// <returns>Souhrn procházení.</returns>
        /// <exception cref="OperationCanceledException">Procházení bylo zrušeno.</exception>
        public async Task<SeoAuditCrawlSummary> CrawlAsync(
            SeoAuditCrawlOptions options,
            Func<SeoAuditPage, Task> onPage,
            Action<SeoAuditCrawlProgress> onProgress,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(onPage);
            ArgumentNullException.ThrowIfNull(onProgress);

            var start = options.StartUri;
            var (robots, robotsStatus) = await LoadRobotsAsync(start, cancellationToken);
            var delay = robots.CrawlDelaySeconds is { } crawlDelay
                ? TimeSpan.FromSeconds(Math.Max(options.Delay.TotalSeconds, Math.Min(crawlDelay, _maxCrawlDelay.TotalSeconds)))
                : options.Delay;

            var sitemapUris = options.UseSitemap
                ? await LoadSitemapUrlsAsync(options, robots, cancellationToken)
                : [];
            var sitemapKeys = sitemapUris.Select(SeoAuditUrl.Key).ToHashSet(StringComparer.Ordinal);

            var queue = new Queue<QueueItem>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            Enqueue(new QueueItem(start, 0, SeoAuditPageSource.Start, null));

            var sitemapPhase = false;
            var processed = 0;
            var limitReached = false;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (queue.Count == 0 && !sitemapPhase)
                {
                    // Adresy ze sitemapy, na které nevedl žádný procházený odkaz (hloubka -1).
                    sitemapPhase = true;
                    foreach (var uri in sitemapUris)
                    {
                        Enqueue(new QueueItem(uri, -1, SeoAuditPageSource.Sitemap, null));
                    }
                }

                if (queue.Count == 0)
                {
                    break;
                }

                if (processed >= options.MaxPages)
                {
                    limitReached = true;
                    break;
                }

                var item = queue.Dequeue();
                var key = SeoAuditUrl.Key(item.Uri);
                var page = new SeoAuditPage
                {
                    Url = key,
                    Depth = item.Depth,
                    Source = item.Source,
                    FoundOn = item.FoundOn,
                    InSitemap = sitemapKeys.Contains(key),
                };

                IReadOnlyList<Uri> links = [];
                Uri? redirectTarget = null;

                if (!robots.IsAllowed(item.Uri.PathAndQuery))
                {
                    page.BlockedByRobots = true;
                }
                else
                {
                    if (processed > 0)
                    {
                        await Task.Delay(delay, cancellationToken);
                    }

                    (links, redirectTarget) = await FetchAsync(item.Uri, start, page, cancellationToken);
                }

                await onPage(page);
                processed++;
                onProgress(new SeoAuditCrawlProgress(processed, queue.Count, key));

                if (redirectTarget != null && SeoAuditUrl.IsSameSite(redirectTarget, start) && !SeoAuditUrl.IsAsset(redirectTarget))
                {
                    Enqueue(new QueueItem(redirectTarget, item.Depth, SeoAuditPageSource.Redirect, key));
                }

                if (options.FollowLinks && item.Depth >= 0 && item.Depth < options.MaxDepth)
                {
                    foreach (var link in links)
                    {
                        if (!SeoAuditUrl.IsAsset(link))
                        {
                            Enqueue(new QueueItem(link, item.Depth + 1, SeoAuditPageSource.Link, key));
                        }
                    }
                }
            }

            return new SeoAuditCrawlSummary(robotsStatus, sitemapUris.Count, limitReached);

            void Enqueue(QueueItem queueItem)
            {
                if (seen.Add(SeoAuditUrl.Key(queueItem.Uri)))
                {
                    queue.Enqueue(queueItem);
                }
            }
        }

        /// <summary>
        /// Načte adresu, sleduje přesměrování a u HTML stránky zpracuje obsah.
        /// </summary>
        /// <param name="uri">Adresa.</param>
        /// <param name="site">Úvodní adresa auditu.</param>
        /// <param name="page">Výsledek, do kterého se údaje zapíší.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Interní odkazy stránky a cíl přesměrování (pokud adresa přesměrovává).</returns>
        private async Task<(IReadOnlyList<Uri> Links, Uri? RedirectTarget)> FetchAsync(
            Uri uri,
            Uri site,
            SeoAuditPage page,
            CancellationToken cancellationToken)
        {
            var stopwatch = Stopwatch.StartNew();
            var current = uri;

            try
            {
                for (var hop = 0; hop <= MaxRedirects; hop++)
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, current);
                    request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml;q=0.9,*/*;q=0.5");

                    using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                    var status = (int)response.StatusCode;

                    if (hop == 0)
                    {
                        page.StatusCode = status;
                    }

                    if (IsRedirect(response.StatusCode) && response.Headers.Location != null)
                    {
                        page.Redirects.Add(new SeoAuditRedirect(current.AbsoluteUri, status));
                        var next = SeoAuditUrl.Normalize(response.Headers.Location.OriginalString, current);
                        if (next == null)
                        {
                            page.Error = "Invalid redirect location";
                            break;
                        }

                        current = next;
                        if (!SeoAuditUrl.IsSameSite(next, site))
                        {
                            // Přesměrování mimo web se dál nesleduje.
                            page.FinalUrl = next.AbsoluteUri;
                            break;
                        }

                        continue;
                    }

                    page.ResponseTimeMs = (int)stopwatch.ElapsedMilliseconds;

                    if (hop > 0)
                    {
                        // Obsah cíle se zpracuje jako samostatná adresa (zařadí ji volající).
                        page.FinalUrl = current.AbsoluteUri;
                        page.FinalStatusCode = status;
                        return ([], current);
                    }

                    page.ContentType = response.Content.Headers.ContentType?.MediaType;
                    if (response.Headers.TryGetValues("X-Robots-Tag", out var robotsTag))
                    {
                        page.XRobotsTag = string.Join(", ", robotsTag);
                    }

                    if (response.StatusCode == HttpStatusCode.OK && IsHtml(page.ContentType))
                    {
                        var html = await ReadHtmlAsync(response, page, cancellationToken);
                        page.ResponseTimeMs = (int)stopwatch.ElapsedMilliseconds;
                        page.IsHtml = true;
                        return (SeoAuditHtmlParser.Parse(html, current, site, page), null);
                    }

                    page.ContentLength = response.Content.Headers.ContentLength ?? 0;
                    return ([], null);
                }

                if (page.Redirects.Count > MaxRedirects)
                {
                    page.Error = "Too many redirects";
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                // Chyba spojení nebo vypršení času u jedné adresy procházení nezastaví.
                page.Error = ex is TaskCanceledException ? "Timeout" : ex.Message;
                _logger.LogDebug(ex, "SEO audit: adresu {Url} se nepodařilo načíst", current);
            }

            page.ResponseTimeMs = (int)stopwatch.ElapsedMilliseconds;
            return ([], page.FinalUrl != null && Uri.TryCreate(page.FinalUrl, UriKind.Absolute, out var final) ? final : null);
        }

        /// <summary>
        /// Načte tělo HTML stránky nejvýše do <see cref="MaxHtmlBytes"/> a dekóduje ho podle hlavičky (výchozí UTF-8).
        /// </summary>
        /// <param name="response">Odpověď.</param>
        /// <param name="page">Výsledek (zapíše se velikost).</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>HTML.</returns>
        private static async Task<string> ReadHtmlAsync(HttpResponseMessage response, SeoAuditPage page, CancellationToken cancellationToken)
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                var allowed = Math.Min(read, MaxHtmlBytes - (int)buffer.Length);
                buffer.Write(chunk, 0, allowed);
                if (buffer.Length >= MaxHtmlBytes)
                {
                    break;
                }
            }

            page.ContentLength = response.Content.Headers.ContentLength ?? buffer.Length;

            var encoding = Encoding.UTF8;
            var charset = response.Content.Headers.ContentType?.CharSet?.Trim('"', ' ');
            if (!string.IsNullOrEmpty(charset))
            {
                try
                {
                    encoding = Encoding.GetEncoding(charset);
                }
                catch (ArgumentException)
                {
                    // Neznámá znaková sada: zůstane UTF-8.
                }
            }

            return encoding.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        }

        /// <summary>
        /// Načte a zpracuje <c>robots.txt</c> webu. Chybějící nebo nedostupný soubor povoluje vše.
        /// </summary>
        /// <param name="start">Úvodní adresa.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Pravidla a HTTP stav souboru (0 = nepodařilo se načíst).</returns>
        private async Task<(RobotsTxtRules Rules, int StatusCode)> LoadRobotsAsync(Uri start, CancellationToken cancellationToken)
        {
            var robotsUri = new Uri(start, "/robots.txt");
            try
            {
                using var response = await _httpClient.GetAsync(robotsUri, cancellationToken);
                var status = (int)response.StatusCode;
                if (!response.IsSuccessStatusCode)
                {
                    return (RobotsTxtRules.AllowAll, status);
                }

                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                return (RobotsTxtRules.Parse(content, RobotName), status);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                _logger.LogWarning(ex, "SEO audit: robots.txt webu {Url} se nepodařilo načíst", robotsUri);
                return (RobotsTxtRules.AllowAll, 0);
            }
        }

        /// <summary>
        /// Načte adresy webu ze sitemapy (včetně indexů sitemap). Zdroj: nastavení, jinak <c>robots.txt</c>, jinak
        /// <c>/sitemap.xml</c>.
        /// </summary>
        /// <param name="options">Parametry procházení.</param>
        /// <param name="robots">Pravidla <c>robots.txt</c> (adresy sitemap).</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Adresy stránek webu bez duplicit.</returns>
        private async Task<List<Uri>> LoadSitemapUrlsAsync(SeoAuditCrawlOptions options, RobotsTxtRules robots, CancellationToken cancellationToken)
        {
            var start = options.StartUri;
            var pending = new Queue<Uri>();

            if (options.SitemapUri != null)
            {
                pending.Enqueue(options.SitemapUri);
            }
            else
            {
                foreach (var sitemap in robots.Sitemaps)
                {
                    if (SeoAuditUrl.Normalize(sitemap, start) is { } uri && SeoAuditUrl.IsSameSite(uri, start))
                    {
                        pending.Enqueue(uri);
                    }
                }

                if (pending.Count == 0)
                {
                    pending.Enqueue(new Uri(start, "/sitemap.xml"));
                }
            }

            // Ze sitemapy se vezme víc adres, než je limit stránek: část už najdou odkazy.
            var maxUrls = options.MaxPages * 2;
            var result = new List<Uri>();
            var seenUrls = new HashSet<string>(StringComparer.Ordinal);
            var seenSitemaps = new HashSet<string>(StringComparer.Ordinal);
            var files = 0;

            while (pending.Count > 0 && files < MaxSitemapFiles && result.Count < maxUrls)
            {
                var sitemapUri = pending.Dequeue();
                if (!seenSitemaps.Add(sitemapUri.AbsoluteUri))
                {
                    continue;
                }

                files++;

                try
                {
                    using var response = await _httpClient.GetAsync(sitemapUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogInformation("SEO audit: sitemapa {Url} vrátila stav {StatusCode}", sitemapUri, (int)response.StatusCode);
                        continue;
                    }

                    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    var content = SitemapParser.Parse(stream, maxUrls);

                    foreach (var location in content.Locations)
                    {
                        if (SeoAuditUrl.Normalize(location, sitemapUri) is not { } uri || !SeoAuditUrl.IsSameSite(uri, start))
                        {
                            continue;
                        }

                        if (content.IsIndex)
                        {
                            pending.Enqueue(uri);
                        }
                        else if (!SeoAuditUrl.IsAsset(uri) && seenUrls.Add(SeoAuditUrl.Key(uri)) && result.Count < maxUrls)
                        {
                            result.Add(uri);
                        }
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
                {
                    _logger.LogWarning(ex, "SEO audit: sitemapu {Url} se nepodařilo načíst", sitemapUri);
                }
            }

            return result;
        }

        /// <summary>
        /// Zda jde o stav přesměrování.
        /// </summary>
        /// <param name="status">HTTP stav.</param>
        /// <returns><c>true</c> pro 301, 302, 303, 307 a 308.</returns>
        private static bool IsRedirect(HttpStatusCode status)
            => status is HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.SeeOther
                or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;

        /// <summary>
        /// Zda typ obsahu je HTML.
        /// </summary>
        /// <param name="mediaType">Typ obsahu.</param>
        /// <returns><c>true</c> pro <c>text/html</c> a <c>application/xhtml+xml</c>.</returns>
        private static bool IsHtml(string? mediaType)
            => string.Equals(mediaType, "text/html", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mediaType, "application/xhtml+xml", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Položka fronty procházení.
        /// </summary>
        /// <param name="Uri">Adresa.</param>
        /// <param name="Depth">Hloubka prokliku (-1 = jen ze sitemapy).</param>
        /// <param name="Source">Odkud adresa pochází.</param>
        /// <param name="FoundOn">Stránka s odkazem.</param>
        private sealed record QueueItem(Uri Uri, int Depth, SeoAuditPageSource Source, string? FoundOn);
    }
}
