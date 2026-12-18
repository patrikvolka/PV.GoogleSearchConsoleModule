using OrchardCore.Data.Migration;
using PV.GoogleSearchConsoleModule.SeoTasks.Indexes;
using YesSql.Sql;

namespace PV.GoogleSearchConsoleModule.SeoTasks
{
    /// <summary>
    /// Migrace feature SEO úkolů: indexová tabulka úkolů.
    /// </summary>
    public sealed class SeoTaskMigrations : DataMigration
    {
        /// <summary>
        /// Vytvoří indexovou tabulku.
        /// </summary>
        /// <returns>Číslo verze migrace.</returns>
        public async Task<int> CreateAsync()
        {
            await SchemaBuilder.CreateMapIndexTableAsync<SeoTaskIndex>(table => table
                .Column<string>(nameof(SeoTaskIndex.Key), c => c.WithLength(SeoTaskIndexProvider.KeyLength))
                .Column<int>(nameof(SeoTaskIndex.Source))
                .Column<string>(nameof(SeoTaskIndex.Code), c => c.WithLength(SeoTaskIndexProvider.MaxCodeLength))
                .Column<int>(nameof(SeoTaskIndex.Severity))
                .Column<int>(nameof(SeoTaskIndex.Status))
                .Column<int>(nameof(SeoTaskIndex.Impact))
                .Column<string>(nameof(SeoTaskIndex.Url), c => c.WithLength(SeoTaskIndexProvider.MaxUrlLength))
                .Column<string>(nameof(SeoTaskIndex.PageTitle), c => c.Nullable().WithLength(SeoTaskIndexProvider.MaxTitleLength))
                .Column<DateTime>(nameof(SeoTaskIndex.FirstSeenUtc)));

            // Adresa a název se neindexují (délka překračuje limit klíče indexu u SQL Serveru).
            await SchemaBuilder.AlterIndexTableAsync<SeoTaskIndex>(table => table
                .CreateIndex("IDX_SeoTask_Key", "DocumentId", nameof(SeoTaskIndex.Key)));
            await SchemaBuilder.AlterIndexTableAsync<SeoTaskIndex>(table => table
                .CreateIndex("IDX_SeoTask_Status", "DocumentId", nameof(SeoTaskIndex.Status), nameof(SeoTaskIndex.Source), nameof(SeoTaskIndex.Severity), nameof(SeoTaskIndex.Impact)));

            return 1;
        }
    }
}
