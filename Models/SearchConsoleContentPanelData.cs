namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Stav panelu Google Search Console v editoru obsahu.
    /// </summary>
    public enum SearchConsoleContentPanelState
    {
        /// <summary>Data jsou načtená (<see cref="SearchConsoleContentPanelData.Summary"/>).</summary>
        Loaded,

        /// <summary>Modul není nakonfigurovaný.</summary>
        NotConfigured,

        /// <summary>Položka nemá publikovanou verzi, Google ji tedy zatím nemůže znát.</summary>
        NotPublished,

        /// <summary>Položka nemá veřejnou adresu, nebo ji nejde spojit s property v nastavení.</summary>
        NoAddress,

        /// <summary>Načtení dat selhalo (<see cref="SearchConsoleContentPanelData.Error"/>).</summary>
        Error,
    }

    /// <summary>
    /// Obsah panelu Google Search Console v editoru obsahu.
    /// </summary>
    public sealed class SearchConsoleContentPanelData
    {
        /// <summary>Stav panelu.</summary>
        public SearchConsoleContentPanelState State { get; set; }

        /// <summary>Veřejná adresa položky, pro kterou jsou data.</summary>
        public string? PageUrl { get; set; }

        /// <summary>Souhrn stránky (jen ve stavu <see cref="SearchConsoleContentPanelState.Loaded"/>).</summary>
        public SearchConsolePageSummaryData? Summary { get; set; }

        /// <summary>Lokalizovaná chybová hláška (jen ve stavu <see cref="SearchConsoleContentPanelState.Error"/>).</summary>
        public string? Error { get; set; }

        /// <summary>Nálezy SEO auditu pro adresu položky; <c>null</c> = audit vypnutý, nevyhodnocený nebo adresu neprošel.</summary>
        public SearchConsoleContentPanelAudit? Audit { get; set; }

        /// <summary>Stav indexace položky; <c>null</c> = feature Indexace vypnutá nebo se položka zatím nesleduje.</summary>
        public Indexing.Models.IndexingPage? Indexing { get; set; }

        /// <summary>
        /// Poslední výsledky měření rychlosti, když je adresa položky mezi měřenými stránkami (feature Rychlost
        /// stránek), jinak <c>null</c>.
        /// </summary>
        public PageSpeed.Services.PageSpeedOverviewRow? PageSpeed { get; set; }
    }

    /// <summary>
    /// Nálezy posledního vyhodnoceného SEO auditu pro adresu položky v panelu editoru obsahu (texty už lokalizované).
    /// </summary>
    public sealed class SearchConsoleContentPanelAudit
    {
        /// <summary>Identifikátor běhu auditu.</summary>
        public string RunId { get; set; } = string.Empty;

        /// <summary>Začátek běhu (UTC).</summary>
        public DateTime StartedUtc { get; set; }

        /// <summary>Adresa stránky v auditu.</summary>
        public string PageUrl { get; set; } = string.Empty;

        /// <summary>Skóre stránky.</summary>
        public int? Score { get; set; }

        /// <summary>Nálezy seřazené podle závažnosti.</summary>
        public IReadOnlyList<SearchConsoleContentPanelAuditIssue> Issues { get; set; } = [];
    }

    /// <summary>
    /// Jeden nález SEO auditu v panelu editoru obsahu.
    /// </summary>
    /// <param name="SeverityCss">Třídy odznaku závažnosti.</param>
    /// <param name="Severity">Název závažnosti.</param>
    /// <param name="Name">Název pravidla.</param>
    /// <param name="Detail">Podrobnost (může být prázdná).</param>
    public sealed record SearchConsoleContentPanelAuditIssue(string SeverityCss, string Severity, string Name, string Detail);
}
