using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PV.GoogleSearchConsoleModule.Audit.Models;
using PV.GoogleSearchConsoleModule.Audit.Services;
using PV.GoogleSearchConsoleModule.Indexing.Services;
using PV.GoogleSearchConsoleModule.Models;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;
using PV.GoogleSearchConsoleModule.PageSpeed.Services;
using PV.GoogleSearchConsoleModule.Services;
using PV.GoogleSearchConsoleModule.SeoTasks.Models;

namespace PV.GoogleSearchConsoleModule.SeoTasks.Services
{
    /// <summary>
    /// Jeden zjištěný problém (budoucí nebo existující úkol).
    /// </summary>
    public sealed class SeoTaskProblem
    {
        /// <summary>Zdroj.</summary>
        public required SeoTaskSource Source { get; init; }

        /// <summary>Kód problému.</summary>
        public required string Code { get; init; }

        /// <summary>Adresa stránky.</summary>
        public required string Url { get; init; }

        /// <summary>Závažnost.</summary>
        public required SeoTaskSeverity Severity { get; init; }

        /// <summary>Název stránky, nebo <c>null</c>.</summary>
        public string? PageTitle { get; init; }

        /// <summary>Položka obsahu, nebo <c>null</c>.</summary>
        public string? ContentItemId { get; init; }

        /// <summary>Nález auditu, nebo <c>null</c>.</summary>
        public SeoAuditIssue? AuditIssue { get; init; }

        /// <summary>Běh auditu, nebo <c>null</c>.</summary>
        public string? AuditRunId { get; init; }

        /// <summary>Stav pokrytí podle Googlu, nebo <c>null</c>.</summary>
        public string? CoverageState { get; init; }

        /// <summary>Zařízení, nebo <c>null</c>.</summary>
        public PageSpeedStrategy? Strategy { get; init; }

        /// <summary>Skóre výkonu Lighthouse, nebo <c>null</c>.</summary>
        public int? PerformanceScore { get; init; }

        /// <summary>Hodnocení Core Web Vitals, nebo <c>null</c>.</summary>
        public string? FieldCategory { get; init; }

        /// <summary>Klíč problému (<see cref="SeoTaskScoring.MakeKey"/>).</summary>
        public string Key => SeoTaskScoring.MakeKey(Source, Code, Strategy, Url);
    }

    /// <summary>
    /// Výsledek sběru problémů.
    /// </summary>
    public sealed class SeoTaskCollection
    {
        /// <summary>Problémy ze všech dostupných zdrojů.</summary>
        public List<SeoTaskProblem> Problems { get; } = [];

        /// <summary>
        /// Zdroje, ze kterých se problémy podařilo načíst. Úkoly ostatních zdrojů (vypnutá feature, audit ještě
        /// neproběhl) přepočet nemění.
        /// </summary>
        public HashSet<SeoTaskSource> CollectedSources { get; } = [];

        /// <summary>Skóre posledního vyhodnoceného auditu, nebo <c>null</c>.</summary>
        public int? AuditScore { get; set; }

        /// <summary>Začátek posledního vyhodnoceného běhu auditu, nebo <c>null</c>.</summary>
        public DateTime? AuditRunUtc { get; set; }

        /// <summary>Podíl zkontrolovaných stránek v indexu v procentech, nebo <c>null</c>.</summary>
        public int? IndexedPercent { get; set; }

        /// <summary>Počet zkontrolovaných stránek (v indexu i mimo něj).</summary>
        public int IndexingInspected { get; set; }

        /// <summary>Skóre rychlosti, nebo <c>null</c>.</summary>
        public int? SpeedScore { get; set; }

        /// <summary>Počet měření pro skóre rychlosti.</summary>
        public int SpeedMeasured { get; set; }
    }

    /// <summary>
    /// Sbírá problémy ze SEO auditu, indexace a měření rychlosti a návštěvnost stránek ze Search Console. Služby
    /// zdrojů bere z kontejneru volitelně: registrují je jen zapnuté feature.
    /// </summary>
    public sealed class SeoTaskCollector
    {
        /// <summary>Kolik stránek indexace se načítá najednou.</summary>
        private const int IndexingBatchSize = 500;

        /// <summary>Období návštěvnosti stránek (dny).</summary>
        public const int TrafficDays = 28;

        /// <summary>Nejvýše řádků stránek ze Search Console.</summary>
        private const int TrafficMaxRows = 25_000;

