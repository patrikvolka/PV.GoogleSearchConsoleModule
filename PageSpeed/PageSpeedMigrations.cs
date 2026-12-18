using OrchardCore.Data.Migration;
using PV.GoogleSearchConsoleModule.PageSpeed.Indexes;
using YesSql.Sql;

namespace PV.GoogleSearchConsoleModule.PageSpeed
{
    /// <summary>
    /// Migrace feature měření rychlosti: indexová tabulka měření.
    /// </summary>
    public sealed class PageSpeedMigrations : DataMigration
    {
        /// <summary>
        /// Vytvoří indexovou tabulku.
        /// </summary>
        /// <returns>Číslo verze migrace.</returns>
        public async Task<int> CreateAsync()
        {
            // Adresa se v databázi neindexuje (délka překračuje limit klíče indexu u SQL Serveru); měřených stránek
            // je nejvýše 20, dotazy filtrují hlavně podle času.
            await SchemaBuilder.CreateMapIndexTableAsync<PageSpeedMeasurementIndex>(table => table
                .Column<string>(nameof(PageSpeedMeasurementIndex.Url), c => c.WithLength(PageSpeedMeasurementIndexProvider.MaxUrlLength))
                .Column<int>(nameof(PageSpeedMeasurementIndex.Strategy))
                .Column<DateTime>(nameof(PageSpeedMeasurementIndex.MeasuredUtc))
                .Column<int>(nameof(PageSpeedMeasurementIndex.PerformanceScore))
                .Column<bool>(nameof(PageSpeedMeasurementIndex.HasError)));

            await SchemaBuilder.AlterIndexTableAsync<PageSpeedMeasurementIndex>(table => table
                .CreateIndex("IDX_PageSpeedMeasurement_Time", "DocumentId", nameof(PageSpeedMeasurementIndex.MeasuredUtc), nameof(PageSpeedMeasurementIndex.Strategy)));

            return 1;
        }
    }
}
