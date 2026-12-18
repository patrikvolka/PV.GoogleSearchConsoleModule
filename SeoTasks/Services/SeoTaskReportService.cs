using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.Email;
using OrchardCore.Entities;
using OrchardCore.Localization;
using OrchardCore.Modules;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Models;
using PV.GoogleSearchConsoleModule.SeoTasks.Indexes;
using PV.GoogleSearchConsoleModule.SeoTasks.Models;
using PV.GoogleSearchConsoleModule.Services;
using YesSql;

namespace PV.GoogleSearchConsoleModule.SeoTasks.Services
{
    /// <summary>
    /// Výsledek odeslání týdenního souhrnu.
    /// </summary>
    public enum SeoTaskReportSendResult
    {
        /// <summary>E-mail se odeslal.</summary>
        Sent,

        /// <summary>Nejsou zadaní žádní příjemci.</summary>
        NoRecipients,

        /// <summary>Modul OrchardCore Email není zapnutý.</summary>
        EmailUnavailable,

        /// <summary>Odeslání selhalo (chyba je v <see cref="SeoTaskState.LastEmailError"/>).</summary>
        Failed,

        /// <summary>Právě běží přepočet nebo jiné odeslání.</summary>
        Busy,
    }

    /// <summary>
    /// Týdenní souhrn SEO úkolů e-mailem (OrchardCore Email): SEO skóre a jeho změna, nové a nejdůležitější úkoly
    /// a propady návštěvnosti ze Search Console za posledních 7 dní proti předchozím 7 dnům.
    /// </summary>
    public sealed class SeoTaskReportService
    {
        /// <summary>Za kolik dní souhrn shrnuje změny.</summary>
        public const int ReportDays = 7;

        /// <summary>Kolik úkolů se v souhrnu vypisuje v jednom seznamu.</summary>
        private const int TaskCount = 10;

        /// <summary>Kolik stránek s propadem návštěvnosti se vypisuje.</summary>
        private const int DeclineCount = 5;

        /// <summary>Nejkratší rozestup automatických odeslání (týden s rezervou na posun hodiny odeslání).</summary>
        private static readonly TimeSpan MinInterval = TimeSpan.FromDays(6);

        private readonly ISession _session;
        private readonly SeoTaskService _taskService;
        private readonly SeoTaskCoordinator _coordinator;
        private readonly SeoTaskTexts _texts;
        private readonly ISiteService _siteService;
        private readonly IServiceProvider _serviceProvider;
        private readonly IClock _clock;
        private readonly ILocalClock _localClock;
        private readonly AdminOptions _adminOptions;
        private readonly ILogger<SeoTaskReportService> _logger;

        /// <summary>
        /// Lokalizace textů e-mailu.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="session">YesSql session.</param>
        /// <param name="taskService">SEO úkoly a jejich stav.</param>
        /// <param name="coordinator">Zámek přepočtu (sdílený s odesláním, obojí ukládá stav).</param>
        /// <param name="texts">Texty úkolů.</param>
        /// <param name="siteService">Nastavení webu.</param>
        /// <param name="serviceProvider">Volitelné služby (e-mail, Search Console, lokalizace).</param>
        /// <param name="clock">Hodiny.</param>
        /// <param name="localClock">Místní čas webu.</param>
        /// <param name="adminOptions">Prefix adres administrace.</param>
        /// <param name="localizer">Lokalizace.</param>
        /// <param name="logger">Logger.</param>
        public SeoTaskReportService(
            ISession session,
            SeoTaskService taskService,
            SeoTaskCoordinator coordinator,
            SeoTaskTexts texts,
            ISiteService siteService,
            IServiceProvider serviceProvider,
            IClock clock,
            ILocalClock localClock,
            IOptions<AdminOptions> adminOptions,
            IStringLocalizer<SeoTaskReportService> localizer,
            ILogger<SeoTaskReportService> logger)
        {
            _session = session;
            _taskService = taskService;
            _coordinator = coordinator;
            _texts = texts;
            _siteService = siteService;
            _serviceProvider = serviceProvider;
            _clock = clock;
            _localClock = localClock;
            _adminOptions = adminOptions.Value;
            S = localizer;
            _logger = logger;
        }

