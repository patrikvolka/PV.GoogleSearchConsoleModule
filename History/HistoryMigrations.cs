using OrchardCore.Data.Migration;
using PV.GoogleSearchConsoleModule.History.Indexes;
using YesSql.Sql;

namespace PV.GoogleSearchConsoleModule.History
{
    /// <summary>
    /// Migrace feature historie metrik: tabulky indexů denních metrik a měsíčních snímků.
    /// </summary>
    public sealed class HistoryMigrations : DataMigration
    {
        /// <summary>
        /// Vytvoří tabulky indexů <see cref="SearchConsoleDailyMetricIndex"/> a <see cref="SearchConsoleMonthlySnapshotIndex"/>.
        /// </summary>
        /// <returns>Verze migrace.</returns>
        public async Task<int> CreateAsync()
        {
            await SchemaBuilder.CreateMapIndexTableAsync<SearchConsoleDailyMetricIndex>(table => table
                .Column<string>(nameof(SearchConsoleDailyMetricIndex.Property), c => c.WithLength(SearchConsoleDailyMetricIndexProvider.MaxPropertyLength))
                .Column<DateTime>(nameof(SearchConsoleDailyMetricIndex.Date)));

            await SchemaBuilder.AlterIndexTableAsync<SearchConsoleDailyMetricIndex>(table => table
                .CreateIndex("IDX_SearchConsoleDailyMetric_Date", "DocumentId", nameof(SearchConsoleDailyMetricIndex.Property), nameof(SearchConsoleDailyMetricIndex.Date)));

            await CreateSnapshotIndexAsync();
            return 2;
        }

        /// <summary>
        /// Přidá tabulku indexu měsíčních snímků stránek a dotazů.
        /// </summary>
        /// <returns>Verze migrace.</returns>
        public async Task<int> UpdateFrom1Async()
        {
            await CreateSnapshotIndexAsync();
            return 2;
        }

        /// <summary>
        /// Vytvoří tabulku indexu <see cref="SearchConsoleMonthlySnapshotIndex"/>.
        /// </summary>
        private async Task CreateSnapshotIndexAsync()
        {
            await SchemaBuilder.CreateMapIndexTableAsync<SearchConsoleMonthlySnapshotIndex>(table => table
                .Column<string>(nameof(SearchConsoleMonthlySnapshotIndex.Property), c => c.WithLength(SearchConsoleDailyMetricIndexProvider.MaxPropertyLength))
                .Column<DateTime>(nameof(SearchConsoleMonthlySnapshotIndex.Month))
                .Column<string>(nameof(SearchConsoleMonthlySnapshotIndex.Dimension), c => c.WithLength(SearchConsoleMonthlySnapshotIndexProvider.MaxDimensionLength)));

            await SchemaBuilder.AlterIndexTableAsync<SearchConsoleMonthlySnapshotIndex>(table => table
                .CreateIndex("IDX_SearchConsoleMonthlySnapshot_Month", "DocumentId", nameof(SearchConsoleMonthlySnapshotIndex.Property), nameof(SearchConsoleMonthlySnapshotIndex.Dimension), nameof(SearchConsoleMonthlySnapshotIndex.Month)));
        }
    }
}
