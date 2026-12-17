using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Výpočty analýzy příležitostí nad řádky Search Analytics (bez volání API).
    /// </summary>
    public static class SearchConsoleOpportunityAnalyzer
    {
        /// <summary>Nejlepší průměrná pozice dotazu „na dosah“ (konec 1. strany).</summary>
        public const double StrikingDistanceMinPosition = 8;

        /// <summary>Nejhorší průměrná pozice dotazu „na dosah“ (konec 2. strany, včetně 20,x).</summary>
        public const double StrikingDistanceMaxPosition = 21;

        /// <summary>Pozice, na kterou se počítá odhad kliknutí navíc u dotazů „na dosah“.</summary>
        public const double TargetPosition = 3;

        /// <summary>Nejhorší průměrná pozice stránky pro analýzu nízkého CTR (1. strana).</summary>
        public const double LowCtrMaxPosition = 10.5;

        /// <summary>Podíl očekávaného CTR, pod kterým se CTR stránky považuje za nízké.</summary>
        public const double LowCtrRatio = 0.5;

        /// <summary>Výchozí nejmenší počet zobrazení řádku, aby výsledek nebyl náhodný.</summary>
        public const int DefaultMinImpressions = 20;

        /// <summary>Výchozí počet vrácených řádků.</summary>
        public const int DefaultTake = 50;

        /// <summary>
        /// Najde dotazy „na dosah“: průměrná pozice 8–20 a dost zobrazení. Řadí podle odhadu kliknutí navíc
        /// při posunu na <see cref="TargetPosition"/>.
        /// </summary>
        /// <param name="queryRows">Řádky s jedinou dimenzí <c>query</c>.</param>
        /// <param name="minImpressions">Nejmenší počet zobrazení.</param>
        /// <param name="take">Počet vrácených řádků.</param>
        /// <returns>Příležitosti seřazené sestupně podle potenciálu, pak podle zobrazení.</returns>
        public static List<SearchConsoleOpportunity> FindStrikingDistance(
            IEnumerable<SearchConsoleRow> queryRows, int minImpressions = DefaultMinImpressions, int take = DefaultTake)
        {
            var targetCtr = SearchConsoleCtrCurve.GetExpectedCtr(TargetPosition);

            return queryRows
                .Where(r => r.Keys.Count > 0
                    && r.Impressions >= minImpressions
                    && r.Position >= StrikingDistanceMinPosition
                    && r.Position < StrikingDistanceMaxPosition)
                .Select(r => Create(r, targetCtr))
                .OrderByDescending(o => o.PotentialClicks)
                .ThenByDescending(o => o.Impressions)
                .Take(take)
                .ToList();
        }

        /// <summary>
        /// Najde stránky na 1. straně výsledků, jejichž CTR je pod <see cref="LowCtrRatio"/> očekávaného CTR pro jejich
        /// pozici. Typická příčina: nevýstižný title nebo meta description. Řadí podle ztracených kliknutí.
        /// </summary>
        /// <param name="pageRows">Řádky s jedinou dimenzí <c>page</c>.</param>
        /// <param name="minImpressions">Nejmenší počet zobrazení.</param>
        /// <param name="take">Počet vrácených řádků.</param>
        /// <returns>Stránky seřazené sestupně podle ztracených kliknutí.</returns>
        public static List<SearchConsoleOpportunity> FindLowCtr(
            IEnumerable<SearchConsoleRow> pageRows, int minImpressions = DefaultMinImpressions, int take = DefaultTake)
        {
            return pageRows
                .Where(r => r.Keys.Count > 0
                    && r.Impressions >= minImpressions
                    && r.Position > 0
                    && r.Position <= LowCtrMaxPosition)
                .Select(r => Create(r, SearchConsoleCtrCurve.GetExpectedCtr(r.Position)))
                .Where(o => o.Ctr < o.ExpectedCtr * LowCtrRatio && o.PotentialClicks > 0)
                .OrderByDescending(o => o.PotentialClicks)
                .ThenByDescending(o => o.Impressions)
                .Take(take)
                .ToList();
        }

        /// <summary>
        /// Vytvoří řádek příležitosti s odhadem kliknutí navíc: zobrazení × očekávané CTR − skutečná kliknutí.
        /// </summary>
        /// <param name="row">Řádek výsledku.</param>
        /// <param name="expectedCtr">Očekávané CTR.</param>
        /// <returns>Příležitost.</returns>
        private static SearchConsoleOpportunity Create(SearchConsoleRow row, double expectedCtr) => new()
        {
            Key = row.Keys[0],
            Clicks = row.Clicks,
            Impressions = row.Impressions,
            Ctr = row.Ctr,
            Position = row.Position,
            ExpectedCtr = expectedCtr,
            PotentialClicks = Math.Max(0, (int)Math.Round((row.Impressions * expectedCtr) - row.Clicks)),
        };
    }
}