        /// <summary>
        /// Zda je čas na automatické odeslání: e-mail je zapnutý, má příjemce, je nastavený den v týdnu po
        /// <see cref="SeoTaskSettings.SendHour"/> hodině místního času a od posledního pokusu uplynulo aspoň 6 dní.
        /// </summary>
        /// <returns><c>true</c>, když se má souhrn odeslat.</returns>
        public async Task<bool> IsDueAsync()
        {
            var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<SeoTaskSettings>();
            if (!settings.WeeklyEmailEnabled || SeoTaskSettings.ParseRecipients(settings.Recipients, out _).Count == 0)
            {
                return false;
            }

            var local = await _localClock.GetLocalNowAsync();
            if (local.DayOfWeek != settings.DayOfWeek || local.Hour < SeoTaskSettings.SendHour)
            {
                return false;
            }

            var state = await _taskService.LoadStateAsync();
            return state.LastEmailAttemptUtc == null || state.LastEmailAttemptUtc.Value + MinInterval <= _clock.UtcNow;
        }

        /// <summary>
        /// Sestaví a odešle souhrn příjemcům z nastavení a zapíše výsledek do stavu. Texty jsou ve výchozím jazyce webu.
        /// </summary>
        /// <param name="wait">Jak dlouho čekat na zámek (úloha na pozadí nečeká).</param>
        /// <returns>Výsledek odeslání.</returns>
        public async Task<SeoTaskReportSendResult> SendAsync(TimeSpan wait)
        {
            var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<SeoTaskSettings>();
            var recipients = SeoTaskSettings.ParseRecipients(settings.Recipients, out _);
            if (recipients.Count == 0)
            {
                return SeoTaskReportSendResult.NoRecipients;
            }

            if (_serviceProvider.GetService<IEmailService>() is not { } emailService)
            {
                return SeoTaskReportSendResult.EmailUnavailable;
            }

            if (!await _coordinator.Lock.WaitAsync(wait))
            {
                return SeoTaskReportSendResult.Busy;
            }

            try
            {
                string subject;
                string body;
                using (CultureScope.Create(await GetCultureAsync()))
                {
                    var report = await BuildAsync();
                    subject = S["SEO summary of {0}: score {1}, {2} open tasks", report.SiteName, report.Score?.ToString(CultureInfo.CurrentCulture) ?? "—", report.OpenCount].Value;
                    body = Render(report);
                }

                string? error = null;
                try
                {
                    var result = await emailService.SendAsync(new MailMessage
                    {
                        To = string.Join(", ", recipients),
                        Subject = subject,
                        HtmlBody = body,
                    });

                    if (!result.Succeeded)
                    {
                        error = string.Join("; ", result.Errors.Select(e => e.Message.Value));
                        if (string.IsNullOrWhiteSpace(error))
                        {
                            error = S["The e-mail service did not send the message."].Value;
                        }
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Týdenní souhrn SEO úkolů se nepodařilo odeslat.");
                    error = ex.Message;
                }

                var state = await _taskService.LoadStateAsync();
                state.LastEmailAttemptUtc = _clock.UtcNow;
                state.LastEmailError = error;
                if (error == null)
                {
                    state.LastEmailUtc = state.LastEmailAttemptUtc;
                    _logger.LogInformation("Týdenní souhrn SEO úkolů odeslán {Count} příjemcům.", recipients.Count);
                }
                else
                {
                    _logger.LogWarning("Týdenní souhrn SEO úkolů se neodeslal: {Error}", error);
                }

                await _session.SaveAsync(state);
                await _session.SaveChangesAsync();
                return error == null ? SeoTaskReportSendResult.Sent : SeoTaskReportSendResult.Failed;
            }
            finally
            {
                _coordinator.Lock.Release();
            }
        }

        /// <summary>
        /// Sestaví data souhrnu.
        /// </summary>
        /// <returns>Data souhrnu.</returns>
        private async Task<SeoTaskReport> BuildAsync()
        {
            var site = await _siteService.GetSiteSettingsAsync();
            var state = await _taskService.LoadStateAsync();
            var counts = await _taskService.GetCountsAsync();
            var since = _clock.UtcNow.AddDays(-ReportDays);
            var open = (int)SeoTaskStatus.Open;

            var newQuery = _session.Query<SeoTask, SeoTaskIndex>(x => x.Status == open && x.FirstSeenUtc >= since);
            var newCount = await newQuery.CountAsync();
            var newTasks = (await newQuery.OrderByDescending(x => x.Impact).ThenBy(x => x.Id).Take(TaskCount).ListAsync()).ToList();
            var (topTasks, _) = await _taskService.GetTasksAsync(new SeoTaskFilter(SeoTaskStatus.Open, null, null, null), 0, TaskCount);

            // Skóre před týdnem: poslední bod historie nejpozději v den začátku období.
            var previousScore = state.History.LastOrDefault(p => p.DateUtc <= since.Date)?.Score;

            var report = new SeoTaskReport
            {
                SiteName = string.IsNullOrWhiteSpace(site.SiteName) ? site.BaseUrl ?? string.Empty : site.SiteName,
                Score = state.Score,
                PreviousScore = previousScore,
                AuditScore = state.AuditScore,
                IndexedPercent = state.IndexedPercent,
                SpeedScore = state.SpeedScore,
                LastRefreshUtc = state.LastRefreshUtc,
                Counts = counts,
                NewCount = newCount,
                NewTasks = newTasks,
                TopTasks = topTasks,
                TasksUrl = BuildAdminUrl(site.BaseUrl, "SeoTasks"),
            };

            await LoadTrafficAsync(report);
            return report;
        }

        /// <summary>
        /// Doplní srovnání návštěvnosti ze Search Console (posledních 7 dní proti předchozím 7 dnům).
        /// Bez nastavené Search Console se srovnání vynechá, chyba API se do souhrnu zapíše jako poznámka.
        /// </summary>
        /// <param name="report">Souhrn.</param>
        private async Task LoadTrafficAsync(SeoTaskReport report)
        {
            if (_serviceProvider.GetService<IGoogleSearchConsoleSettingsService>() is not { } settingsService
                || _serviceProvider.GetService<ISearchConsoleAnalysisService>() is not { } analysis
                || !await settingsService.IsConfiguredAsync())
            {
                return;
            }

            try
            {
                report.Traffic = await analysis.GetComparisonAsync(
                    new SearchConsoleReportOptions { Days = ReportDays },
                    SearchConsoleComparisonMode.PreviousPeriod);
            }
            catch (GoogleSearchConsoleException ex)
            {
                _logger.LogWarning(ex, "Týdenní souhrn SEO úkolů: návštěvnost ze Search Console se nenačetla.");
                report.TrafficFailed = true;
            }
        }

        /// <summary>
        /// Vykreslí souhrn jako HTML e-mailu (inline styly, tabulky; e-mailoví klienti nepodporují externí CSS).
        /// </summary>
        /// <param name="report">Data souhrnu.</param>
        /// <returns>HTML tělo e-mailu.</returns>
        private string Render(SeoTaskReport report)
        {
            var e = HtmlEncoder.Default;
            var html = new StringBuilder();
            html.Append("<div style=\"font-family:Segoe UI,Arial,sans-serif;font-size:14px;color:#212529;max-width:720px\">");
            html.Append("<h1 style=\"font-size:20px;margin:0 0 4px\">").Append(e.Encode(S["Weekly SEO summary"].Value)).Append("</h1>");
            html.Append("<p style=\"color:#6c757d;margin:0 0 16px\">").Append(e.Encode(report.SiteName)).Append("</p>");

            // Skóre.
            html.Append("<table style=\"border-collapse:collapse;margin-bottom:16px\"><tr>");
            AppendScoreCell(html, S["SEO score"].Value, report.Score, report.Score is { } score && report.PreviousScore is { } previous ? score - previous : null);
            AppendScoreCell(html, S["SEO audit"].Value, report.AuditScore, null);
            AppendScoreCell(html, S["Pages in the Google index"].Value, report.IndexedPercent, null);
            AppendScoreCell(html, S["Page speed"].Value, report.SpeedScore, null);
            html.Append("</tr></table>");

            // Počty úkolů.
            html.Append("<p style=\"margin:0 0 16px\">")
                .Append(e.Encode(S["Open tasks: {0} (errors {1}, warnings {2}, notices {3}). New in the last {4} days: {5}.",
                    report.OpenCount,
                    report.Counts.OpenBySeverity.GetValueOrDefault(SeoTaskSeverity.Error),
                    report.Counts.OpenBySeverity.GetValueOrDefault(SeoTaskSeverity.Warning),
                    report.Counts.OpenBySeverity.GetValueOrDefault(SeoTaskSeverity.Notice),
                    ReportDays,
                    report.NewCount].Value))
                .Append("</p>");

            if (report.LastRefreshUtc == null)
            {
                html.Append("<p style=\"color:#6c757d\">").Append(e.Encode(S["The SEO tasks have not been calculated yet."].Value)).Append("</p>");
            }

            AppendTasks(html, S["New problems in the last {0} days", ReportDays].Value, report.NewTasks);
            AppendTasks(html, S["Most important open tasks"].Value, report.TopTasks);
            AppendTraffic(html, report);

            if (report.TasksUrl != null)
            {
                html.Append("<p style=\"margin:24px 0 8px\"><a href=\"").Append(e.Encode(report.TasksUrl))
                    .Append("\" style=\"background:#0d6efd;color:#fff;padding:8px 16px;border-radius:4px;text-decoration:none\">")
                    .Append(e.Encode(S["Open the SEO tasks"].Value)).Append("</a></p>");
            }

            html.Append("<p style=\"color:#6c757d;font-size:12px;margin-top:24px\">")
                .Append(e.Encode(S["This e-mail is sent by the Google Search Console module. You can turn it off in the module settings."].Value))
                .Append("</p></div>");
            return html.ToString();
        }

        /// <summary>
        /// Přidá buňku se skóre.
        /// </summary>
        /// <param name="html">Výstup.</param>
        /// <param name="label">Popisek.</param>
        /// <param name="score">Skóre, nebo <c>null</c>.</param>
        /// <param name="change">Změna proti minulému týdnu, nebo <c>null</c>.</param>
        private void AppendScoreCell(StringBuilder html, string label, int? score, int? change)
        {
            var e = HtmlEncoder.Default;
            var color = score switch
            {
                null => "#6c757d",
                >= 90 => "#198754",
                >= 50 => "#fd7e14",
                _ => "#dc3545",
            };

            html.Append("<td style=\"padding:8px 16px 8px 0;vertical-align:top\"><div style=\"font-size:12px;color:#6c757d\">")
                .Append(e.Encode(label)).Append("</div><div style=\"font-size:24px;font-weight:bold;color:").Append(color).Append("\">")
                .Append(score?.ToString(CultureInfo.CurrentCulture) ?? "—").Append("</div>");
            if (change is { } value)
            {
                html.Append("<div style=\"font-size:12px;color:").Append(value < 0 ? "#dc3545" : "#6c757d").Append("\">")
                    .Append(e.Encode(S["{0} since last week", value.ToString("+0;-0;0", CultureInfo.CurrentCulture)].Value)).Append("</div>");
            }

            html.Append("</td>");
        }

        /// <summary>
        /// Přidá seznam úkolů.
        /// </summary>
        /// <param name="html">Výstup.</param>
        /// <param name="title">Nadpis seznamu.</param>
        /// <param name="tasks">Úkoly.</param>
        private void AppendTasks(StringBuilder html, string title, IReadOnlyList<SeoTask> tasks)
        {
            if (tasks.Count == 0)
            {
                return;
            }

            var e = HtmlEncoder.Default;
            html.Append("<h2 style=\"font-size:16px;margin:16px 0 8px\">").Append(e.Encode(title)).Append("</h2>");
            html.Append("<table style=\"border-collapse:collapse;width:100%\">");
            foreach (var task in tasks)
            {
                var color = task.Severity switch
                {
                    SeoTaskSeverity.Error => "#dc3545",
                    SeoTaskSeverity.Warning => "#fd7e14",
                    _ => "#6c757d",
                };

                html.Append("<tr><td style=\"padding:4px 8px 4px 0;border-bottom:1px solid #dee2e6;vertical-align:top;white-space:nowrap;color:")
                    .Append(color).Append("\">").Append(e.Encode(_texts.GetSeverityName(task.Severity))).Append("</td>")
                    .Append("<td style=\"padding:4px 8px 4px 0;border-bottom:1px solid #dee2e6\"><strong>").Append(e.Encode(_texts.GetName(task)))
                    .Append("</strong><br><a href=\"").Append(e.Encode(task.Url)).Append("\" style=\"color:#0d6efd;font-size:12px;word-break:break-all\">")
                    .Append(e.Encode(task.PageTitle ?? task.Url)).Append("</a></td>")
                    .Append("<td style=\"padding:4px 0;border-bottom:1px solid #dee2e6;text-align:right;white-space:nowrap;font-size:12px;color:#6c757d\">")
                    .Append(e.Encode(S["{0} impressions", task.Impressions.ToString("N0", CultureInfo.CurrentCulture)].Value)).Append("</td></tr>");
            }

            html.Append("</table>");
        }

        /// <summary>
        /// Přidá srovnání návštěvnosti a stránky s největším propadem.
        /// </summary>
        /// <param name="html">Výstup.</param>
        /// <param name="report">Souhrn.</param>
        private void AppendTraffic(StringBuilder html, SeoTaskReport report)
        {
            var e = HtmlEncoder.Default;
            if (report.TrafficFailed)
            {
                html.Append("<p style=\"color:#6c757d\">").Append(e.Encode(S["The search traffic could not be loaded from Search Console."].Value)).Append("</p>");
                return;
            }

            if (report.Traffic is not { } traffic)
            {
                return;
            }

            html.Append("<h2 style=\"font-size:16px;margin:16px 0 8px\">")
                .Append(e.Encode(S["Search traffic {0} – {1} compared with the previous {2} days",
                    traffic.StartDate.ToString("d", CultureInfo.CurrentCulture),
                    traffic.EndDate.ToString("d", CultureInfo.CurrentCulture),
                    traffic.Days].Value))
                .Append("</h2><p style=\"margin:0 0 8px\">")
                .Append(e.Encode(S["Clicks: {0} ({1}), impressions: {2} ({3}).",
                    traffic.Current.Clicks.ToString("N0", CultureInfo.CurrentCulture),
                    FormatChange(traffic.Current.Clicks, traffic.Previous.Clicks),
                    traffic.Current.Impressions.ToString("N0", CultureInfo.CurrentCulture),
                    FormatChange(traffic.Current.Impressions, traffic.Previous.Impressions)].Value))
                .Append("</p>");

            var declines = traffic.PageDeclines.Where(x => x.ClicksChange < 0).Take(DeclineCount).ToList();
            if (declines.Count == 0)
            {
                return;
            }

            html.Append("<p style=\"margin:8px 0 4px\">").Append(e.Encode(S["Pages with the largest drop in clicks:"].Value)).Append("</p><table style=\"border-collapse:collapse;width:100%\">");
            foreach (var row in declines)
            {
                var url = row.Keys.Count > 0 ? row.Keys[0] : string.Empty;
                html.Append("<tr><td style=\"padding:4px 8px 4px 0;border-bottom:1px solid #dee2e6;font-size:12px;word-break:break-all\"><a href=\"")
                    .Append(e.Encode(url)).Append("\" style=\"color:#0d6efd\">").Append(e.Encode(url)).Append("</a></td>")
                    .Append("<td style=\"padding:4px 0;border-bottom:1px solid #dee2e6;text-align:right;white-space:nowrap;color:#dc3545\">")
                    .Append(e.Encode(S["{0} clicks", row.ClicksChange.ToString("+0;-0;0", CultureInfo.CurrentCulture)].Value)).Append("</td></tr>");
            }

            html.Append("</table>");
        }

        /// <summary>
        /// Naformátuje změnu proti předchozímu období v procentech.
        /// </summary>
        /// <param name="current">Aktuální hodnota.</param>
        /// <param name="previous">Předchozí hodnota.</param>
        /// <returns>Např. <c>+12 %</c>; bez předchozí hodnoty <c>—</c>.</returns>
        private static string FormatChange(int current, int previous)
            => previous == 0
                ? "—"
                : ((current - previous) * 100.0 / previous).ToString("+0;-0;0", CultureInfo.CurrentCulture) + " %";

        /// <summary>
        /// Absolutní adresa stránky modulu v administraci, nebo <c>null</c> bez základní URL webu.
        /// </summary>
        /// <param name="baseUrl">Základní URL webu.</param>
        /// <param name="controller">Controller modulu.</param>
        /// <returns>Adresa.</returns>
        private string? BuildAdminUrl(string? baseUrl, string controller)
            => string.IsNullOrWhiteSpace(baseUrl)
                ? null
                : $"{baseUrl.TrimEnd('/')}/{_adminOptions.AdminUrlPrefix.Trim('/')}/PV.GoogleSearchConsoleModule/{controller}";

        /// <summary>
        /// Kultura textů e-mailu: výchozí kultura webu (modul Localization), jinak aktuální kultura.
        /// </summary>
        /// <returns>Kultura.</returns>
        private async Task<CultureInfo> GetCultureAsync()
        {
            try
            {
                if (_serviceProvider.GetService<ILocalizationService>() is { } localization
                    && await localization.GetDefaultCultureAsync() is { Length: > 0 } culture)
                {
                    return CultureInfo.GetCultureInfo(culture);
                }
            }
            catch (CultureNotFoundException)
            {
                // Neznámá kultura: použije se aktuální.
            }

            return CultureInfo.CurrentUICulture;
        }
    }