        private readonly IServiceProvider _serviceProvider;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly IGoogleSearchConsoleService _searchConsoleService;
        private readonly ILogger<SeoTaskCollector> _logger;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="serviceProvider">Kontejner (volitelné služby zdrojů).</param>
        /// <param name="settingsService">Konfigurace Search Console.</param>
        /// <param name="searchConsoleService">Data Search Console.</param>
        /// <param name="logger">Logger.</param>
        public SeoTaskCollector(
            IServiceProvider serviceProvider,
            IGoogleSearchConsoleSettingsService settingsService,
            IGoogleSearchConsoleService searchConsoleService,
            ILogger<SeoTaskCollector> logger)
        {
            _serviceProvider = serviceProvider;
            _settingsService = settingsService;
            _searchConsoleService = searchConsoleService;
            _logger = logger;
        }

        /// <summary>
        /// Načte problémy a složky skóre ze všech dostupných zdrojů.
        /// </summary>
        /// <returns>Výsledek sběru.</returns>
        public async Task<SeoTaskCollection> CollectAsync()
        {
            var collection = new SeoTaskCollection();
            await CollectAuditAsync(collection);
            await CollectIndexingAsync(collection);
            await CollectPageSpeedAsync(collection);
            return collection;
        }

        /// <summary>
        /// Načte návštěvnost stránek za <see cref="TrafficDays"/> dní ze Search Console.
        /// </summary>
        /// <returns>
        /// Slovník podle <see cref="SeoTaskScoring.TrafficKey"/> (kliknutí, zobrazení); <c>null</c>, když Search Console
        /// není nastavená; při chybě prázdný slovník a <c>Failed</c> = <c>true</c>.
        /// </returns>
        public async Task<(Dictionary<string, (int Clicks, int Impressions)>? Traffic, bool Failed)> LoadTrafficAsync()
        {
            if (!await _settingsService.IsConfiguredAsync())
            {
                return (null, false);
            }

            try
            {
                var rows = await _searchConsoleService.QueryRowsAsync(new SearchConsoleQuery
                {
                    Range = SearchConsoleDateRange.ForLastDays(TrafficDays),
                    Dimensions = [SearchConsoleDimensions.Page],
                    MaxRows = TrafficMaxRows,
                });

                var traffic = new Dictionary<string, (int Clicks, int Impressions)>(StringComparer.Ordinal);
                foreach (var row in rows)
                {
                    if (row.Keys.Count > 0 && SeoTaskScoring.TrafficKey(row.Keys[0]) is { } key)
                    {
                        // Varianty adresy (www, lomítko) mají stejný klíč: sečtou se.
                        traffic[key] = traffic.TryGetValue(key, out var existing)
                            ? (existing.Clicks + row.Clicks, existing.Impressions + row.Impressions)
                            : (row.Clicks, row.Impressions);
                    }
                }

                return (traffic, false);
            }
            catch (GoogleSearchConsoleException ex)
            {
                _logger.LogWarning(ex, "SEO úkoly: návštěvnost stránek ze Search Console se nenačetla ({Kind})", ex.Kind);
                return ([], true);
            }
        }

        /// <summary>
        /// Nálezy posledního vyhodnoceného běhu SEO auditu.
        /// </summary>
        /// <param name="collection">Výsledek sběru.</param>
        /// <returns>Úloha.</returns>
        private async Task CollectAuditAsync(SeoTaskCollection collection)
        {
            if (_serviceProvider.GetService<SeoAuditQueryService>() is not { } queries
                || await queries.GetLatestAnalyzedRunAsync() is not { } run)
            {
                return;
            }

            collection.CollectedSources.Add(SeoTaskSource.Audit);
            collection.AuditScore = run.Score;
            collection.AuditRunUtc = run.StartedUtc;

            await queries.ForEachPageBatchAsync(run.RunId, null, pages =>
            {
                foreach (var page in pages)
                {
                    foreach (var issue in page.Issues)
                    {
                        if (SeoAuditRules.Find(issue.RuleId) is not { } rule)
                        {
                            continue;
                        }

                        collection.Problems.Add(new SeoTaskProblem
                        {
                            Source = SeoTaskSource.Audit,
                            Code = issue.RuleId,
                            Url = page.Url,
                            Severity = rule.Severity switch
                            {
                                SeoAuditSeverity.Error => SeoTaskSeverity.Error,
                                SeoAuditSeverity.Warning => SeoTaskSeverity.Warning,
                                _ => SeoTaskSeverity.Notice,
                            },
                            PageTitle = page.Title,
                            AuditIssue = issue,
                            AuditRunId = run.RunId,
                        });
                    }
                }

                return Task.CompletedTask;
            });
        }

