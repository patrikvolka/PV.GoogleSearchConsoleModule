using Microsoft.Extensions.Localization;
using PV.GoogleSearchConsoleModule.Indexing.Models;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Indexing.Services
{
    /// <summary>
    /// Lokalizované texty kontroly indexace: verdikty, stavy pokrytí od Googlu a chyby.
    /// </summary>
    public sealed class IndexingTexts
    {
        private readonly IGoogleSearchConsoleErrorLocalizer _errorLocalizer;

        /// <summary>
        /// Lokalizace textů.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="errorLocalizer">Hlášky chyb Google Search Console.</param>
        /// <param name="localizer">Lokalizace textů.</param>
        public IndexingTexts(IGoogleSearchConsoleErrorLocalizer errorLocalizer, IStringLocalizer<IndexingTexts> localizer)
        {
            _errorLocalizer = errorLocalizer;
            S = localizer;
        }

        /// <summary>
        /// Vrátí název stavu stránky podle výsledku kontroly.
        /// </summary>
        /// <param name="page">Sledovaná stránka.</param>
        /// <returns>Lokalizovaný název.</returns>
        public string GetStatusName(IndexingPage page) => GetStatus(page) switch
        {
            IndexingPageFilter.Indexed => S["Indexed"],
            IndexingPageFilter.NotIndexed => page.Result?.Verdict == "FAIL" ? S["Not indexed (error)"] : S["Not indexed"],
            IndexingPageFilter.Failed => S["Inspection failed"],
            IndexingPageFilter.NotInspected => S["Not inspected yet"],
            _ => S["Unknown"],
        };

        /// <summary>
        /// Vrátí třídu odznaku (Bootstrap) pro stav stránky.
        /// </summary>
        /// <param name="page">Sledovaná stránka.</param>
        /// <returns>Třída CSS.</returns>
        public static string GetStatusCss(IndexingPage page) => GetStatus(page) switch
        {
            IndexingPageFilter.Indexed => "text-bg-success",
            IndexingPageFilter.NotIndexed => page.Result?.Verdict == "FAIL" ? "text-bg-danger" : "text-bg-warning",
            IndexingPageFilter.Failed => "text-bg-danger",
            _ => "text-bg-secondary",
        };

        /// <summary>
        /// Přeloží stav pokrytí, jak ho vrací Google (anglicky); neznámý stav vrátí beze změny.
        /// </summary>
        /// <param name="coverageState">Stav pokrytí z API.</param>
        /// <returns>Lokalizovaný text, nebo <c>null</c>.</returns>
        public string? GetCoverageState(string? coverageState)
        {
            if (string.IsNullOrWhiteSpace(coverageState))
            {
                return null;
            }

            return Normalize(coverageState) switch
            {
                "submitted and indexed" => S["Submitted and indexed"],
                "indexed, not submitted in sitemap" => S["Indexed, not submitted in sitemap"],
                "indexed, though blocked by robots.txt" => S["Indexed, though blocked by robots.txt"],
                "page indexed without content" => S["Page indexed without content"],
                "crawled - currently not indexed" => S["Crawled - currently not indexed"],
                "discovered - currently not indexed" => S["Discovered - currently not indexed"],
                "excluded by 'noindex' tag" => S["Excluded by 'noindex' tag"],
                "submitted url marked 'noindex'" => S["Submitted URL marked 'noindex'"],
                "blocked by robots.txt" => S["Blocked by robots.txt"],
                "blocked due to unauthorized request (401)" => S["Blocked due to unauthorized request (401)"],
                "blocked due to access forbidden (403)" => S["Blocked due to access forbidden (403)"],
                "blocked due to other 4xx issue" => S["Blocked due to other 4xx issue"],
                "not found (404)" => S["Not found (404)"],
                "soft 404" => S["Soft 404"],
                "server error (5xx)" => S["Server error (5xx)"],
                "redirect error" => S["Redirect error"],
                "page with redirect" => S["Page with redirect"],
                "alternate page with proper canonical tag" => S["Alternate page with proper canonical tag"],
                "duplicate without user-selected canonical" => S["Duplicate without user-selected canonical"],
                "duplicate, google chose different canonical than user" => S["Duplicate, Google chose different canonical than user"],
                "duplicate, submitted url not selected as canonical" => S["Duplicate, submitted URL not selected as canonical"],
                "url is unknown to google" => S["URL is unknown to Google"],
                _ => coverageState,
            };
        }

        /// <summary>
        /// Přeloží, zda indexaci nebrání <c>noindex</c> (<c>indexingState</c>).
        /// </summary>
        /// <param name="value">Hodnota z API.</param>
        /// <returns>Lokalizovaný text, nebo <c>null</c>.</returns>
        public string? GetIndexingState(string? value) => value switch
        {
            null or "" => null,
            "INDEXING_ALLOWED" => S["Allowed"],
            "BLOCKED_BY_META_TAG" => S["Blocked by the noindex meta tag"],
            "BLOCKED_BY_HTTP_HEADER" => S["Blocked by the X-Robots-Tag HTTP header"],
            "BLOCKED_BY_ROBOTS_TXT" => S["Blocked by robots.txt"],
            "INDEXING_STATE_UNSPECIFIED" => S["Unknown"],
            _ => value,
        };

        /// <summary>
        /// Přeloží stav podle robots.txt (<c>robotsTxtState</c>).
        /// </summary>
        /// <param name="value">Hodnota z API.</param>
        /// <returns>Lokalizovaný text, nebo <c>null</c>.</returns>
        public string? GetRobotsTxtState(string? value) => value switch
        {
            null or "" => null,
            "ALLOWED" => S["Allowed"],
            "DISALLOWED" => S["Disallowed"],
            "ROBOTS_TXT_STATE_UNSPECIFIED" => S["Unknown"],
            _ => value,
        };

        /// <summary>
        /// Přeloží výsledek posledního stažení stránky Googlem (<c>pageFetchState</c>).
        /// </summary>
        /// <param name="value">Hodnota z API.</param>
        /// <returns>Lokalizovaný text, nebo <c>null</c>.</returns>
        public string? GetPageFetchState(string? value) => value switch
        {
            null or "" => null,
            "SUCCESSFUL" => S["Successful"],
            "SOFT_404" => S["Soft 404"],
            "BLOCKED_ROBOTS_TXT" => S["Blocked by robots.txt"],
            "NOT_FOUND" => S["Not found (404)"],
            "ACCESS_DENIED" => S["Unauthorized request (401)"],
            "SERVER_ERROR" => S["Server error (5xx)"],
            "REDIRECT_ERROR" => S["Redirect error"],
            "ACCESS_FORBIDDEN" => S["Access forbidden (403)"],
            "BLOCKED_4XX" => S["Other 4xx error"],
            "INTERNAL_CRAWL_ERROR" => S["Internal crawl error"],
            "INVALID_URL" => S["Invalid URL"],
            "PAGE_FETCH_STATE_UNSPECIFIED" => S["Unknown"],
            _ => value,
        };

        /// <summary>
        /// Přeloží robota, kterým Google stránku procházel (<c>crawledAs</c>).
        /// </summary>
        /// <param name="value">Hodnota z API.</param>
        /// <returns>Lokalizovaný text, nebo <c>null</c>.</returns>
        public string? GetCrawledAs(string? value) => value switch
        {
            null or "" or "CRAWLING_USER_AGENT_UNSPECIFIED" => null,
            "MOBILE" => S["Smartphone"],
            "DESKTOP" => S["Desktop"],
            _ => value,
        };

        /// <summary>
        /// Přeloží verdikt rozšířených výsledků.
        /// </summary>
        /// <param name="value">Hodnota z API.</param>
        /// <returns>Lokalizovaný text, nebo <c>null</c>.</returns>
        public string? GetRichResultsVerdict(string? value) => value switch
        {
            null or "" or "VERDICT_UNSPECIFIED" => null,
            "PASS" => S["Valid"],
            "PARTIAL" => S["Valid with warnings"],
            "FAIL" => S["Invalid"],
            "NEUTRAL" => S["Not detected"],
            _ => value,
        };

        /// <summary>
        /// Zda Google zvolil jinou kanonickou adresu, než uvádí stránka (nebo než je adresa stránky, když stránka
        /// canonical neuvádí).
        /// </summary>
        /// <param name="page">Sledovaná stránka.</param>
        /// <returns><c>true</c> při nesouladu; bez výsledku nebo bez canonicalu Googlu <c>false</c>.</returns>
        public static bool HasCanonicalMismatch(IndexingPage page)
        {
            var google = page.Result?.GoogleCanonical;
            if (string.IsNullOrWhiteSpace(google))
            {
                return false;
            }

            var expected = string.IsNullOrWhiteSpace(page.Result!.UserCanonical) ? page.Url : page.Result.UserCanonical;
            return !IsSameUrl(google, expected);
        }

        /// <summary>
        /// Porovná dvě adresy bez ohledu na velikost písmen schématu a hostu a na lomítko na konci cesty.
        /// </summary>
        /// <param name="first">První adresa.</param>
        /// <param name="second">Druhá adresa.</param>
        /// <returns><c>true</c>, pokud jde o stejnou adresu.</returns>
        public static bool IsSameUrl(string? first, string? second)
        {
            if (!Uri.TryCreate(first, UriKind.Absolute, out var a) || !Uri.TryCreate(second, UriKind.Absolute, out var b))
            {
                return string.Equals(first, second, StringComparison.Ordinal);
            }

            return string.Equals(a.Scheme, b.Scheme, StringComparison.OrdinalIgnoreCase)
                && string.Equals(a.Host, b.Host, StringComparison.OrdinalIgnoreCase)
                && a.Port == b.Port
                && string.Equals(a.AbsolutePath.TrimEnd('/'), b.AbsolutePath.TrimEnd('/'), StringComparison.Ordinal)
                && string.Equals(a.Query, b.Query, StringComparison.Ordinal);
        }

        /// <summary>
        /// Vrátí hlášku pro chybu, kvůli které se kontroly zastavily, nebo pro chybu kontroly stránky.
        /// </summary>
        /// <param name="error">
        /// Název <see cref="GoogleSearchConsoleErrorKind"/> nebo <see cref="IndexingState.BaseUrlMissingError"/>.
        /// </param>
        /// <returns>Lokalizovaná hláška.</returns>
        public string GetErrorMessage(string? error)
        {
            if (error == IndexingState.BaseUrlMissingError)
            {
                return S["The page addresses cannot be built: the Search Console property is a domain property and the base URL of the website is not set (Settings → General)."];
            }

            if (Enum.TryParse<GoogleSearchConsoleErrorKind>(error, out var kind) && kind != GoogleSearchConsoleErrorKind.Unknown)
            {
                return _errorLocalizer.GetMessage(new GoogleSearchConsoleException(kind, string.Empty));
            }

            return S["Google could not inspect the address. Check that it belongs to the Search Console property."];
        }

        /// <summary>
        /// Zařadí stránku do skupiny přehledu podle poslední kontroly.
        /// </summary>
        /// <param name="page">Sledovaná stránka.</param>
        /// <returns>Skupina (<see cref="IndexingPageFilter.All"/> = neznámý verdikt).</returns>
        public static IndexingPageFilter GetStatus(IndexingPage page)
        {
            if (page.LastError != null)
            {
                return IndexingPageFilter.Failed;
            }

            return page.Result?.Verdict switch
            {
                null when page.LastInspectedUtc == null => IndexingPageFilter.NotInspected,
                "PASS" or "PARTIAL" => IndexingPageFilter.Indexed,
                "FAIL" or "NEUTRAL" => IndexingPageFilter.NotIndexed,
                _ => IndexingPageFilter.All,
            };
        }

        /// <summary>
        /// Sjednotí text stavu pro porovnání: malá písmena, rovné apostrofy a spojovníky místo pomlček.
        /// </summary>
        /// <param name="value">Text z API.</param>
        /// <returns>Normalizovaný text.</returns>
        private static string Normalize(string value)
            => value.Trim().ToLowerInvariant()
                .Replace('‘', '\'').Replace('’', '\'')
                .Replace('–', '-').Replace('—', '-');
    }
}
