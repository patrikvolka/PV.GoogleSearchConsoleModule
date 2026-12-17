namespace PV.GoogleSearchConsoleModule.Audit.Models
{
    /// <summary>
    /// Odkud se adresa do auditu dostala.
    /// </summary>
    public enum SeoAuditPageSource
    {
        /// <summary>Úvodní adresa.</summary>
        Start,

        /// <summary>Odkaz z jiné stránky webu.</summary>
        Link,

        /// <summary>Sitemapa (a žádný procházený odkaz na adresu nevedl).</summary>
        Sitemap,

        /// <summary>Cíl přesměrování.</summary>
        Redirect,
    }

    /// <summary>
    /// Jeden krok přesměrování.
    /// </summary>
    /// <param name="Url">Adresa, která přesměrovala.</param>
    /// <param name="StatusCode">HTTP stav přesměrování (301, 302, 307, 308…).</param>
    public sealed record SeoAuditRedirect(string Url, int StatusCode);

    /// <summary>
    /// Alternativní jazyková verze (<c>hreflang</c>).
    /// </summary>
    /// <param name="Language">Kód jazyka (<c>cs</c>, <c>en-US</c>, <c>x-default</c>).</param>
    /// <param name="Url">Adresa jazykové verze.</param>
    public sealed record SeoAuditHreflang(string Language, string Url);

    /// <summary>
    /// Výsledek jedné adresy v běhu SEO auditu (dokument YesSql). Uchovává údaje stránky, nad kterými se vyhodnocují
    /// pravidla auditu.
    /// </summary>
    public class SeoAuditPage
    {
        /// <summary>Id dokumentu YesSql (vyplňuje YesSql při uložení a načtení).</summary>
        public long Id { get; set; }

        /// <summary>Běh, do kterého výsledek patří.</summary>
        public string RunId { get; set; } = string.Empty;

        /// <summary>Procházená adresa (bez fragmentu).</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Hloubka prokliku od úvodní stránky; <c>-1</c> = nedosažitelná přes procházené odkazy (jen ze sitemapy).</summary>
        public int Depth { get; set; }

        /// <summary>Odkud se adresa do auditu dostala.</summary>
        public SeoAuditPageSource Source { get; set; }

        /// <summary>První stránka, na které byl nalezen odkaz na tuto adresu.</summary>
        public string? FoundOn { get; set; }

        /// <summary>Zda je adresa ve sitemapě.</summary>
        public bool InSitemap { get; set; }

        /// <summary>Zda <c>robots.txt</c> procházení adresy zakazuje (pak se nenačítala).</summary>
        public bool BlockedByRobots { get; set; }

        /// <summary>HTTP stav první odpovědi; 0 = nenačteno (chyba spojení nebo zákaz v <c>robots.txt</c>).</summary>
        public int StatusCode { get; set; }

        /// <summary>Popis chyby spojení.</summary>
        public string? Error { get; set; }

        /// <summary>Řetězec přesměrování (prázdný = bez přesměrování).</summary>
        public List<SeoAuditRedirect> Redirects { get; set; } = [];

        /// <summary>Cíl přesměrování (poslední adresa řetězce).</summary>
        public string? FinalUrl { get; set; }

        /// <summary>HTTP stav cíle přesměrování.</summary>
        public int FinalStatusCode { get; set; }

        /// <summary>Hlavička <c>Content-Type</c>.</summary>
        public string? ContentType { get; set; }

        /// <summary>Doba odezvy (ms) včetně přesměrování.</summary>
        public int ResponseTimeMs { get; set; }

        /// <summary>Velikost těla odpovědi (bajty).</summary>
        public long ContentLength { get; set; }

        /// <summary>Zda je odpověď HTML stránka s obsahem, který se analyzoval.</summary>
        public bool IsHtml { get; set; }

        /// <summary>Titulek (<c>&lt;title&gt;</c>).</summary>
        public string? Title { get; set; }

        /// <summary>Meta popis.</summary>
        public string? MetaDescription { get; set; }

        /// <summary>Meta robots (včetně <c>googlebot</c>).</summary>
        public string? MetaRobots { get; set; }

        /// <summary>Hlavička <c>X-Robots-Tag</c>.</summary>
        public string? XRobotsTag { get; set; }

        /// <summary>Kanonická adresa (absolutní).</summary>
        public string? Canonical { get; set; }

        /// <summary>Jazyk stránky (<c>&lt;html lang&gt;</c>).</summary>
        public string? Language { get; set; }

        /// <summary>Texty nadpisů H1.</summary>
        public List<string> H1 { get; set; } = [];

        /// <summary>Úrovně nadpisů H1–H6 v pořadí na stránce.</summary>
        public List<int> HeadingLevels { get; set; } = [];

        /// <summary>Počet obrázků.</summary>
        public int ImageCount { get; set; }

        /// <summary>Počet obrázků bez atributu <c>alt</c> (prázdný <c>alt</c> u dekorativních obrázků je v pořádku).</summary>
        public int ImagesWithoutAlt { get; set; }

        /// <summary>Počet slov viditelného textu.</summary>
        public int WordCount { get; set; }

        /// <summary>Alternativní jazykové verze.</summary>
        public List<SeoAuditHreflang> Hreflang { get; set; } = [];

        /// <summary>Bloky JSON-LD (obsah <c>script type="application/ld+json"</c>).</summary>
        public List<string> JsonLd { get; set; } = [];

        /// <summary>Odkazy na stránky webu (absolutní, bez fragmentu, bez duplicit).</summary>
        public List<string> InternalLinks { get; set; } = [];

        /// <summary>Odkazy na jiné weby (bez duplicit).</summary>
        public List<string> ExternalLinks { get; set; } = [];

        /// <summary>Zdroje načítané přes <c>http://</c> na stránce s <c>https://</c> (smíšený obsah).</summary>
        public List<string> InsecureResources { get; set; } = [];

        /// <summary>Počet procházených stránek, které na adresu odkazují (doplní vyhodnocení).</summary>
        public int Inlinks { get; set; }

        /// <summary>Nálezy pravidel (doplní vyhodnocení; nejvýše jeden nález na pravidlo).</summary>
        public List<SeoAuditIssue> Issues { get; set; } = [];

        /// <summary>Skóre stránky 0–100; <c>null</c> = nehodnoceno (zatím nevyhodnoceno nebo blokováno v <c>robots.txt</c>).</summary>
        public int? Score { get; set; }
    }
}
