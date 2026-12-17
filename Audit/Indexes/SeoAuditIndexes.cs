using PV.GoogleSearchConsoleModule.Audit.Models;
using YesSql.Indexes;

namespace PV.GoogleSearchConsoleModule.Audit.Indexes
{
    /// <summary>
    /// Index běhů SEO auditu: seznam běhů, plánování a hledání přerušených běhů.
    /// </summary>
    public class SeoAuditRunIndex : MapIndex
    {
        /// <summary>Identifikátor běhu.</summary>
        public string RunId { get; set; } = string.Empty;

        /// <summary>Stav (<see cref="SeoAuditRunStatus"/> jako text).</summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>Začátek běhu (UTC).</summary>
        public DateTime StartedUtc { get; set; }
    }

    /// <summary>
    /// Index výsledků stránek: filtrování výsledků běhu podle stavu a mazání starých běhů.
    /// </summary>
    public class SeoAuditPageIndex : MapIndex
    {
        /// <summary>Identifikátor běhu.</summary>
        public string RunId { get; set; } = string.Empty;

        /// <summary>Procházená adresa.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>HTTP stav první odpovědi; 0 = nenačteno.</summary>
        public int StatusCode { get; set; }

        /// <summary>Hloubka prokliku; -1 = jen ze sitemapy.</summary>
        public int Depth { get; set; }

        /// <summary>Zda <c>robots.txt</c> procházení zakazuje.</summary>
        public bool BlockedByRobots { get; set; }

        /// <summary>Zda jde o analyzovanou HTML stránku.</summary>
        public bool IsHtml { get; set; }
    }

    /// <summary>
    /// Index nálezů: jeden řádek na nález stránky (stránka má nejvýše jeden nález na pravidlo). Slouží k výpisu
    /// stránek s nálezem daného pravidla.
    /// </summary>
    public class SeoAuditIssueIndex : MapIndex
    {
        /// <summary>Identifikátor běhu.</summary>
        public string RunId { get; set; } = string.Empty;

        /// <summary>Identifikátor pravidla.</summary>
        public string RuleId { get; set; } = string.Empty;
    }

    /// <summary>
    /// Mapuje <see cref="SeoAuditRun"/> na <see cref="SeoAuditRunIndex"/>.
    /// </summary>
    public class SeoAuditRunIndexProvider : IndexProvider<SeoAuditRun>
    {
        /// <inheritdoc/>
        public override void Describe(DescribeContext<SeoAuditRun> context)
        {
            context.For<SeoAuditRunIndex>()
                .Map(run => new SeoAuditRunIndex
                {
                    RunId = run.RunId,
                    Status = run.Status.ToString(),
                    StartedUtc = run.StartedUtc,
                });
        }
    }

    /// <summary>
    /// Mapuje <see cref="SeoAuditPage"/> na <see cref="SeoAuditPageIndex"/>.
    /// </summary>
    public class SeoAuditPageIndexProvider : IndexProvider<SeoAuditPage>
    {
        /// <summary>Největší délka adresy v indexu (delší se zkrátí, dokument ji má celou).</summary>
        public const int MaxUrlLength = 2048;

        /// <inheritdoc/>
        public override void Describe(DescribeContext<SeoAuditPage> context)
        {
            context.For<SeoAuditPageIndex>()
                .Map(page => new SeoAuditPageIndex
                {
                    RunId = page.RunId,
                    Url = page.Url.Length > MaxUrlLength ? page.Url[..MaxUrlLength] : page.Url,
                    StatusCode = page.StatusCode,
                    Depth = page.Depth,
                    BlockedByRobots = page.BlockedByRobots,
                    IsHtml = page.IsHtml,
                });

            context.For<SeoAuditIssueIndex>()
                .Map(page => page.Issues
                    .Select(issue => issue.RuleId)
                    .Distinct(StringComparer.Ordinal)
                    .Select(ruleId => new SeoAuditIssueIndex
                    {
                        RunId = page.RunId,
                        RuleId = ruleId.Length > MaxRuleIdLength ? ruleId[..MaxRuleIdLength] : ruleId,
                    }));
        }

        /// <summary>Největší délka identifikátoru pravidla v indexu.</summary>
        public const int MaxRuleIdLength = 50;
    }
}
