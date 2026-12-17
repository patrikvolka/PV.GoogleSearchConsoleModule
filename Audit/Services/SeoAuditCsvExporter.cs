using System.Text;
using Microsoft.Extensions.Localization;
using PV.GoogleSearchConsoleModule.Audit.Models;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Export nálezů běhu SEO auditu do CSV (jeden řádek na nález). Oddělovač středník a UTF-8 s BOM, aby soubor
    /// rovnou otevřel Excel v české lokalizaci. Buňky začínající znaky vzorce se zneškodní apostrofem.
    /// </summary>
    public sealed class SeoAuditCsvExporter
    {
        /// <summary>Oddělovač sloupců.</summary>
        private const char Separator = ';';

        private readonly SeoAuditQueryService _queries;
        private readonly SeoAuditRuleTexts _texts;
        private readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="queries">Čtení výsledků.</param>
        /// <param name="texts">Texty pravidel.</param>
        /// <param name="localizer">Lokalizace záhlaví.</param>
        public SeoAuditCsvExporter(SeoAuditQueryService queries, SeoAuditRuleTexts texts, IStringLocalizer<SeoAuditCsvExporter> localizer)
        {
            _queries = queries;
            _texts = texts;
            S = localizer;
        }

        /// <summary>
        /// Vytvoří CSV nálezů běhu.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <param name="ruleId">Jen nálezy pravidla; <c>null</c> = všechny nálezy.</param>
        /// <returns>Obsah souboru (UTF-8 s BOM).</returns>
        public async Task<byte[]> ExportAsync(string runId, string? ruleId)
        {
            var csv = new StringBuilder();
            AppendRow(csv,
                S["Address"], S["Status"], S["Severity"], S["Area"], S["Finding"], S["Detail"], S["Related address"], S["Page score"]);

            await _queries.ForEachPageBatchAsync(runId, ruleId, pages =>
            {
                foreach (var page in pages)
                {
                    foreach (var issue in page.Issues)
                    {
                        if (ruleId != null && issue.RuleId != ruleId)
                        {
                            continue;
                        }

                        var rule = SeoAuditRules.Find(issue.RuleId);
                        AppendRow(csv,
                            page.Url,
                            page.BlockedByRobots ? "robots.txt" : page.StatusCode.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            rule != null ? _texts.GetSeverityName(rule.Severity) : string.Empty,
                            rule != null ? _texts.GetCategoryName(rule.Category) : string.Empty,
                            _texts.GetName(issue.RuleId),
                            _texts.DescribeDetail(issue),
                            issue.Related ?? string.Empty,
                            page.Score?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
                    }
                }

                return Task.CompletedTask;
            });

            var preamble = Encoding.UTF8.GetPreamble();
            var body = Encoding.UTF8.GetBytes(csv.ToString());
            return [.. preamble, .. body];
        }

        /// <summary>
        /// Přidá řádek CSV.
        /// </summary>
        /// <param name="csv">Výstup.</param>
        /// <param name="values">Hodnoty buněk.</param>
        private static void AppendRow(StringBuilder csv, params string[] values)
        {
            for (var i = 0; i < values.Length; i++)
            {
                if (i > 0)
                {
                    csv.Append(Separator);
                }

                csv.Append(Escape(values[i]));
            }

            csv.Append("\r\n");
        }

        /// <summary>
        /// Upraví hodnotu buňky: zneškodní vzorce (=, +, -, @, tabulátor, CR) a uzavře do uvozovek, je-li třeba.
        /// </summary>
        /// <param name="value">Hodnota.</param>
        /// <returns>Hodnota pro CSV.</returns>
        private static string Escape(string? value)
        {
            value ??= string.Empty;
            if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
            {
                value = "'" + value;
            }

            return value.IndexOfAny([Separator, '"', '\r', '\n']) >= 0
                ? "\"" + value.Replace("\"", "\"\"") + "\""
                : value;
        }
    }
}
