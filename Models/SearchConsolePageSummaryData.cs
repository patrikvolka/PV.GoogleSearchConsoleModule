namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Souhrn jedné stránky webu pro panel v editoru obsahu: metriky za období a za předchozí stejně dlouhé období,
    /// nalezené varianty adresy, nejčastější dotazy a tipy na zlepšení.
    /// </summary>
    public sealed class SearchConsolePageSummaryData
    {
        /// <summary>Počet dní období.</summary>
        public int Days { get; set; }

        /// <summary>První den období.</summary>
        public DateOnly StartDate { get; set; }

        /// <summary>Poslední den období.</summary>
        public DateOnly EndDate { get; set; }

        /// <summary>Souhrn za období.</summary>
        public SearchConsoleTotals Current { get; set; }

        /// <summary>Souhrn za předchozí stejně dlouhé období.</summary>
        public SearchConsoleTotals Previous { get; set; }

        /// <summary>
        /// Varianty adresy stránky, jak je vrací API (např. s lomítkem na konci, s <c>www</c>, s fragmentem),
        /// seřazené sestupně podle zobrazení. Hodnota je v <see cref="SearchConsoleRow.Keys"/>[0].
        /// </summary>
        public IReadOnlyList<SearchConsoleRow> Pages { get; set; } = [];

        /// <summary>Nejčastější dotazy stránky (podle kliknutí). Hodnota je v <see cref="SearchConsoleRow.Keys"/>[0].</summary>
        public IReadOnlyList<SearchConsoleRow> TopQueries { get; set; } = [];

        /// <summary>
        /// Zda je stránka „na dosah“ první strany: průměrná pozice 8–20 a dost zobrazení
        /// (prahy z <c>SearchConsoleOpportunityAnalyzer</c>).
        /// </summary>
        public bool IsStrikingDistance { get; set; }

        /// <summary>
        /// Zda má stránka na první straně výsledků nízké CTR vůči pozici (pod polovinou <see cref="ExpectedCtr"/>).
        /// </summary>
        public bool IsLowCtr { get; set; }

        /// <summary>Orientační očekávané CTR pro průměrnou pozici stránky.</summary>
        public double ExpectedCtr { get; set; }

        /// <summary>Hlavní varianta adresy (nejvíc zobrazení) pro odkaz na detail stránky; <c>null</c> = bez dat.</summary>
        public string? MainPage => Pages.Count > 0 ? Pages[0].Keys[0] : null;
    }
}
