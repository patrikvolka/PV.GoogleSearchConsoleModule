namespace PV.GoogleSearchConsoleModule.Indexing.Models
{
    /// <summary>
    /// Poslední kontrola sitemap (jediný dokument YesSql bez indexu): sitemapy odeslané v Search Console, sitemapy
    /// nalezené na webu a porovnání jejich adres se sledovanými stránkami.
    /// </summary>
    public class IndexingSitemapReport
    {
        /// <summary>Kolik položek seznamů porovnání se nejvýše ukládá.</summary>
        public const int MaxListedPages = 500;

        /// <summary>Id dokumentu (nutné, aby YesSql dokument po uložení znovu nevložil).</summary>
        public long Id { get; set; }

        /// <summary>Kdy kontrola proběhla (UTC).</summary>
        public DateTime CheckedUtc { get; set; }

        /// <summary>
        /// Chyba načtení seznamu sitemap z Search Console (název <see cref="PV.GoogleSearchConsoleModule.Services.GoogleSearchConsoleErrorKind"/>),
        /// jinak <c>null</c>.
        /// </summary>
        public string? GoogleError { get; set; }

        /// <summary>Sitemapy odeslané v Search Console.</summary>
        public List<IndexingGoogleSitemap> GoogleSitemaps { get; set; } = [];

        /// <summary>Sitemapy nalezené na webu (robots.txt, Search Console, výchozí adresa) včetně sitemap z indexů.</summary>
        public List<IndexingSiteSitemap> SiteSitemaps { get; set; } = [];

        /// <summary>Zda se podařilo načíst aspoň jednu adresu ze sitemap webu (jinak porovnání neproběhlo).</summary>
        public bool Compared { get; set; }

        /// <summary>Počet různých adres stránek ve sitemapách webu.</summary>
        public int SitemapUrlCount { get; set; }

        /// <summary>Zda čtení sitemap narazilo na limit souborů nebo adres (porovnání je neúplné).</summary>
        public bool LimitReached { get; set; }

        /// <summary>Počet sledovaných stránek v době kontroly.</summary>
        public int TrackedCount { get; set; }

        /// <summary>Počet sledovaných stránek, které v žádné sitemapě webu nejsou.</summary>
        public int MissingCount { get; set; }

        /// <summary>Sledované stránky, které v žádné sitemapě webu nejsou (nejvýše <see cref="MaxListedPages"/>).</summary>
        public List<IndexingSitemapPage> Missing { get; set; } = [];

        /// <summary>Počet adres ze sitemap, které nejsou mezi sledovanými stránkami.</summary>
        public int NotTrackedCount { get; set; }

        /// <summary>Adresy ze sitemap, které nejsou mezi sledovanými stránkami (nejvýše <see cref="MaxListedPages"/>).</summary>
        public List<string> NotTracked { get; set; } = [];

        /// <summary>Počet adres ze sitemap s jiným hostem nebo schématem, než má web.</summary>
        public int OtherHostCount { get; set; }

        /// <summary>Příklad adresy s jiným hostem nebo schématem, nebo <c>null</c>.</summary>
        public string? OtherHostExample { get; set; }
    }

    /// <summary>
    /// Sitemapa odeslaná v Search Console (Sitemaps API, <c>sitemaps.list</c>).
    /// </summary>
    public class IndexingGoogleSitemap
    {
        /// <summary>Adresa sitemapy.</summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>Druh podle Googlu (<c>sitemap</c>, <c>rssFeed</c>, <c>atomFeed</c>, <c>urlList</c>…).</summary>
        public string? Type { get; set; }

        /// <summary>Zda jde o index sitemap.</summary>
        public bool IsIndex { get; set; }

        /// <summary>Zda Google sitemapu ještě nezpracoval.</summary>
        public bool IsPending { get; set; }

        /// <summary>Kdy byla sitemapa naposledy odeslána (UTC).</summary>
        public DateTime? LastSubmittedUtc { get; set; }

        /// <summary>Kdy si ji Google naposledy stáhl (UTC).</summary>
        public DateTime? LastDownloadedUtc { get; set; }

        /// <summary>Počet chyb, které Google v sitemapě našel.</summary>
        public long Errors { get; set; }

        /// <summary>Počet varování, která Google v sitemapě našel.</summary>
        public long Warnings { get; set; }

        /// <summary>Počet odeslaných adres (součet přes druhy obsahu).</summary>
        public long Submitted { get; set; }
    }

    /// <summary>
    /// Odkud se o sitemapě webu ví.
    /// </summary>
    public enum IndexingSitemapSource
    {
        /// <summary>Řádek <c>Sitemap:</c> v robots.txt (tam ji uvádí např. OrchardCore.Sitemaps).</summary>
        RobotsTxt,

        /// <summary>Odeslaná v Search Console.</summary>
        SearchConsole,

        /// <summary>Výchozí adresa <c>sitemap.xml</c> (robots.txt žádnou sitemapu neuvádí).</summary>
        Default,

        /// <summary>Uvedená v jiném indexu sitemap.</summary>
        Index,
    }

    /// <summary>
    /// Sitemapa nalezená na webu a výsledek jejího stažení.
    /// </summary>
    public class IndexingSiteSitemap
    {
        /// <summary>Adresa sitemapy.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Odkud se o sitemapě ví.</summary>
        public IndexingSitemapSource Source { get; set; }

        /// <summary>HTTP stav odpovědi; 0 = sitemapu se nepodařilo stáhnout (síť, časový limit).</summary>
        public int StatusCode { get; set; }

        /// <summary>Zda jde o index sitemap.</summary>
        public bool IsIndex { get; set; }

        /// <summary>Počet adres v sitemapě (u indexu počet sitemap).</summary>
        public int UrlCount { get; set; }
    }

    /// <summary>
    /// Sledovaná stránka v seznamu porovnání.
    /// </summary>
    public class IndexingSitemapPage
    {
        /// <summary>Id položky obsahu.</summary>
        public string ContentItemId { get; set; } = string.Empty;

        /// <summary>Název položky.</summary>
        public string? DisplayText { get; set; }

        /// <summary>Adresa stránky.</summary>
        public string Url { get; set; } = string.Empty;
    }
}
