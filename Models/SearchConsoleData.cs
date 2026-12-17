namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Metriky Search Analytics společné pro všechny řádky výsledků.
    /// </summary>
    public abstract class SearchConsoleMetrics
    {
        /// <summary>Počet kliknutí.</summary>
        public int Clicks { get; set; }

        /// <summary>Počet zobrazení ve výsledcích vyhledávání.</summary>
        public int Impressions { get; set; }

        /// <summary>Míra prokliku (0–1).</summary>
        public double Ctr { get; set; }

        /// <summary>Průměrná pozice ve výsledcích vyhledávání.</summary>
        public double Position { get; set; }
    }

    /// <summary>
    /// Metriky za jeden den.
    /// </summary>
    public class SearchConsoleData : SearchConsoleMetrics
    {
        /// <summary>Den, ke kterému se metriky vztahují.</summary>
        public DateTime Date { get; set; }
    }

    /// <summary>
    /// Metriky pro jeden vyhledávací dotaz.
    /// </summary>
    public class SearchConsoleQueryData : SearchConsoleMetrics
    {
        /// <summary>Vyhledávací dotaz.</summary>
        public string Query { get; set; } = string.Empty;
    }

    /// <summary>
    /// Metriky pro jednu stránku.
    /// </summary>
    public class SearchConsolePageData : SearchConsoleMetrics
    {
        /// <summary>URL stránky.</summary>
        public string Page { get; set; } = string.Empty;
    }

    /// <summary>
    /// Metriky pro jednu zemi.
    /// </summary>
    public class SearchConsoleCountryData : SearchConsoleMetrics
    {
        /// <summary>Kód země (ISO 3166-1 alpha-3, malými písmeny).</summary>
        public string Country { get; set; } = string.Empty;
    }

    /// <summary>
    /// Metriky pro jeden typ zařízení.
    /// </summary>
    public class SearchConsoleDeviceData : SearchConsoleMetrics
    {
        /// <summary>Typ zařízení (<c>DESKTOP</c>, <c>MOBILE</c>, <c>TABLET</c>).</summary>
        public string Device { get; set; } = string.Empty;
    }

    /// <summary>
    /// Všechna data pro přehled Google Search Console.
    /// </summary>
    public class SearchConsoleDashboardData
    {
        /// <summary>Počet dní zobrazovaného období.</summary>
        public int Days { get; set; }

        /// <summary>První den období.</summary>
        public DateOnly StartDate { get; set; }

        /// <summary>Poslední den období.</summary>
        public DateOnly EndDate { get; set; }

        /// <summary>Typ vyhledávání, ke kterému data patří.</summary>
        public SearchConsoleSearchType SearchType { get; set; } = SearchConsoleSearchType.Web;

        /// <summary>Použitý filtr značky (<see cref="SearchConsoleBrandFilter.All"/>, pokud se nefiltrovalo).</summary>
        public SearchConsoleBrandFilter Brand { get; set; } = SearchConsoleBrandFilter.All;

        /// <summary>Zda data zahrnují čerstvé (neúplné) dny.</summary>
        public bool IncludesFreshData { get; set; }

        /// <summary>První den s neúplnými daty (jen s čerstvými daty); <c>null</c> = všechny dny jsou úplné.</summary>
        public DateOnly? FirstIncompleteDate { get; set; }

        /// <summary>Denní vývoj metrik.</summary>
        public List<SearchConsoleData> OverviewData { get; set; } = new();

        /// <summary>Nejčastější dotazy.</summary>
        public List<SearchConsoleQueryData> TopQueries { get; set; } = new();

        /// <summary>Stránky s nejvíce kliknutími.</summary>
        public List<SearchConsolePageData> TopPages { get; set; } = new();

        /// <summary>Země s nejvíce kliknutími.</summary>
        public List<SearchConsoleCountryData> TopCountries { get; set; } = new();

        /// <summary>Rozdělení podle zařízení.</summary>
        public List<SearchConsoleDeviceData> DeviceBreakdown { get; set; } = new();

        /// <summary>Celkový počet kliknutí za období.</summary>
        public int TotalClicks { get; set; }

        /// <summary>Celkový počet zobrazení za období.</summary>
        public int TotalImpressions { get; set; }

        /// <summary>Průměrná míra prokliku za období.</summary>
        public double AverageCtr { get; set; }

        /// <summary>Průměrná pozice za období.</summary>
        public double AveragePosition { get; set; }
    }

    /// <summary>
    /// Souhrnné metriky za více řádků (např. za všechny dny období).
    /// </summary>
    /// <param name="Clicks">Součet kliknutí.</param>
    /// <param name="Impressions">Součet zobrazení.</param>
    /// <param name="Ctr">Míra prokliku: kliknutí / zobrazení.</param>
    /// <param name="Position">Průměrná pozice vážená počtem zobrazení.</param>
    public readonly record struct SearchConsoleTotals(int Clicks, int Impressions, double Ctr, double Position)
    {
        /// <summary>
        /// Spočítá souhrn. CTR a pozice se neprůměrují prostě (den s jedním zobrazením by měl stejnou váhu
        /// jako den s tisíci), ale počítají se z celkových kliknutí a zobrazení, stejně jako v Search Console.
        /// </summary>
        /// <param name="rows">Řádky s metrikami.</param>
        /// <returns>Souhrnné metriky; pro prázdný vstup nuly.</returns>
        public static SearchConsoleTotals From(IEnumerable<SearchConsoleMetrics> rows)
        {
            long clicks = 0;
            long impressions = 0;
            double weightedPosition = 0;

            foreach (var row in rows)
            {
                clicks += row.Clicks;
                impressions += row.Impressions;
                weightedPosition += row.Position * row.Impressions;
            }

            return impressions == 0
                ? new SearchConsoleTotals((int)clicks, 0, 0, 0)
                : new SearchConsoleTotals((int)clicks, (int)impressions, (double)clicks / impressions, weightedPosition / impressions);
        }
    }
}
