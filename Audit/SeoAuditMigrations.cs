using OrchardCore.Data.Migration;
using PV.GoogleSearchConsoleModule.Audit.Indexes;
using YesSql.Sql;

namespace PV.GoogleSearchConsoleModule.Audit
{
    /// <summary>
    /// Migrace feature SEO auditu: indexové tabulky běhů a výsledků stránek.
    /// </summary>
    public sealed class SeoAuditMigrations : DataMigration
    {
        /// <summary>
        /// Vytvoří indexové tabulky.
        /// </summary>
        /// <returns>Číslo verze migrace.</returns>
        public async Task<int> CreateAsync()
        {
            await SchemaBuilder.CreateMapIndexTableAsync<SeoAuditRunIndex>(table => table
                .Column<string>(nameof(SeoAuditRunIndex.RunId), c => c.WithLength(26))
                .Column<string>(nameof(SeoAuditRunIndex.Status), c => c.WithLength(20))
                .Column<DateTime>(nameof(SeoAuditRunIndex.StartedUtc)));

            await SchemaBuilder.AlterIndexTableAsync<SeoAuditRunIndex>(table => table
                .CreateIndex("IDX_SeoAuditRun_StartedUtc", "DocumentId", nameof(SeoAuditRunIndex.StartedUtc)));

            // Adresa se v databázi neindexuje (délka 2048 překračuje limit klíče indexu u SQL Serveru), filtruje se
            // vždy v rámci jednoho běhu.
            await SchemaBuilder.CreateMapIndexTableAsync<SeoAuditPageIndex>(table => table
                .Column<string>(nameof(SeoAuditPageIndex.RunId), c => c.WithLength(26))
                .Column<string>(nameof(SeoAuditPageIndex.Url), c => c.WithLength(SeoAuditPageIndexProvider.MaxUrlLength))
                .Column<int>(nameof(SeoAuditPageIndex.StatusCode))
                .Column<int>(nameof(SeoAuditPageIndex.Depth))
                .Column<bool>(nameof(SeoAuditPageIndex.BlockedByRobots))
                .Column<bool>(nameof(SeoAuditPageIndex.IsHtml)));

            await SchemaBuilder.AlterIndexTableAsync<SeoAuditPageIndex>(table => table
                .CreateIndex("IDX_SeoAuditPage_RunId", "DocumentId", nameof(SeoAuditPageIndex.RunId), nameof(SeoAuditPageIndex.StatusCode)));

            await CreateIssueIndexAsync();
            return 2;
        }

        /// <summary>
        /// Přidá index nálezů (vyhodnocení pravidel).
        /// </summary>
        /// <returns>Číslo verze migrace.</returns>
        public async Task<int> UpdateFrom1Async()
        {
            await CreateIssueIndexAsync();
            return 2;
        }

        /// <summary>
        /// Vytvoří indexovou tabulku nálezů.
        /// </summary>
        /// <returns>Úloha.</returns>
        private async Task CreateIssueIndexAsync()
        {
            await SchemaBuilder.CreateMapIndexTableAsync<SeoAuditIssueIndex>(table => table
                .Column<string>(nameof(SeoAuditIssueIndex.RunId), c => c.WithLength(26))
                .Column<string>(nameof(SeoAuditIssueIndex.RuleId), c => c.WithLength(SeoAuditPageIndexProvider.MaxRuleIdLength)));

            await SchemaBuilder.AlterIndexTableAsync<SeoAuditIssueIndex>(table => table
                .CreateIndex("IDX_SeoAuditIssue_RunId", "DocumentId", nameof(SeoAuditIssueIndex.RunId), nameof(SeoAuditIssueIndex.RuleId)));
        }
    }
}
