using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Modules;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Audit;
using PV.GoogleSearchConsoleModule.Audit.Models;
using PV.GoogleSearchConsoleModule.Audit.Services;

namespace PV.GoogleSearchConsoleModule.Controllers
{
    /// <summary>
    /// Administrace SEO auditu: přehled běhů, spuštění a zrušení, průběh a výsledky stránek běhu.
    /// </summary>
    [Admin]
    [Authorize]
    [Feature(AuditConstants.FeatureId)]
    public sealed class AuditController : Controller
    {
        /// <summary>Počet běhů v přehledu.</summary>
        private const int RunsShown = 20;

        /// <summary>Počet výsledků na stránku detailu běhu.</summary>
        private const int PageSize = 50;

        private readonly SeoAuditQueryService _queries;
        private readonly SeoAuditAnalysisService _analysis;
        private readonly SeoAuditCsvExporter _exporter;
        private readonly SeoAuditLauncher _launcher;
        private readonly SeoAuditCoordinator _coordinator;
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
        /// <param name="queries">Čtení běhů a výsledků.</param>
        /// <param name="analysis">Vyhodnocení pravidel.</param>
        /// <param name="exporter">Export nálezů do CSV.</param>
        /// <param name="launcher">Spuštění auditu.</param>
        /// <param name="coordinator">Stav běžícího auditu.</param>
        /// <param name="siteService">Nastavení webu (nastavení auditu).</param>
        /// <param name="authorizationService">Ověření oprávnění.</param>
        /// <param name="notifier">Notifikace v administraci.</param>
        /// <param name="htmlLocalizer">Lokalizace notifikací.</param>
        public AuditController(
            SeoAuditQueryService queries,
            SeoAuditAnalysisService analysis,
            SeoAuditCsvExporter exporter,
            SeoAuditLauncher launcher,
            SeoAuditCoordinator coordinator,
            ISiteService siteService,
            IAuthorizationService authorizationService,
            INotifier notifier,
            IHtmlLocalizer<AuditController> htmlLocalizer)
        {
            _queries = queries;
            _analysis = analysis;
            _exporter = exporter;
            _launcher = launcher;
            _coordinator = coordinator;
            _siteService = siteService;
            _authorizationService = authorizationService;
            _notifier = notifier;
            H = htmlLocalizer;
        }

        /// <summary>
        /// Přehled auditu: nastavení, průběh běžícího auditu a poslední běhy.
        /// Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>View přehledu, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            await _queries.MarkInterruptedRunsAsync();

            var site = await _siteService.GetSiteSettingsAsync();
            var settings = site.GetOrCreate<SeoAuditSettings>();