        /// <summary>
        /// Stránky mimo index a stránky, jejichž kontrola selhala.
        /// </summary>
        /// <param name="collection">Výsledek sběru.</param>
        /// <returns>Úloha.</returns>
        private async Task CollectIndexingAsync(SeoTaskCollection collection)
        {
            if (_serviceProvider.GetService<IndexingQueryService>() is not { } queries)
            {
                return;
            }

            collection.CollectedSources.Add(SeoTaskSource.Indexing);
            var summary = await queries.GetSummaryAsync();
            collection.IndexingInspected = summary.Indexed + summary.NotIndexed;
            collection.IndexedPercent = collection.IndexingInspected > 0
                ? (int)Math.Round(summary.Indexed * 100.0 / collection.IndexingInspected)
                : null;

            foreach (var (filter, code, severity) in new[]
            {
                (IndexingPageFilter.NotIndexed, SeoTaskCodes.IndexingNotIndexed, SeoTaskSeverity.Warning),
                (IndexingPageFilter.Failed, SeoTaskCodes.IndexingFailed, SeoTaskSeverity.Notice),
            })
            {
                for (var skip = 0; ; skip += IndexingBatchSize)
                {
                    var (items, _) = await queries.GetPagesAsync(filter, null, null, skip, IndexingBatchSize);
                    foreach (var page in items)
                    {
                        collection.Problems.Add(new SeoTaskProblem
                        {
                            Source = SeoTaskSource.Indexing,
                            Code = code,
                            Url = page.Url,
                            Severity = severity,
                            PageTitle = page.DisplayText,
                            ContentItemId = page.ContentItemId,
                            CoverageState = page.Result?.CoverageState,
                        });
                    }

                    if (items.Count < IndexingBatchSize)
                    {
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Měřené stránky se špatnými nebo zlepšení potřebujícími Core Web Vitals, bez dat návštěvníků se slabým
        /// skóre výkonu.
        /// </summary>
        /// <param name="collection">Výsledek sběru.</param>
        /// <returns>Úloha.</returns>
        private async Task CollectPageSpeedAsync(SeoTaskCollection collection)
        {
            if (_serviceProvider.GetService<PageSpeedQueryService>() is not { } queries)
            {
                return;
            }

            collection.CollectedSources.Add(SeoTaskSource.PageSpeed);
            var scores = new List<int>();
            foreach (var row in await queries.GetOverviewAsync())
            {
                foreach (var (result, strategy) in new[] { (row.Mobile, PageSpeedStrategy.Mobile), (row.Desktop, PageSpeedStrategy.Desktop) })
                {
                    if (result.LastSuccessful is not { } measurement)
                    {
                        continue;
                    }

                    var category = measurement.PageField?.OverallCategory;
                    if (SeoTaskScoring.GetSpeedScore(category, measurement.PerformanceScore) is { } score)
                    {
                        scores.Add(score);
                    }

                    (string Code, SeoTaskSeverity Severity)? problem = category switch
                    {
                        PageSpeedTexts.Poor => (SeoTaskCodes.SpeedFieldPoor, SeoTaskSeverity.Error),
                        PageSpeedTexts.NeedsImprovement => (SeoTaskCodes.SpeedFieldNeedsImprovement, SeoTaskSeverity.Warning),
                        PageSpeedTexts.Good => null,
                        _ => measurement.PerformanceScore switch
                        {
                            < 50 => (SeoTaskCodes.SpeedLabPoor, SeoTaskSeverity.Warning),
                            < 90 => (SeoTaskCodes.SpeedLabNeedsImprovement, SeoTaskSeverity.Notice),
                            _ => null,
                        },
                    };

                    if (problem is { } p)
                    {
                        collection.Problems.Add(new SeoTaskProblem
                        {
                            Source = SeoTaskSource.PageSpeed,
                            Code = p.Code,
                            Url = row.Page.Url,
                            Severity = p.Severity,
                            PageTitle = row.Page.Label,
                            Strategy = strategy,
                            PerformanceScore = measurement.PerformanceScore,
                            FieldCategory = category,
                        });
                    }
                }
            }

            collection.SpeedMeasured = scores.Count;
            collection.SpeedScore = scores.Count > 0 ? (int)Math.Round(scores.Average()) : null;
        }
    }
}
