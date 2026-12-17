using PV.GoogleSearchConsoleModule.Audit.Indexes;
using PV.GoogleSearchConsoleModule.Audit.Models;
using OrchardCore.Modules;
using YesSql;
using YesSql.Services;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Vyhodnotí pravidla SEO auditu nad uloženými výsledky běhu (<see cref="SeoAuditAnalyzer"/>): stránky načítá po
    /// dávkách ve dvou průchodech, nálezy a skóre zapíše do stránek a souhrn do běhu. Volá ho runner po skončení
    /// procházení a administrace při novém vyhodnocení starších běhů.
    /// </summary>
    public sealed class SeoAuditAnalysisService
    {
        /// <summary>Počet stránek načtených najednou.</summary>
        private const int BatchSize = 200;

        private readonly ISession _session;
        private readonly IClock _clock;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="session">Session YesSql.</param>
        /// <param name="clock">Hodiny.</param>
        public SeoAuditAnalysisService(ISession session, IClock clock)
        {
            _session = session;
            _clock = clock;
        }

        /// <summary>
        /// Vyhodnotí běh a uloží výsledky (stránky i běh). Předchozí nálezy běhu nahradí.
        /// </summary>
        /// <param name="run">Běh (uloží se se souhrnem).</param>
        /// <param name="cancellationToken">Zrušení (vypínání aplikace).</param>
        /// <returns>Úloha.</returns>
        public async Task AnalyzeAsync(SeoAuditRun run, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(run);

            // První průchod (bez změn dokumentů, stránkování přes Skip je stabilní) zároveň zjistí Id dokumentů;
            // druhý průchod stránky ukládá, proto jde podle seznamu Id.
            var analyzer = new SeoAuditAnalyzer();
            var ids = new List<long>();
            for (var skip = 0; ; skip += BatchSize)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var pages = (await _session.Query<SeoAuditPage, SeoAuditPageIndex>(x => x.RunId == run.RunId)
                    .OrderBy(x => x.Id)
                    .Skip(skip)
                    .Take(BatchSize)
                    .ListAsync()).ToList();

                foreach (var page in pages)
                {
                    analyzer.Collect(page);
                    ids.Add(page.Id);
                    _session.Detach(page);
                }

                if (pages.Count < BatchSize)
                {
                    break;
                }
            }

            var ruleCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            int errors = 0, warnings = 0, notices = 0;
            long scoreSum = 0;
            var scored = 0;

            foreach (var chunk in ids.Chunk(BatchSize))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var pages = (await _session.GetAsync<SeoAuditPage>(chunk)).ToList();
                foreach (var page in pages)
                {
                    analyzer.Analyze(page);
                    foreach (var issue in page.Issues)
                    {
                        ruleCounts[issue.RuleId] = ruleCounts.GetValueOrDefault(issue.RuleId) + 1;
                        switch (SeoAuditRules.Find(issue.RuleId)?.Severity)
                        {
                            case SeoAuditSeverity.Error: errors++; break;
                            case SeoAuditSeverity.Warning: warnings++; break;
                            case SeoAuditSeverity.Notice: notices++; break;
                        }
                    }

                    if (page.Score is { } score)
                    {
                        scoreSum += score;
                        scored++;
                    }

                    await _session.SaveAsync(page);
                }

                await _session.SaveChangesAsync();
                foreach (var page in pages)
                {
                    _session.Detach(page);
                }
            }

            run.RuleCounts = ruleCounts;
            run.Errors = errors;
            run.Warnings = warnings;
            run.Notices = notices;
            run.Score = scored > 0 ? (int)Math.Round(scoreSum / (double)scored, MidpointRounding.AwayFromZero) : null;
            run.AnalyzedUtc = _clock.UtcNow;

            await _session.SaveAsync(run);
            await _session.SaveChangesAsync();
        }
    }
}
