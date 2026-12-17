namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Druh detailu: jedna stránka, nebo jeden dotaz.
    /// </summary>
    public enum SearchConsoleDetailKind
    {
        /// <summary>Detail stránky: její dotazy.</summary>
        Page,

        /// <summary>Detail dotazu: stránky, které se na něj zobrazují.</summary>
        Query,
    }

    /// <summary>
    /// Data stránky Detail: souhrn a vývoj jedné stránky nebo dotazu a související dotazy či stránky.
    /// </summary>
    public sealed class SearchConsoleDetailData
    {
        /// <summary>Největší délka stránky nebo dotazu v URL.</summary>
        public const int MaxKeyLength = 2048;

        /// <summary>Druh detailu.</summary>
        public SearchConsoleDetailKind Kind { get; set; }

        /// <summary>URL stránky nebo text dotazu.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Počet dní období.</summary>
        public int Days { get; set; }

        /// <summary>První den období.</summary>
        public DateOnly StartDate { get; set; }

        /// <summary>Poslední den období.</summary>
        public DateOnly EndDate { get; set; }

        /// <summary>Typ vyhledávání.</summary>
        public SearchConsoleSearchType SearchType { get; set; } = SearchConsoleSearchType.Web;

        /// <summary>Použitý filtr značky (<see cref="SearchConsoleBrandFilter.All"/>, pokud se nefiltrovalo).</summary>
        public SearchConsoleBrandFilter Brand { get; set; } = SearchConsoleBrandFilter.All;

        /// <summary>Zda data zahrnují čerstvé (neúplné) dny.</summary>
        public bool IncludesFreshData { get; set; }

        /// <summary>První den s neúplnými daty; <c>null</c> = všechny dny jsou úplné.</summary>
        public DateOnly? FirstIncompleteDate { get; set; }

        /// <summary>
        /// Zda typ vyhledávání detail umožňuje: detail dotazu a dotazy stránky potřebují dimenzi <c>query</c>
        /// (Discover a Google Zprávy ji nemají).
        /// </summary>
        public bool IsSupported { get; set; } = true;

        /// <summary>Souhrn za období.</summary>
        public SearchConsoleTotals Totals { get; set; }

        /// <summary>Denní vývoj.</summary>
        public List<SearchConsoleData> OverviewData { get; set; } = [];

        /// <summary>
        /// Související řádky: u stránky její dotazy, u dotazu stránky. Hodnota je v <see cref="SearchConsoleRow.Keys"/>[0].
        /// </summary>
        public IReadOnlyList<SearchConsoleRow> Related { get; set; } = [];

        /// <summary>Zda související řádky byly oříznuté na zobrazovaný počet.</summary>
        public bool RelatedTruncated { get; set; }
    }
}
