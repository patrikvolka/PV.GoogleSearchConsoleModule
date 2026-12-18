using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Admin;
using OrchardCore.Email;
using OrchardCore.Entities;
using OrchardCore.Settings;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Modules;
using PV.GoogleSearchConsoleModule.Audit.Services;
using PV.GoogleSearchConsoleModule.Indexing.Services;
using PV.GoogleSearchConsoleModule.PageSpeed.Services;
using PV.GoogleSearchConsoleModule.SeoTasks;
using PV.GoogleSearchConsoleModule.SeoTasks.Models;
using PV.GoogleSearchConsoleModule.SeoTasks.Services;

namespace PV.GoogleSearchConsoleModule.Controllers
{
    /// <summary>
    /// Administrace SEO úkolů: souhrnné SEO skóre, seznam úkolů s filtry, přepočet, změna stavu úkolu, export do CSV
    /// a ruční odeslání týdenního souhrnu.
    /// </summary>
    [Admin]
    [Authorize]
    [Feature(SeoTasksConstants.FeatureId)]
    public sealed class SeoTasksController : Controller
    {
        /// <summary>Počet úkolů na stránku seznamu.</summary>
        private const int PageSize = 50;

        /// <summary>Jak dlouho ruční přepočet čeká na přepočet, který už běží.</summary>
        private static readonly TimeSpan RefreshWait = TimeSpan.FromSeconds(30);

        private readonly SeoTaskService _service;
        private readonly SeoTaskCsvExporter _exporter;
        private readonly SeoTaskReportService _report;
        private readonly ISiteService _siteService;
        private readonly IAuthorizationService _authorizationService;
        private readonly INotifier _notifier;

        /// <summary>
        /// Lokalizace notifikací.
        /// </summary>
        internal readonly IHtmlLocalizer H;

        /// <summary>
        /// Vytvoří instanci controlleru.
        /// </summary>
        /// <param name="service">SEO úkoly.</param>
        /// <param name="exporter">Export úkolů do CSV.</param>
        /// <param name="report">Týdenní souhrn e-mailem.</param>
        /// <param name="siteService">Nastavení webu (příjemci souhrnu).</param>
        /// <param name="authorizationService">Ověření oprávnění.</param>
        /// <param name="notifier">Notifikace v administraci.</param>
        /// <param name="htmlLocalizer">Lokalizace notifikací.</param>
        public SeoTasksController(
            SeoTaskService service,
            SeoTaskCsvExporter exporter,
            SeoTaskReportService report,
            ISiteService siteService,
            IAuthorizationService authorizationService,
            INotifier notifier,
            IHtmlLocalizer<SeoTasksController> htmlLocalizer)
        {
            _service = service;
            _exporter = exporter;
            _report = report;
            _siteService = siteService;
            _authorizationService = authorizationService;
            _notifier = notifier;
            H = htmlLocalizer;
        }

        /// <summary>
        /// Souhrn: SEO skóre a jeho složky, počty a seznam úkolů. Vyžaduje oprávnění
        /// <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="status">Stav: <c>open</c> (výchozí), <c>resolved</c>, <c>ignored</c>, <c>all</c>.</param>
        /// <param name="source">Zdroj, nebo <c>null</c> = všechny.</param>
        /// <param name="severity">Závažnost, nebo <c>null</c> = všechny.</param>
        /// <param name="q">Hledaný text v adrese nebo názvu stránky.</param>
        /// <param name="p">Číslo stránky seznamu (od 1).</param>
        /// <returns>View souhrnu, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpGet]
        public async Task<IActionResult> Index(string? status = null, SeoTaskSource? source = null, SeoTaskSeverity? severity = null, string? q = null, int p = 1)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            var filter = CreateFilter(status, source, severity, q);

            var (items, total) = await _service.GetTasksAsync(filter, (Math.Max(1, p) - 1) * PageSize, PageSize);

            var services = HttpContext.RequestServices;
            var available = new HashSet<SeoTaskSource>();
            if (services.GetService<SeoAuditQueryService>() != null)
            {
                available.Add(SeoTaskSource.Audit);
            }

