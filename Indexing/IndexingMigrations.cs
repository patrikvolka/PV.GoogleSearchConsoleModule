using OrchardCore.Data.Migration;
using PV.GoogleSearchConsoleModule.Indexing.Indexes;
using YesSql.Sql;

namespace PV.GoogleSearchConsoleModule.Indexing
{
    /// <summary>
    /// Migrace feature kontroly indexace: indexová tabulka sledovaných stránek.
    /// </summary>
    public sealed class IndexingMigrations : DataMigration
    {
        /// <summary>
        /// Vytvoří indexovou tabulku.
        /// </summary>
        /// <returns>Číslo verze migrace.</returns>
        public async Task<int> CreateAsync()
        {
            // Adresa a název se v databázi neindexují (délka překračuje limit klíče indexu u SQL Serveru); hledá se
            // v nich jen při ručním filtrování přehledu.
            await SchemaBuilder.CreateMapIndexTableAsync<IndexingPageIndex>(table => table
                .Column<string>(nameof(IndexingPageIndex.ContentItemId), c => c.WithLength(26))
                .Column<string>(nameof(IndexingPageIndex.Url), c => c.WithLength(IndexingPageIndexProvider.MaxUrlLength))
                .Column<string>(nameof(IndexingPageIndex.DisplayText), c => c.Nullable().WithLength(IndexingPageIndexProvider.MaxTextLength))
                .Column<int>(nameof(IndexingPageIndex.Priority))
                .Column<DateTime>(nameof(IndexingPageIndex.LastInspectedUtc))
                .Column<string>(nameof(IndexingPageIndex.Verdict), c => c.Nullable().WithLength(IndexingPageIndexProvider.MaxVerdictLength))
                .Column<bool>(nameof(IndexingPageIndex.HasError))
                .Column<string>(nameof(IndexingPageIndex.CoverageState), c => c.Nullable().WithLength(IndexingPageIndexProvider.MaxCoverageLength)));

            await SchemaBuilder.AlterIndexTableAsync<IndexingPageIndex>(table => table
                .CreateIndex("IDX_IndexingPage_Queue", "DocumentId", nameof(IndexingPageIndex.Priority), nameof(IndexingPageIndex.LastInspectedUtc)));

            await SchemaBuilder.AlterIndexTableAsync<IndexingPageIndex>(table => table
                .CreateIndex("IDX_IndexingPage_ContentItemId", "DocumentId", nameof(IndexingPageIndex.ContentItemId)));

            return 2;
        }

        /// <summary>
        /// Přidá sloupec stavu pokrytí (seskupení podle důvodu). Existující řádky doplní synchronizace stránek
        /// (<see cref="Models.IndexingState.IndexVersion"/>).
        /// </summary>
        /// <returns>Číslo verze migrace.</returns>
        public async Task<int> UpdateFrom1Async()
        {
            await SchemaBuilder.AlterIndexTableAsync<IndexingPageIndex>(table => table
                .AddColumn<string>(nameof(IndexingPageIndex.CoverageState), c => c.Nullable().WithLength(IndexingPageIndexProvider.MaxCoverageLength)));

            return 2;
        }
    }
}
