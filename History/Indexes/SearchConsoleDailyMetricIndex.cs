using PV.GoogleSearchConsoleModule.History.Models;
using YesSql.Indexes;

namespace PV.GoogleSearchConsoleModule.History.Indexes
{
    /// <summary>
    /// Index denních metrik: property a den.
    /// </summary>
    public class SearchConsoleDailyMetricIndex : MapIndex
    {
        /// <summary>Property v Search Console (zkrácená na <see cref="SearchConsoleDailyMetricIndexProvider.MaxPropertyLength"/>).</summary>
        public string Property { get; set; } = string.Empty;

        /// <summary>Den.</summary>
        public DateTime Date { get; set; }
    }

    /// <summary>
    /// Provider indexu <see cref="SearchConsoleDailyMetricIndex"/>.
    /// </summary>
    public class SearchConsoleDailyMetricIndexProvider : IndexProvider<SearchConsoleDailyMetric>
    {
        /// <summary>Nejdelší uložená property (adresy property jsou krátké, delší se zkrátí).</summary>
        public const int MaxPropertyLength = 255;

        /// <inheritdoc/>
        public override void Describe(DescribeContext<SearchConsoleDailyMetric> context)
        {
            context.For<SearchConsoleDailyMetricIndex>()
                .Map(metric => new SearchConsoleDailyMetricIndex
                {
                    Property = Truncate(metric.Property),
                    Date = metric.Date,
                });
        }

        /// <summary>
        /// Zkrátí property na délku sloupce indexu.
        /// </summary>
        /// <param name="property">Property.</param>
        /// <returns>Property nejvýše <see cref="MaxPropertyLength"/> znaků.</returns>
        internal static string Truncate(string property)
            => property.Length > MaxPropertyLength ? property[..MaxPropertyLength] : property;
    }

    /// <summary>
    /// Index měsíčních snímků: property, měsíc a dimenze.
    /// </summary>
    public class SearchConsoleMonthlySnapshotIndex : MapIndex
    {
        /// <summary>Property v Search Console (zkrácená na <see cref="SearchConsoleDailyMetricIndexProvider.MaxPropertyLength"/>).</summary>
        public string Property { get; set; } = string.Empty;

        /// <summary>První den měsíce.</summary>
        public DateTime Month { get; set; }

        /// <summary>Dimenze: <c>page</c> nebo <c>query</c>.</summary>
        public string Dimension { get; set; } = string.Empty;
    }

    /// <summary>
    /// Provider indexu <see cref="SearchConsoleMonthlySnapshotIndex"/>.
    /// </summary>
    public class SearchConsoleMonthlySnapshotIndexProvider : IndexProvider<SearchConsoleMonthlySnapshot>
    {
        /// <summary>Délka sloupce dimenze.</summary>
        public const int MaxDimensionLength = 20;

        /// <inheritdoc/>
        public override void Describe(DescribeContext<SearchConsoleMonthlySnapshot> context)
        {
            context.For<SearchConsoleMonthlySnapshotIndex>()
                .Map(snapshot => new SearchConsoleMonthlySnapshotIndex
                {
                    Property = SearchConsoleDailyMetricIndexProvider.Truncate(snapshot.Property),
                    Month = snapshot.Month,
                    Dimension = snapshot.Dimension,
                });
        }
    }
}
