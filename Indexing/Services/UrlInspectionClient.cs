using Google.Apis.SearchConsole.v1;
using Google.Apis.SearchConsole.v1.Data;
using PV.GoogleSearchConsoleModule.Indexing.Models;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Indexing.Services
{
    /// <summary>
    /// Volá URL Inspection API (<c>urlInspection.index.inspect</c>) a převádí odpověď na <see cref="IndexingInspection"/>.
    /// </summary>
    public static class UrlInspectionClient
    {
        /// <summary>Kolik položek seznamů (sitemapy, odkazující adresy, problémy) se nejvýše ukládá.</summary>
        public const int MaxListItems = 20;

        /// <summary>
        /// Jazyk textů v odpovědi. Pevně angličtina, aby stav pokrytí šel spolehlivě rozpoznat a přeložit v <c>.po</c>.
        /// </summary>
        public const string LanguageCode = "en-US";

        /// <summary>
        /// Zkontroluje jednu adresu.
        /// </summary>
        /// <param name="service">Klient Search Console API.</param>
        /// <param name="siteUrl">Property v Search Console (adresa musí pod ni patřit).</param>
        /// <param name="url">Kontrolovaná adresa.</param>
        /// <param name="utcNow">Aktuální čas (UTC), uloží se jako čas kontroly.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Výsledek kontroly.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        public static async Task<IndexingInspection> InspectAsync(
            SearchConsoleService service, string siteUrl, string url, DateTime utcNow, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(service);

            InspectUrlIndexResponse response;
            try
            {
                response = await service.UrlInspection.Index.Inspect(new InspectUrlIndexRequest
                {
                    InspectionUrl = url,
                    SiteUrl = siteUrl,
                    LanguageCode = LanguageCode,
                }).ExecuteAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw GoogleSearchConsoleException.From(ex);
            }

            return Map(response.InspectionResult, utcNow);
        }

        /// <summary>
        /// Převede výsledek API na uložený výsledek kontroly.
        /// </summary>
        /// <param name="result">Výsledek kontroly z API (může chybět).</param>
        /// <param name="utcNow">Čas kontroly (UTC).</param>
        /// <returns>Výsledek kontroly.</returns>
        public static IndexingInspection Map(UrlInspectionResult? result, DateTime utcNow)
        {
            var status = result?.IndexStatusResult;
            var richResults = result?.RichResultsResult;

            return new IndexingInspection
            {
                InspectedUtc = utcNow,
                Verdict = status?.Verdict,
                CoverageState = status?.CoverageState,
                IndexingState = status?.IndexingState,
                RobotsTxtState = status?.RobotsTxtState,
                PageFetchState = status?.PageFetchState,
                CrawledAs = status?.CrawledAs,
                LastCrawlUtc = status?.LastCrawlTimeDateTimeOffset?.UtcDateTime,
                GoogleCanonical = status?.GoogleCanonical,
                UserCanonical = status?.UserCanonical,
                Sitemaps = Limit(status?.Sitemap),
                ReferringUrls = Limit(status?.ReferringUrls),
                RichResultsVerdict = richResults?.Verdict,
                RichResults = richResults?.DetectedItems?
                    .Where(detected => !string.IsNullOrEmpty(detected.RichResultType))
                    .Select(MapRichResult)
                    .ToList() ?? [],
                InspectionResultLink = result?.InspectionResultLink,
            };
        }

        /// <summary>
        /// Převede jeden typ rozšířených výsledků a sečte jeho problémy podle závažnosti.
        /// </summary>
        /// <param name="detected">Nalezený typ z API.</param>
        /// <returns>Souhrn typu.</returns>
        private static IndexingRichResult MapRichResult(DetectedItems detected)
        {
            var issues = detected.Items?
                .SelectMany(item => item.Issues ?? [])
                .ToList() ?? [];

            return new IndexingRichResult
            {
                Type = detected.RichResultType,
                Items = detected.Items?.Count ?? 0,
                Errors = issues.Count(issue => string.Equals(issue.Severity, "ERROR", StringComparison.OrdinalIgnoreCase)),
                Warnings = issues.Count(issue => string.Equals(issue.Severity, "WARNING", StringComparison.OrdinalIgnoreCase)),
                Issues = Limit(issues.Select(issue => issue.IssueMessage)),
            };
        }

        /// <summary>
        /// Odebere prázdné hodnoty a opakování a omezí počet na <see cref="MaxListItems"/>.
        /// </summary>
        /// <param name="values">Hodnoty.</param>
        /// <returns>Nový seznam.</returns>
        private static List<string> Limit(IEnumerable<string>? values)
            => values?
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .Take(MaxListItems)
                .ToList() ?? [];
    }
}
