using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Data záložky Srovnání: souhrn obou období a největší změny dotazů a stránek.
    /// </summary>
    public sealed class SearchConsoleComparisonData
    {
        /// <summary>Počet dní období (obě období jsou stejně dlouhá, meziročně až na přestupný rok).</summary>
        public int Days { get; set; }

        /// <summary>První den aktuálního období.</summary>
        public DateOnly StartDate { get; set; }

        /// <summary>Poslední den aktuálního období.</summary>
        public DateOnly EndDate { get; set; }

        /// <summary>První den srovnávaného období.</summary>
        public DateOnly ComparisonStartDate { get; set; }

        /// <summary>Poslední den srovnávaného období.</summary>
        public DateOnly ComparisonEndDate { get; set; }

        /// <summary>Režim srovnání.</summary>
        public SearchConsoleComparisonMode Mode { get; set; }

        /// <summary>Typ vyhledávání.</summary>
        public SearchConsoleSearchType SearchType { get; set; } = SearchConsoleSearchType.Web;

        /// <summary>Použitý filtr značky (<see cref="SearchConsoleBrandFilter.All"/>, pokud se nefiltrovalo).</summary>
        public SearchConsoleBrandFilter Brand { get; set; } = SearchConsoleBrandFilter.All;

        /// <summary>Zda typ vyhledávání má dotazy (jinak se srovnávají jen stránky).</summary>
        public bool QueriesSupported { get; set; } = true;

        /// <summary>Srovnávané období začíná dřív, než Search Console uchovává data (16 měsíců).</summary>
        public bool ComparisonStartsBeforeRetention { get; set; }

        /// <summary>
        /// Souhrn srovnávaného období (<see cref="Previous"/>) pochází z uložené historie metrik (feature Historie),
        /// protože Search Console už data nemá. Tabulky dotazů a stránek zůstávají neúplné.
        /// </summary>
        public bool PreviousFromHistory { get; set; }

        /// <summary>
        /// Některý seznam dotazů nebo stránek byl oříznutý na analyzovaný počet řádků; „nové“ a „ztracené“ pak mohou
        /// být jen řádky, které v druhém období vypadly z oříznutého seznamu.
        /// </summary>
        public bool IsTruncated { get; set; }

        /// <summary>Souhrn aktuálního období.</summary>
        public SearchConsoleTotals Current { get; set; }

        /// <summary>Souhrn srovnávaného období.</summary>
        public SearchConsoleTotals Previous { get; set; }

        /// <summary>Dotazy s největším poklesem kliknutí.</summary>
        public List<SearchConsoleRowComparison> QueryDeclines { get; set; } = [];

        /// <summary>Dotazy s největším růstem kliknutí.</summary>
        public List<SearchConsoleRowComparison> QueryGains { get; set; } = [];

        /// <summary>Nové dotazy.</summary>
        public List<SearchConsoleRowComparison> NewQueries { get; set; } = [];

        /// <summary>Ztracené dotazy.</summary>
        public List<SearchConsoleRowComparison> LostQueries { get; set; } = [];

        /// <summary>Stránky s největším poklesem kliknutí.</summary>
        public List<SearchConsoleRowComparison> PageDeclines { get; set; } = [];

        /// <summary>Stránky s největším růstem kliknutí.</summary>
        public List<SearchConsoleRowComparison> PageGains { get; set; } = [];
    }
}
