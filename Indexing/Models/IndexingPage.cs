namespace PV.GoogleSearchConsoleModule.Indexing.Models
{
    /// <summary>
    /// Pořadí stránky ve frontě kontrol: nižší hodnota má přednost.
    /// </summary>
    public enum IndexingPriority
    {
        /// <summary>Stránka ještě nebyla zkontrolovaná, nebo se změnila její adresa.</summary>
        New = 0,

        /// <summary>Obsah stránky se od poslední kontroly změnil (nová publikace).</summary>
        Changed = 1,

        /// <summary>Běžná opakovaná kontrola po uplynutí intervalu z nastavení.</summary>
        Regular = 2,
    }

    /// <summary>
    /// Sledovaná stránka webu (publikovaná položka obsahu s veřejnou adresou) a výsledek její poslední kontroly
    /// indexace. Jeden dokument YesSql na položku obsahu.
    /// </summary>
    public class IndexingPage
    {
        /// <summary>
        /// Id dokumentu (vyplňuje YesSql). Nutné, aby šlo dokument po <c>SaveChangesAsync</c> znovu uložit nebo smazat.
        /// </summary>
        public long Id { get; set; }

        /// <summary>Id položky obsahu.</summary>
        public string ContentItemId { get; set; } = string.Empty;

        /// <summary>Typ obsahu (pro zobrazení).</summary>
        public string? ContentType { get; set; }

        /// <summary>Název položky (pro zobrazení).</summary>
        public string? DisplayText { get; set; }

        /// <summary>Veřejná adresa stránky, jak ji kontroluje URL Inspection API.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Kdy byla publikovaná verze naposledy změněna nebo publikována (UTC).</summary>
        public DateTime? ContentChangedUtc { get; set; }

        /// <summary>Kdy modul stránku začal sledovat (UTC).</summary>
        public DateTime DiscoveredUtc { get; set; }

        /// <summary>Pořadí ve frontě kontrol.</summary>
        public IndexingPriority Priority { get; set; }

        /// <summary>Kdy proběhl poslední pokus o kontrolu (UTC), i neúspěšný; <c>null</c> = ještě nikdy.</summary>
        public DateTime? LastInspectedUtc { get; set; }

        /// <summary>Výsledek poslední úspěšné kontroly.</summary>
        public IndexingInspection? Result { get; set; }

        /// <summary>
        /// Druh chyby posledního pokusu (název <see cref="PV.GoogleSearchConsoleModule.Services.GoogleSearchConsoleErrorKind"/>), nebo <c>null</c>,
        /// když se poslední kontrola povedla.
        /// </summary>
        public string? LastError { get; set; }
    }

    /// <summary>
    /// Výsledek kontroly adresy přes URL Inspection API (pole <c>indexStatusResult</c> a <c>richResultsResult</c>).
    /// Hodnoty výčtů API se ukládají jako text, jak je API vrací (např. <c>PASS</c>, <c>INDEXING_ALLOWED</c>).
    /// </summary>
    public class IndexingInspection
    {
        /// <summary>Kdy kontrola proběhla (UTC).</summary>
        public DateTime InspectedUtc { get; set; }

        /// <summary>Celkový verdikt: <c>PASS</c> (v indexu), <c>PARTIAL</c>, <c>FAIL</c>, <c>NEUTRAL</c> (vyloučeno).</summary>
        public string? Verdict { get; set; }

        /// <summary>Stav pokrytí v angličtině, např. „Submitted and indexed“ nebo „Crawled - currently not indexed“.</summary>
        public string? CoverageState { get; set; }

        /// <summary>Zda indexaci nebrání <c>noindex</c>: <c>INDEXING_ALLOWED</c>, <c>BLOCKED_BY_META_TAG</c>, <c>BLOCKED_BY_HTTP_HEADER</c>…</summary>
        public string? IndexingState { get; set; }

        /// <summary>Stav podle robots.txt: <c>ALLOWED</c>, <c>DISALLOWED</c>.</summary>
        public string? RobotsTxtState { get; set; }

        /// <summary>Výsledek posledního stažení stránky Googlem: <c>SUCCESSFUL</c>, <c>SOFT_404</c>, <c>NOT_FOUND</c>…</summary>
        public string? PageFetchState { get; set; }

        /// <summary>Jakým robotem Google stránku procházel: <c>MOBILE</c>, <c>DESKTOP</c>.</summary>
        public string? CrawledAs { get; set; }

        /// <summary>Kdy Google stránku naposledy procházel (UTC).</summary>
        public DateTime? LastCrawlUtc { get; set; }

        /// <summary>Kanonická adresa, kterou zvolil Google.</summary>
        public string? GoogleCanonical { get; set; }

        /// <summary>Kanonická adresa uvedená na stránce.</summary>
        public string? UserCanonical { get; set; }

        /// <summary>Sitemapy, ve kterých Google adresu našel.</summary>
        public List<string> Sitemaps { get; set; } = [];

        /// <summary>Adresy, které podle Googlu na stránku odkazují (nejvýše <see cref="Services.UrlInspectionClient.MaxListItems"/>).</summary>
        public List<string> ReferringUrls { get; set; } = [];

        /// <summary>Verdikt rozšířených výsledků (rich results), nebo <c>null</c>, když je stránka nemá.</summary>
        public string? RichResultsVerdict { get; set; }

        /// <summary>Nalezené typy rozšířených výsledků.</summary>
        public List<IndexingRichResult> RichResults { get; set; } = [];

        /// <summary>Odkaz na výsledek kontroly v Search Console.</summary>
        public string? InspectionResultLink { get; set; }
    }

    /// <summary>
    /// Jeden typ rozšířených výsledků nalezený na stránce (např. „Breadcrumbs“, „FAQ“).
    /// </summary>
    public class IndexingRichResult
    {
        /// <summary>Název typu podle Googlu.</summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>Počet nalezených položek.</summary>
        public int Items { get; set; }

        /// <summary>Počet chyb (závažnost <c>ERROR</c>).</summary>
        public int Errors { get; set; }

        /// <summary>Počet varování (závažnost <c>WARNING</c>).</summary>
        public int Warnings { get; set; }

        /// <summary>Texty problémů (bez opakování, nejvýše <see cref="Services.UrlInspectionClient.MaxListItems"/>).</summary>
        public List<string> Issues { get; set; } = [];
    }
}
