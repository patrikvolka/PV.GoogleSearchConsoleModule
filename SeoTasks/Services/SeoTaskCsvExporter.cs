using System.Globalization;
using System.Text;
using Microsoft.Extensions.Localization;
using PV.GoogleSearchConsoleModule.SeoTasks.Models;

namespace PV.GoogleSearchConsoleModule.SeoTasks.Services
{
    /// <summary>
    /// Export SEO úkolů do CSV (jeden řádek na úkol, pořadí podle dopadu). Oddělovač středník a UTF-8 s BOM, aby soubor
    /// rovnou otevřel Excel v české lokalizaci. Buňky začínající znaky vzorce se zneškodní apostrofem.
    /// </summary>
    public sealed class SeoTaskCsvExporter
    {
        /// <summary>Oddělovač sloupců.</summary>
        private const char Separator = ';';

        /// <summary>Kolik úkolů se načítá najednou.</summary>
        private const int BatchSize = 500;

        private readonly SeoTaskService _taskService;
        private readonly SeoTaskTexts _texts;
        private readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="taskService">Dotazy na úkoly.</param>
        /// <param name="texts">Texty úkolů.</param>
        /// <param name="localizer">Lokalizace záhlaví.</param>
        public SeoTaskCsvExporter(SeoTaskService taskService, SeoTaskTexts texts, IStringLocalizer<SeoTaskCsvExporter> localizer)
        {
            _taskService = taskService;
            _texts = texts;
            S = localizer;
        }

        /// <summary>
        /// Vytvoří CSV úkolů podle filtru.
        /// </summary>
        /// <param name="filter">Filtr (stejný jako v seznamu úkolů).</param>
        /// <returns>Obsah souboru (UTF-8 s BOM).</returns>
        public async Task<byte[]> ExportAsync(SeoTaskFilter filter)
        {
            var csv = new StringBuilder();
            AppendRow(csv,
                S["Severity"], S["Source"], S["Problem"], S["Detail"], S["Recommendation"], S["Page"], S["Address"],
                S["Clicks"], S["Impressions"], S["Impact"], S["Status"], S["Since"], S["Resolved"], S["Changed by"]);

            for (var skip = 0; ; skip += BatchSize)
            {
                var (tasks, total) = await _taskService.GetTasksAsync(filter, skip, BatchSize);
                foreach (var task in tasks)
                {
                    AppendRow(csv,
                        _texts.GetSeverityName(task.Severity),
                        _texts.GetSourceName(task.Source),
                        _texts.GetName(task),
                        _texts.GetDetail(task) ?? string.Empty,
                        _texts.GetAdvice(task),
                        task.PageTitle ?? string.Empty,
                        task.Url,
                        task.Clicks.ToString(CultureInfo.InvariantCulture),
                        task.Impressions.ToString(CultureInfo.InvariantCulture),
                        task.Impact.ToString(CultureInfo.InvariantCulture),
                        _texts.GetStatusName(task.Status),
                        FormatDate(task.FirstSeenUtc),
                        task.ResolvedUtc is { } resolved ? FormatDate(resolved) : string.Empty,
                        task.StatusChangedBy ?? string.Empty);
                }

                if (tasks.Count < BatchSize || skip + BatchSize >= total)
                {
                    break;
                }
            }

            var preamble = Encoding.UTF8.GetPreamble();
            var body = Encoding.UTF8.GetBytes(csv.ToString());
            return [.. preamble, .. body];
        }

        /// <summary>
        /// Datum ve formátu, který Excel rozpozná (ISO 8601, UTC).
        /// </summary>
        /// <param name="utc">Čas v UTC.</param>
        /// <returns>Text <c>yyyy-MM-dd HH:mm</c>.</returns>
        private static string FormatDate(DateTime utc) => utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        /// <summary>
        /// Přidá řádek CSV.
        /// </summary>
        /// <param name="csv">Výstup.</param>
        /// <param name="values">Hodnoty buněk.</param>
        private static void AppendRow(StringBuilder csv, params object[] values)
        {
            for (var i = 0; i < values.Length; i++)
            {
                if (i > 0)
                {
                    csv.Append(Separator);
                }

                csv.Append(Escape(values[i]?.ToString() ?? string.Empty));
            }

            csv.Append("\r\n");
        }

        /// <summary>
        /// Upraví hodnotu buňky: zneškodní vzorce (CSV injection) a obalí uvozovkami, když obsahuje oddělovač,
        /// uvozovky nebo konec řádku.
        /// </summary>
        /// <param name="value">Hodnota.</param>
        /// <returns>Bezpečná hodnota buňky.</returns>
        private static string Escape(string value)
        {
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