            return View(new SeoAuditIndexViewModel
            {
                Settings = settings,
                StartUri = SeoAuditRunner.ResolveStartUri(settings, site.BaseUrl),
                Live = _coordinator.Status,
                Runs = await _queries.GetRunsAsync(RunsShown),
                CanManage = await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole),
            });
        }

        /// <summary>
        /// Výsledky jednoho běhu: záložka nálezů (souhrn pravidel) nebo adres (výsledky stránek s filtrem).
        /// Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <param name="tab"><c>issues</c> = nálezy, <c>pages</c> = adresy; výchozí nálezy u vyhodnoceného běhu.</param>
        /// <param name="filter">Filtr stavu.</param>
        /// <param name="q">Hledaný text v adrese.</param>
        /// <param name="p">Číslo stránky výsledků (od 1).</param>
        /// <returns>View detailu běhu; <see cref="NotFoundResult"/> pro neznámý běh.</returns>
        [HttpGet]
        public async Task<IActionResult> Run(string runId, string? tab = null, SeoAuditPageFilter filter = SeoAuditPageFilter.All, string? q = null, int p = 1)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(runId) || await _queries.GetRunAsync(runId) is not { } run)
            {
                return NotFound();
            }

            var showPages = tab == SeoAuditRunViewModel.PagesTab || (tab != SeoAuditRunViewModel.IssuesTab && run.AnalyzedUtc == null);
            var pageNumber = Math.Max(1, p);
            var (items, total) = showPages
                ? await _queries.GetPagesAsync(runId, filter, q, (pageNumber - 1) * PageSize, PageSize)
                : ([], 0);

            return View(new SeoAuditRunViewModel
            {
                Run = run,
                Previous = run.AnalyzedUtc != null ? await _queries.GetPreviousAnalyzedRunAsync(run) : null,
                Tab = showPages ? SeoAuditRunViewModel.PagesTab : SeoAuditRunViewModel.IssuesTab,
                Pages = items,
                Total = total,
                Filter = filter,
                Search = q,
                PageNumber = pageNumber,
                PageSize = PageSize,
                IsLive = _coordinator.Status?.RunId == run.RunId,
                CanManage = await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole),
            });
        }

        /// <summary>
        /// Stránky běhu s nálezem jednoho pravidla. Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <param name="rule">Identifikátor pravidla.</param>
        /// <param name="q">Hledaný text v adrese.</param>
        /// <param name="p">Číslo stránky výsledků (od 1).</param>
        /// <returns>View nálezů pravidla; <see cref="NotFoundResult"/> pro neznámý běh nebo pravidlo.</returns>
        [HttpGet]
        public async Task<IActionResult> Issue(string runId, string rule, string? q = null, int p = 1)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(runId) || SeoAuditRules.Find(rule) is not { } auditRule
                || await _queries.GetRunAsync(runId) is not { } run)
            {
                return NotFound();
            }

            var pageNumber = Math.Max(1, p);
            var (items, total) = await _queries.GetIssuePagesAsync(runId, auditRule.Id, q, (pageNumber - 1) * PageSize, PageSize);

            return View(new SeoAuditIssueViewModel
            {
                Run = run,
                Rule = auditRule,
                Pages = items,
                Total = total,
                Search = q,
                PageNumber = pageNumber,
                PageSize = PageSize,
            });
        }

        /// <summary>
        /// Detail jedné adresy běhu: stav, údaje stránky a nálezy. Vyžaduje oprávnění
        /// <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <param name="url">Adresa.</param>
        /// <returns>View detailu; <see cref="NotFoundResult"/> pro neznámý běh nebo adresu.</returns>
        [HttpGet]
        public async Task<IActionResult> Detail(string runId, string url)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(runId) || string.IsNullOrWhiteSpace(url)
                || await _queries.GetRunAsync(runId) is not { } run
                || await _queries.GetPageAsync(runId, url) is not { } page)
            {
                return NotFound();
            }

            return View(new SeoAuditDetailViewModel { Run = run, Page = page });
        }

        /// <summary>
        /// Stáhne nálezy běhu jako CSV (středník, UTF-8 s BOM). Vyžaduje oprávnění
        /// <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <param name="rule">Jen nálezy pravidla; prázdné = všechny.</param>
        /// <returns>Soubor CSV; <see cref="NotFoundResult"/> pro neznámý běh nebo pravidlo.</returns>
        [HttpGet]
        public async Task<IActionResult> Export(string runId, string? rule = null)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            var ruleId = string.IsNullOrEmpty(rule) ? null : SeoAuditRules.Find(rule)?.Id;
            if (string.IsNullOrWhiteSpace(runId) || (rule != null && rule.Length > 0 && ruleId == null)
                || await _queries.GetRunAsync(runId) is not { } run)
            {
                return NotFound();
            }

            var content = await _exporter.ExportAsync(run.RunId, ruleId);
            var name = $"seo-audit-{run.StartedUtc.ToLocalTime():yyyyMMdd-HHmm}{(ruleId != null ? "-" + ruleId : string.Empty)}.csv";
            return File(content, "text/csv; charset=utf-8", name);
        }

        /// <summary>
        /// Znovu vyhodnotí pravidla nad uloženými výsledky běhu (např. běhu z doby před vyhodnocováním, nebo po
        /// aktualizaci modulu). Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <returns>Přesměrování na nálezy běhu.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Analyze(string runId)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(runId) || await _queries.GetRunAsync(runId) is not { } run)
            {
                return NotFound();
            }

            if (run.Status == SeoAuditRunStatus.Running || _coordinator.Status?.RunId == run.RunId)
            {
                await _notifier.WarningAsync(H["The audit is still running. The results will be evaluated when it finishes."]);
                return RedirectToAction(nameof(Run), new { runId });
            }

            await _analysis.AnalyzeAsync(run, HttpContext.RequestAborted);
            await _notifier.SuccessAsync(H["The results were evaluated."]);
            return RedirectToAction(nameof(Run), new { runId, tab = SeoAuditRunViewModel.IssuesTab });
        }

        /// <summary>
        /// Spustí audit. Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>Přesměrování na přehled.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Start()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            if (_launcher.TryStart(SeoAuditTrigger.Manual, User.Identity?.Name))
            {
                await _notifier.SuccessAsync(H["The SEO audit has started. It runs in the background, you can leave this page."]);
            }
            else
            {
                await _notifier.WarningAsync(H["An SEO audit is already running."]);
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Zruší běžící audit. Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>Přesměrování na přehled.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            if (_coordinator.Cancel())
            {
                await _notifier.InformationAsync(H["The SEO audit will stop after the current page."]);
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Průběh běžícího auditu jako JSON pro <c>audit.js</c>. Vyžaduje oprávnění
        /// <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>JSON <c>{ running, processed, queued, currentUrl }</c>.</returns>
        [HttpGet]
        public async Task<IActionResult> Progress()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            var status = _coordinator.Status;
            return Json(new
            {
                running = status != null,
                processed = status?.Processed ?? 0,
                queued = status?.Queued ?? 0,
                currentUrl = status?.CurrentUrl,
            });
        }
    }

    /// <summary>
    /// Model přehledu SEO auditu.
    /// </summary>
    public sealed class SeoAuditIndexViewModel
    {
        /// <summary>Nastavení auditu.</summary>
        public SeoAuditSettings Settings { get; set; } = new();

        /// <summary>Úvodní adresa; <c>null</c> = není nastavená (ani základní URL webu).</summary>
        public Uri? StartUri { get; set; }

        /// <summary>Průběh běžícího auditu; <c>null</c>, když žádný neběží.</summary>
        public SeoAuditLiveStatus? Live { get; set; }

        /// <summary>Poslední běhy.</summary>
        public IReadOnlyList<SeoAuditRun> Runs { get; set; } = [];

        /// <summary>Zda uživatel smí audit spouštět a měnit nastavení.</summary>
        public bool CanManage { get; set; }
    }

    /// <summary>
    /// Model detailu běhu SEO auditu.
    /// </summary>
    public sealed class SeoAuditRunViewModel
    {
        /// <summary>Hodnota parametru <c>tab</c> pro záložku nálezů.</summary>
        public const string IssuesTab = "issues";

        /// <summary>Hodnota parametru <c>tab</c> pro záložku adres.</summary>
        public const string PagesTab = "pages";

        /// <summary>Běh.</summary>
        public SeoAuditRun Run { get; set; } = new();

        /// <summary>Předchozí vyhodnocený běh pro srovnání; <c>null</c> = žádný.</summary>
        public SeoAuditRun? Previous { get; set; }

        /// <summary>Aktivní záložka (<see cref="IssuesTab"/> nebo <see cref="PagesTab"/>).</summary>
        public string Tab { get; set; } = IssuesTab;

        /// <summary>Zda uživatel smí spustit nové vyhodnocení.</summary>
        public bool CanManage { get; set; }

        /// <summary>Výsledky aktuální stránky.</summary>
        public IReadOnlyList<SeoAuditPage> Pages { get; set; } = [];

        /// <summary>Celkový počet výsledků odpovídajících filtru.</summary>
        public int Total { get; set; }

        /// <summary>Filtr stavu.</summary>
        public SeoAuditPageFilter Filter { get; set; }

        /// <summary>Hledaný text v adrese.</summary>
        public string? Search { get; set; }

        /// <summary>Číslo stránky výsledků (od 1).</summary>
        public int PageNumber { get; set; }

        /// <summary>Počet výsledků na stránku.</summary>
        public int PageSize { get; set; }

        /// <summary>Zda běh právě probíhá (výsledky přibývají).</summary>
        public bool IsLive { get; set; }

        /// <summary>Počet stránek výsledků.</summary>
        public int PageCount => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
    }

    /// <summary>
    /// Model výpisu stránek s nálezem jednoho pravidla.
    /// </summary>
    public sealed class SeoAuditIssueViewModel
    {
        /// <summary>Běh.</summary>
        public SeoAuditRun Run { get; set; } = new();

        /// <summary>Pravidlo.</summary>
        public SeoAuditRule Rule { get; set; } = SeoAuditRules.All[0];

        /// <summary>Stránky s nálezem (aktuální stránka výpisu).</summary>
        public IReadOnlyList<SeoAuditPage> Pages { get; set; } = [];

        /// <summary>Celkový počet stránek s nálezem.</summary>
        public int Total { get; set; }

        /// <summary>Hledaný text v adrese.</summary>
        public string? Search { get; set; }

        /// <summary>Číslo stránky výpisu (od 1).</summary>
        public int PageNumber { get; set; }

        /// <summary>Počet stránek na stránku výpisu.</summary>
        public int PageSize { get; set; }

        /// <summary>Počet stránek výpisu.</summary>
        public int PageCount => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
    }

    /// <summary>
    /// Model detailu jedné adresy běhu.
    /// </summary>
    public sealed class SeoAuditDetailViewModel
    {
        /// <summary>Běh.</summary>
        public SeoAuditRun Run { get; set; } = new();

        /// <summary>Výsledek adresy.</summary>
        public SeoAuditPage Page { get; set; } = new();
    }
}