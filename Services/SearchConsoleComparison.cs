using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Řádek srovnání dvou období pro stejnou kombinaci hodnot dimenzí.
    /// </summary>
    /// <param name="Keys">Hodnoty dimenzí.</param>
    /// <param name="Current">Řádek v aktuálním období; <c>null</c>, pokud v něm hodnota chybí (ztracená).</param>
    /// <param name="Previous">Řádek ve srovnávaném období; <c>null</c>, pokud v něm hodnota chybí (nová).</param>
    public sealed record SearchConsoleRowComparison(IReadOnlyList<string> Keys, SearchConsoleRow? Current, SearchConsoleRow? Previous)
    {
        /// <summary>Hodnota je jen v aktuálním období.</summary>
        public bool IsNew => Previous == null;

        /// <summary>Hodnota je jen ve srovnávaném období.</summary>
        public bool IsLost => Current == null;

        /// <summary>Změna počtu kliknutí (aktuální − srovnávané).</summary>
        public int ClicksChange => (Current?.Clicks ?? 0) - (Previous?.Clicks ?? 0);

        /// <summary>Změna počtu zobrazení (aktuální − srovnávané).</summary>
        public int ImpressionsChange => (Current?.Impressions ?? 0) - (Previous?.Impressions ?? 0);

        /// <summary>
        /// Změna pozice (srovnávaná − aktuální, kladná hodnota = zlepšení); <c>null</c>, pokud chybí v jednom z období.
        /// </summary>
        public double? PositionChange => Current != null && Previous != null ? Previous.Position - Current.Position : null;
    }

    /// <summary>
    /// Srovnání výsledků dvou období (předchozí období, meziročně).
    /// </summary>
    public static class SearchConsoleComparison
    {
        /// <summary>
        /// Spáruje řádky dvou období podle hodnot dimenzí (rozlišuje velikost písmen, stejně jako API).
        /// </summary>
        /// <param name="current">Řádky aktuálního období.</param>
        /// <param name="previous">Řádky srovnávaného období (stejné dimenze).</param>
        /// <returns>Srovnání všech kombinací, které se vyskytly aspoň v jednom období, v pořadí: aktuální, pak ztracené.</returns>
        public static List<SearchConsoleRowComparison> Compare(IEnumerable<SearchConsoleRow> current, IEnumerable<SearchConsoleRow> previous)
        {
            var previousByKey = new Dictionary<string, SearchConsoleRow>(StringComparer.Ordinal);
            foreach (var row in previous)
            {
                previousByKey.TryAdd(GetKey(row.Keys), row);
            }

            var result = new List<SearchConsoleRowComparison>();
            var matched = new HashSet<string>(StringComparer.Ordinal);

            foreach (var row in current)
            {
                var key = GetKey(row.Keys);
                previousByKey.TryGetValue(key, out var previousRow);
                if (previousRow != null)
                {
                    matched.Add(key);
                }

                result.Add(new SearchConsoleRowComparison(row.Keys, row, previousRow));
            }

            foreach (var (key, row) in previousByKey)
            {
                if (!matched.Contains(key))
                {
                    result.Add(new SearchConsoleRowComparison(row.Keys, null, row));
                }
            }

            return result;
        }

        /// <summary>
        /// Vybere řádky přítomné v obou obdobích s největším poklesem kliknutí.
        /// </summary>
        /// <param name="comparisons">Výsledek <see cref="Compare"/>.</param>
        /// <param name="take">Počet řádků.</param>
        /// <returns>Řádky seřazené od největšího poklesu.</returns>
        public static List<SearchConsoleRowComparison> TopDeclines(IEnumerable<SearchConsoleRowComparison> comparisons, int take)
            => comparisons
                .Where(c => !c.IsNew && !c.IsLost && c.ClicksChange < 0)
                .OrderBy(c => c.ClicksChange)
                .ThenBy(c => c.ImpressionsChange)
                .Take(take)
                .ToList();

        /// <summary>
        /// Vybere řádky přítomné v obou obdobích s největším růstem kliknutí.
        /// </summary>
        /// <param name="comparisons">Výsledek <see cref="Compare"/>.</param>
        /// <param name="take">Počet řádků.</param>
        /// <returns>Řádky seřazené od největšího růstu.</returns>
        public static List<SearchConsoleRowComparison> TopGains(IEnumerable<SearchConsoleRowComparison> comparisons, int take)
            => comparisons
                .Where(c => !c.IsNew && !c.IsLost && c.ClicksChange > 0)
                .OrderByDescending(c => c.ClicksChange)
                .ThenByDescending(c => c.ImpressionsChange)
                .Take(take)
                .ToList();

        /// <summary>
        /// Vybere nové řádky (jen v aktuálním období) s nejvíce kliknutími, pak zobrazeními.
        /// </summary>
        /// <param name="comparisons">Výsledek <see cref="Compare"/>.</param>
        /// <param name="take">Počet řádků.</param>
        /// <returns>Nové řádky.</returns>
        public static List<SearchConsoleRowComparison> TopNew(IEnumerable<SearchConsoleRowComparison> comparisons, int take)
            => comparisons
                .Where(c => c.IsNew)
                .OrderByDescending(c => c.Current!.Clicks)
                .ThenByDescending(c => c.Current!.Impressions)
                .Take(take)
                .ToList();

        /// <summary>
        /// Vybere ztracené řádky (jen ve srovnávaném období) s nejvíce kliknutími, pak zobrazeními.
        /// </summary>
        /// <param name="comparisons">Výsledek <see cref="Compare"/>.</param>
        /// <param name="take">Počet řádků.</param>
        /// <returns>Ztracené řádky.</returns>
        public static List<SearchConsoleRowComparison> TopLost(IEnumerable<SearchConsoleRowComparison> comparisons, int take)
            => comparisons
                .Where(c => c.IsLost)
                .OrderByDescending(c => c.Previous!.Clicks)
                .ThenByDescending(c => c.Previous!.Impressions)
                .Take(take)
                .ToList();

        /// <summary>
        /// Sestaví klíč pro párování z hodnot dimenzí (oddělovač U+001F se v hodnotách z API nevyskytuje).
        /// </summary>
        /// <param name="keys">Hodnoty dimenzí.</param>
        /// <returns>Klíč.</returns>
        private static string GetKey(IReadOnlyList<string> keys) => string.Join('\u001F', keys);
    }
}
