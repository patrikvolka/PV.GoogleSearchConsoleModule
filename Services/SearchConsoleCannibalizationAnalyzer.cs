using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Hledání kanibalizace: jeden dotaz, o jehož zobrazení se dělí více stránek webu (výpočet bez volání API).
    /// </summary>
    public static class SearchConsoleCannibalizationAnalyzer
    {
        /// <summary>Výchozí nejmenší počet zobrazení dotazu (součet po stránkách).</summary>
        public const int DefaultMinImpressions = 20;

        /// <summary>Výchozí nejmenší podíl stránky na zobrazeních dotazu, aby se počítala jako soupeřící.</summary>
        public const double DefaultMinShare = 0.1;

        /// <summary>Výchozí počet vrácených dotazů.</summary>
        public const int DefaultTake = 50;

        /// <summary>
        /// Najde kanibalizované dotazy.
        /// </summary>
        /// <remarks>
        /// Odkazy na části stránky (<c>…#sekce</c>, např. z rozbalených odkazů ve výsledcích) se sloučí se stránkou
        /// bez fragmentu, jinak by se jedna stránka tvářila jako několik soupeřících. Pozice sloučených řádků je průměr
        /// vážený zobrazeními. Dotaz se vrátí, když má aspoň <paramref name="minImpressions"/> zobrazení a aspoň dvě
        /// stránky s podílem zobrazení nejméně <paramref name="minShare"/>.
        /// </remarks>
        /// <param name="rows">Řádky s dimenzemi <c>query</c>, <c>page</c> (v tomto pořadí).</param>
        /// <param name="minImpressions">Nejmenší počet zobrazení dotazu.</param>
        /// <param name="minShare">Nejmenší podíl soupeřící stránky (0–1).</param>
        /// <param name="take">Počet vrácených dotazů.</param>
        /// <returns>Dotazy seřazené sestupně podle zobrazení mimo nejsilnější stránku, pak podle zobrazení.</returns>
        public static List<SearchConsoleCannibalizationItem> Find(
            IEnumerable<SearchConsoleRow> rows,
            int minImpressions = DefaultMinImpressions,
            double minShare = DefaultMinShare,
            int take = DefaultTake)
        {
            var result = new List<SearchConsoleCannibalizationItem>();

            foreach (var queryGroup in rows.Where(r => r.Keys.Count >= 2).GroupBy(r => r.Keys[0], StringComparer.Ordinal))
            {
                var pages = queryGroup
                    .GroupBy(r => StripFragment(r.Keys[1]), StringComparer.Ordinal)
                    .Select(g => Merge(g.Key, g))
                    .ToList();

                var impressions = pages.Sum(p => p.Impressions);
                if (pages.Count < 2 || impressions < minImpressions)
                {
                    continue;
                }

                foreach (var page in pages)
                {
                    page.ImpressionShare = (double)page.Impressions / impressions;
                }

                var significant = pages
                    .Where(p => p.ImpressionShare >= minShare)
                    .OrderByDescending(p => p.Impressions)
                    .ThenByDescending(p => p.Clicks)
                    .ToList();

                if (significant.Count < 2)
                {
                    continue;
                }

                result.Add(new SearchConsoleCannibalizationItem
                {
                    Query = queryGroup.Key,
                    Clicks = pages.Sum(p => p.Clicks),
                    Impressions = impressions,
                    SplitImpressions = impressions - significant[0].Impressions,
                    Pages = significant,
                    OtherPages = pages.Count - significant.Count,
                });
            }

            return result
                .OrderByDescending(i => i.SplitImpressions)
                .ThenByDescending(i => i.Impressions)
                .Take(take)
                .ToList();
        }

        /// <summary>
        /// Odstraní z URL fragment (část za <c>#</c>).
        /// </summary>
        /// <param name="url">URL stránky.</param>
        /// <returns>URL bez fragmentu.</returns>
        public static string StripFragment(string url)
        {
            var index = url.IndexOf('#');
            return index < 0 ? url : url[..index];
        }

        /// <summary>
        /// Sloučí řádky jedné stránky (např. s různými fragmenty) do jednoho.
        /// </summary>
        /// <param name="page">URL stránky bez fragmentu.</param>
        /// <param name="rows">Řádky stránky.</param>
        /// <returns>Sloučená stránka; pozice je průměr vážený zobrazeními.</returns>
        private static SearchConsoleCannibalizationPage Merge(string page, IEnumerable<SearchConsoleRow> rows)
        {
            var totals = SearchConsoleTotals.From(rows);
            return new SearchConsoleCannibalizationPage
            {
                Page = page,
                Clicks = totals.Clicks,
                Impressions = totals.Impressions,
                Ctr = totals.Ctr,
                Position = totals.Position,
            };
        }
    }
}