    /// <summary>
    /// Data týdenního souhrnu.
    /// </summary>
    internal sealed class SeoTaskReport
    {
        /// <summary>Název webu.</summary>
        public required string SiteName { get; init; }

        /// <summary>SEO skóre.</summary>
        public int? Score { get; init; }

        /// <summary>SEO skóre před týdnem.</summary>
        public int? PreviousScore { get; init; }

        /// <summary>Skóre auditu.</summary>
        public int? AuditScore { get; init; }

        /// <summary>Podíl stránek v indexu.</summary>
        public int? IndexedPercent { get; init; }

        /// <summary>Skóre rychlosti.</summary>
        public int? SpeedScore { get; init; }

        /// <summary>Poslední přepočet úkolů (UTC).</summary>
        public DateTime? LastRefreshUtc { get; init; }

        /// <summary>Počty úkolů.</summary>
        public required SeoTaskCounts Counts { get; init; }

        /// <summary>Počet otevřených úkolů.</summary>
        public int OpenCount => Counts.Open;

        /// <summary>Počet nových otevřených úkolů za období.</summary>
        public int NewCount { get; init; }

        /// <summary>Nové otevřené úkoly s největším dopadem.</summary>
        public required IReadOnlyList<SeoTask> NewTasks { get; init; }

        /// <summary>Otevřené úkoly s největším dopadem.</summary>
        public required IReadOnlyList<SeoTask> TopTasks { get; init; }

        /// <summary>Adresa seznamu úkolů v administraci, nebo <c>null</c>.</summary>
        public string? TasksUrl { get; init; }

        /// <summary>Srovnání návštěvnosti, nebo <c>null</c> (Search Console není nastavená).</summary>
        public SearchConsoleComparisonData? Traffic { get; set; }

        /// <summary>Zda načtení návštěvnosti selhalo.</summary>
        public bool TrafficFailed { get; set; }
    }
}
