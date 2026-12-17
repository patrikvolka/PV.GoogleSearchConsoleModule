namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Řádek analýzy příležitostí: dotaz nebo stránka s odhadem kliknutí, která lze získat.
    /// </summary>
    public sealed class SearchConsoleOpportunity : SearchConsoleMetrics
    {
        /// <summary>Dotaz (příležitosti „na dosah“) nebo URL stránky (nízké CTR).</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Očekávané CTR podle křivky (<see cref="Services.SearchConsoleCtrCurve"/>).</summary>
        public double ExpectedCtr { get; set; }

        /// <summary>Odhad kliknutí navíc za stejné období (zaokrouhlený, nezáporný).</summary>
        public int PotentialClicks { get; set; }
    }

    /// <summary>
    /// Data záložky Příležitosti.
    /// </summary>
    public sealed class SearchConsoleOpportunitiesData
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

        /// <summary>
        /// Zda typ vyhledávání analýzu umožňuje (Discover a Google Zprávy nemají dotazy ani pozici).
        /// </summary>
        public bool IsSupported { get; set; } = true;

        /// <summary>Dotazy na pozici kolem 2. strany výsledků s dostatkem zobrazení.</summary>
        public List<SearchConsoleOpportunity> StrikingDistance { get; set; } = [];

        /// <summary>Stránky na 1. straně s výrazně nižším CTR, než odpovídá pozici.</summary>
        public List<SearchConsoleOpportunity> LowCtrPages { get; set; } = [];
    }
}
