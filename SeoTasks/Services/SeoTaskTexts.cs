using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using PV.GoogleSearchConsoleModule.Audit.Services;
using PV.GoogleSearchConsoleModule.Indexing.Services;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;
using PV.GoogleSearchConsoleModule.SeoTasks.Models;

namespace PV.GoogleSearchConsoleModule.SeoTasks.Services
{
    /// <summary>
    /// Lokalizované texty SEO úkolů: názvy problémů, doporučení, podrobnosti, zdroje, závažnosti a stavy. Texty pravidel
    /// auditu a stavů pokrytí bere ze služeb auditu a indexace, když jsou jejich feature zapnuté.
    /// </summary>
    public sealed class SeoTaskTexts
    {
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// Lokalizace.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="serviceProvider">Kontejner (volitelné texty auditu a indexace).</param>
        /// <param name="localizer">Lokalizace.</param>
        public SeoTaskTexts(IServiceProvider serviceProvider, IStringLocalizer<SeoTaskTexts> localizer)
        {
            _serviceProvider = serviceProvider;
            S = localizer;
        }

        /// <summary>
        /// Název problému.
        /// </summary>
        /// <param name="task">Úkol.</param>
        /// <returns>Název.</returns>
        public string GetName(SeoTask task) => task.Source switch
        {
            SeoTaskSource.Audit => _serviceProvider.GetService<SeoAuditRuleTexts>()?.GetName(task.Code) ?? task.Code,
            _ => task.Code switch
            {
                SeoTaskCodes.IndexingNotIndexed => S["Page is not in the Google index"].Value,
                SeoTaskCodes.IndexingFailed => S["Indexing inspection failed"].Value,
                SeoTaskCodes.SpeedFieldPoor => S["Poor Core Web Vitals ({0})", GetStrategyName(task.Strategy)].Value,
                SeoTaskCodes.SpeedFieldNeedsImprovement => S["Core Web Vitals need improvement ({0})", GetStrategyName(task.Strategy)].Value,
                SeoTaskCodes.SpeedLabPoor => S["Slow page in the lab test ({0})", GetStrategyName(task.Strategy)].Value,
                SeoTaskCodes.SpeedLabNeedsImprovement => S["Page speed needs improvement in the lab test ({0})", GetStrategyName(task.Strategy)].Value,
                _ => task.Code,
            },
        };

        /// <summary>
        /// Podrobnost problému (nález auditu, stav pokrytí, skóre rychlosti).
        /// </summary>
        /// <param name="task">Úkol.</param>
        /// <returns>Text, nebo <c>null</c>.</returns>
        public string? GetDetail(SeoTask task) => task.Source switch
        {
            SeoTaskSource.Audit when task.AuditIssue != null
                => _serviceProvider.GetService<SeoAuditRuleTexts>()?.DescribeDetail(task.AuditIssue) is { Length: > 0 } detail ? detail : null,
            SeoTaskSource.Indexing when task.CoverageState != null
                => _serviceProvider.GetService<IndexingTexts>()?.GetCoverageState(task.CoverageState) ?? task.CoverageState,
            SeoTaskSource.PageSpeed => task.PerformanceScore is { } score
                ? S["Performance score {0}", score].Value
                : null,
            _ => null,
        };

        /// <summary>
        /// Doporučení, co s problémem udělat.
        /// </summary>
        /// <param name="task">Úkol.</param>
        /// <returns>Text, nebo prázdný řetězec.</returns>
        public string GetAdvice(SeoTask task) => task.Source switch
        {
            SeoTaskSource.Audit => _serviceProvider.GetService<SeoAuditRuleTexts>()?.GetAdvice(task.Code) ?? string.Empty,
            _ => task.Code switch
            {
                SeoTaskCodes.IndexingNotIndexed => S["Open the indexing detail to see why Google did not index the page. If the page should be in search, fix the cause and request indexing in Search Console."].Value,
                SeoTaskCodes.IndexingFailed => S["The module could not inspect the page. Check that the address belongs to the Search Console property."].Value,
                SeoTaskCodes.SpeedFieldPoor or SeoTaskCodes.SpeedFieldNeedsImprovement
                    => S["Real visitors experience a slow page. Open the page speed detail and start with the largest opportunities."].Value,
                SeoTaskCodes.SpeedLabPoor or SeoTaskCodes.SpeedLabNeedsImprovement
                    => S["Google does not have enough data from real visitors; the lab test shows a slow page. Open the page speed detail and start with the largest opportunities."].Value,
                _ => string.Empty,
            },
        };

        /// <summary>
        /// Název zdroje.
        /// </summary>
        /// <param name="source">Zdroj.</param>
        /// <returns>Název.</returns>
        public string GetSourceName(SeoTaskSource source) => source switch
        {
            SeoTaskSource.Audit => S["SEO audit"].Value,
            SeoTaskSource.Indexing => S["Indexing"].Value,
            _ => S["Page speed"].Value,
        };

        /// <summary>
        /// Název závažnosti.
        /// </summary>
        /// <param name="severity">Závažnost.</param>
        /// <returns>Název.</returns>
        public string GetSeverityName(SeoTaskSeverity severity) => severity switch
        {
            SeoTaskSeverity.Error => S["Error"].Value,
            SeoTaskSeverity.Warning => S["Warning"].Value,
            _ => S["Notice"].Value,
        };

        /// <summary>
        /// Název stavu.
        /// </summary>
        /// <param name="status">Stav.</param>
        /// <returns>Název.</returns>
        public string GetStatusName(SeoTaskStatus status) => status switch
        {
            SeoTaskStatus.Resolved => S["Resolved"].Value,
            SeoTaskStatus.Ignored => S["Ignored"].Value,
            _ => S["Open"].Value,
        };

        /// <summary>
        /// Třídy odznaku závažnosti.
        /// </summary>
        /// <param name="severity">Závažnost.</param>
        /// <returns>Třídy Bootstrapu.</returns>
        public static string GetSeverityCss(SeoTaskSeverity severity) => severity switch
        {
            SeoTaskSeverity.Error => "text-bg-danger",
            SeoTaskSeverity.Warning => "text-bg-warning",
            _ => "text-bg-info",
        };

        /// <summary>
        /// Třídy odznaku skóre (90–100 dobré, 50–89 potřebuje zlepšit, pod 50 špatné).
        /// </summary>
        /// <param name="score">Skóre, nebo <c>null</c>.</param>
        /// <returns>Třídy Bootstrapu.</returns>
        public static string GetScoreCss(int? score) => score switch
        {
            null => "text-bg-light",
            >= 90 => "text-bg-success",
            >= 50 => "text-bg-warning",
            _ => "text-bg-danger",
        };

        /// <summary>
        /// Název zařízení.
        /// </summary>
        /// <param name="strategy">Zařízení, nebo <c>null</c>.</param>
        /// <returns>Název.</returns>
        private string GetStrategyName(PageSpeedStrategy? strategy)
            => strategy == PageSpeedStrategy.Desktop ? S["desktop"].Value : S["mobile"].Value;
    }
}