            if (services.GetService<IndexingQueryService>() != null)
            {
                available.Add(SeoTaskSource.Indexing);
            }

            if (services.GetService<PageSpeedQueryService>() != null)
            {
                available.Add(SeoTaskSource.PageSpeed);
            }

            return View(new SeoTasksIndexViewModel
            {
                State = await _service.LoadStateAsync(),
                Counts = await _service.GetCountsAsync(),
                Tasks = items,
                Total = total,
                Page = Math.Max(1, p),
                PageSize = PageSize,
                Status = FormatStatus(filter.Status),
                Source = filter.Source,
                Severity = filter.Severity,
                Search = filter.Search,
                AvailableSources = available,
                CanManage = await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole),
                WeeklyEmailEnabled = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<SeoTaskSettings>().WeeklyEmailEnabled,
                EmailAvailable = services.GetService<IEmailService>() != null,
            });
        }

        /// <summary>
        /// Export úkolů podle filtru do CSV. Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="status">Stav: <c>open</c> (výchozí), <c>resolved</c>, <c>ignored</c>, <c>all</c>.</param>
        /// <param name="source">Zdroj, nebo <c>null</c> = všechny.</param>
        /// <param name="severity">Závažnost, nebo <c>null</c> = všechny.</param>
        /// <param name="q">Hledaný text v adrese nebo názvu stránky.</param>
        /// <returns>Soubor CSV.</returns>
        [HttpGet]
        public async Task<IActionResult> Export(string? status = null, SeoTaskSource? source = null, SeoTaskSeverity? severity = null, string? q = null)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            var filter = CreateFilter(status, source, severity, q);
            var content = await _exporter.ExportAsync(filter);
            return File(content, "text/csv; charset=utf-8", $"seo-tasks-{FormatStatus(filter.Status)}-{DateTime.Now:yyyyMMdd-HHmm}.csv");
        }

        /// <summary>
        /// Hned odešle týdenní souhrn příjemcům z nastavení (i když je automatické odesílání vypnuté). Vyžaduje
        /// oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>Přesměrování na souhrn.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendReport()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            switch (await _report.SendAsync(RefreshWait))
            {
                case SeoTaskReportSendResult.Sent:
                    await _notifier.SuccessAsync(H["The SEO summary has been sent."]);
                    break;
                case SeoTaskReportSendResult.NoRecipients:
                    await _notifier.WarningAsync(H["Enter the recipients of the summary in the module settings first."]);
                    break;
                case SeoTaskReportSendResult.EmailUnavailable:
                    await _notifier.WarningAsync(H["The Email feature of OrchardCore is not enabled."]);
                    break;
                case SeoTaskReportSendResult.Busy:
                    await _notifier.WarningAsync(H["The SEO tasks are being recalculated right now. Try again in a moment."]);
                    break;
                default:
                    var state = await _service.LoadStateAsync();
                    await _notifier.ErrorAsync(H["The SEO summary could not be sent: {0}", state.LastEmailError ?? string.Empty]);
                    break;
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Sestaví filtr seznamu z parametrů adresy (neznámé hodnoty výčtů se ignorují).
        /// </summary>
        /// <param name="status">Stav.</param>
        /// <param name="source">Zdroj.</param>
        /// <param name="severity">Závažnost.</param>
        /// <param name="q">Hledaný text.</param>
        /// <returns>Filtr.</returns>
        private static SeoTaskFilter CreateFilter(string? status, SeoTaskSource? source, SeoTaskSeverity? severity, string? q)
            => new(
                ParseStatus(status),
                source is { } s && Enum.IsDefined(s) ? s : null,
                severity is { } v && Enum.IsDefined(v) ? v : null,
                string.IsNullOrWhiteSpace(q) ? null : q.Trim());

        /// <summary>
        /// Přepočítá úkoly a skóre. Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>Přesměrování na souhrn.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Refresh()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            var result = await _service.RefreshAsync(RefreshWait);
            if (result == null)
            {
                await _notifier.WarningAsync(H["The SEO tasks are being recalculated right now. Try again in a moment."]);
            }
            else
            {
                await _notifier.SuccessAsync(H["The SEO tasks have been recalculated: {0} new, {1} reopened, {2} resolved.", result.Created, result.Reopened, result.Resolved]);
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Změní stav úkolu (vyřešit, ignorovat, znovu otevřít). Vyžaduje oprávnění
        /// <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="id">Id úkolu.</param>
        /// <param name="newStatus">Nový stav.</param>
        /// <param name="status">Filtr stavu seznamu (pro návrat).</param>
        /// <param name="source">Filtr zdroje (pro návrat).</param>
        /// <param name="severity">Filtr závažnosti (pro návrat).</param>
        /// <param name="q">Hledaný text (pro návrat).</param>
        /// <param name="p">Stránka seznamu (pro návrat).</param>
        /// <returns>Přesměrování na seznam se stejným filtrem.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(long id, SeoTaskStatus newStatus, string? status, SeoTaskSource? source, SeoTaskSeverity? severity, string? q, int p = 1)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            if (!Enum.IsDefined(newStatus) || !await _service.SetStatusAsync(id, newStatus, User.Identity?.Name))
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Index), new { status, source, severity, q, p });
        }

        /// <summary>
        /// Převede hodnotu filtru stavu z adresy.
        /// </summary>
        /// <param name="status">Hodnota z adresy.</param>
        /// <returns>Stav, nebo <c>null</c> = všechny.</returns>
        private static SeoTaskStatus? ParseStatus(string? status) => status?.ToLowerInvariant() switch
        {
            "resolved" => SeoTaskStatus.Resolved,
            "ignored" => SeoTaskStatus.Ignored,
            "all" => null,
            _ => SeoTaskStatus.Open,
        };

        /// <summary>
        /// Převede filtr stavu na hodnotu do adresy.
        /// </summary>
        /// <param name="status">Stav, nebo <c>null</c>.</param>
        /// <returns>Hodnota do adresy.</returns>
        private static string FormatStatus(SeoTaskStatus? status) => status switch
        {
            SeoTaskStatus.Resolved => "resolved",
            SeoTaskStatus.Ignored => "ignored",
            null => "all",
            _ => "open",
        };
    }

    /// <summary>
    /// Model souhrnu SEO úkolů.
    /// </summary>
    public class SeoTasksIndexViewModel
    {
        /// <summary>Stav (skóre, poslední přepočet).</summary>
        public SeoTaskState State { get; set; } = new();

        /// <summary>Počty úkolů.</summary>
        public SeoTaskCounts Counts { get; set; } = new(new Dictionary<SeoTaskSeverity, int>(), new Dictionary<SeoTaskSource, int>(), 0, 0);

        /// <summary>Úkoly na aktuální stránce seznamu.</summary>
        public IReadOnlyList<SeoTask> Tasks { get; set; } = [];

        /// <summary>Počet úkolů odpovídajících filtru.</summary>
        public int Total { get; set; }

        /// <summary>Aktuální stránka seznamu (od 1).</summary>
        public int Page { get; set; } = 1;

        /// <summary>Počet úkolů na stránku.</summary>
        public int PageSize { get; set; }

        /// <summary>Filtr stavu (<c>open</c>, <c>resolved</c>, <c>ignored</c>, <c>all</c>).</summary>
        public string Status { get; set; } = "open";

        /// <summary>Filtr zdroje.</summary>
        public SeoTaskSource? Source { get; set; }

        /// <summary>Filtr závažnosti.</summary>
        public SeoTaskSeverity? Severity { get; set; }

        /// <summary>Hledaný text.</summary>
        public string? Search { get; set; }

        /// <summary>Zdroje se zapnutou feature (odkazy na detail a nápověda k chybějícím zdrojům).</summary>
        public IReadOnlySet<SeoTaskSource> AvailableSources { get; set; } = new HashSet<SeoTaskSource>();

        /// <summary>Zda uživatel smí přepočítat úkoly a měnit jejich stav.</summary>
        public bool CanManage { get; set; }

        /// <summary>Zda je v nastavení zapnutý týdenní e-mail.</summary>
        public bool WeeklyEmailEnabled { get; set; }

        /// <summary>Zda je zapnutý modul OrchardCore Email.</summary>
        public bool EmailAvailable { get; set; }
    }
}
