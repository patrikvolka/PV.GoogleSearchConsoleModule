namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Stránka, která se zobrazuje na kanibalizovaný dotaz.
    /// </summary>
    public sealed class SearchConsoleCannibalizationPage : SearchConsoleMetrics
    {
        /// <summary>URL stránky (bez části za <c>#</c>).</summary>
        public string Page { get; set; } = string.Empty;

        /// <summary>Podíl stránky na zobrazeních dotazu (0–1).</summary>
        public double ImpressionShare { get; set; }
    }

    /// <summary>
    /// Dotaz, o jehož zobrazení se dělí více stránek webu.
    /// </summary>
    public sealed class SearchConsoleCannibalizationItem
    {
        /// <summary>Vyhledávací dotaz.</summary>
        public string Query { get; set; } = string.Empty;

        /// <summary>Kliknutí na dotaz ze všech stránek.</summary>
        public int Clicks { get; set; }

        /// <summary>Zobrazení dotazu ze všech stránek (součet po stránkách).</summary>
        public int Impressions { get; set; }

        /// <summary>
        /// Zobrazení mimo nejsilnější stránku: kolik zobrazení „odčerpávají“ ostatní stránky. Podle toho se řadí.
        /// </summary>
        public int SplitImpressions { get; set; }

        /// <summary>Stránky s významným podílem zobrazení, seřazené od největšího.</summary>
        public List<SearchConsoleCannibalizationPage> Pages { get; set; } = [];

        /// <summary>Počet dalších stránek s menším podílem, než je práh.</summary>
        public int OtherPages { get; set; }
    }

    /// <summary>
    /// Data záložky Kanibalizace.
    /// </summary>
    public sealed class SearchConsoleCannibalizationData
    {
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

        /// <summary>Zda typ vyhledávání analýzu umožňuje (potřebuje dotazy).</summary>
        public bool IsSupported { get; set; } = true;

        /// <summary>Kombinací dotaz × stránka bylo víc, než se analyzuje; méně častá kanibalizace může chybět.</summary>
        public bool IsTruncated { get; set; }

        /// <summary>Kanibalizované dotazy seřazené podle <see cref="SearchConsoleCannibalizationItem.SplitImpressions"/>.</summary>
        public List<SearchConsoleCannibalizationItem> Items { get; set; } = [];
    }
}
