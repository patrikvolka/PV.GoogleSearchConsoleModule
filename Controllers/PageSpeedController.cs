using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Modules;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.PageSpeed;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;
using PV.GoogleSearchConsoleModule.PageSpeed.Services;

namespace PV.GoogleSearchConsoleModule.Controllers
{
    /// <summary>
    /// Administrace měření rychlosti: přehled stránek s posledními výsledky, ruční měření a detail stránky.
    /// </summary>
    [Admin]
    [Authorize]
    [Feature(PageSpeedConstants.FeatureId)]
    public sealed class PageSpeedController : Controller
    {
        /// <summary>Kolik měření ukazuje historie v detailu.</summary>
        private const int HistorySize = 20;

        private readonly PageSpeedQueryService _queries;
        private readonly PageSpeedRunner _runner;
        private readonly PageSpeedLauncher _launcher;
        private readonly PageSpeedCoordinator _coordinator;
        private readonly PageSpeedApiKeyProtector _keyProtector;
        private readonly PageSpeedTexts _texts;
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
        /// <param name="queries">Čtení výsledků.</param>
        /// <param name="runner">Stav a plán měření.</param>
        /// <param name="launcher">Spuštění ručního měření.</param>
        /// <param name="coordinator">Průběh měření.</param>
        /// <param name="keyProtector">Zjištění, zda je uložený API klíč.</param>
        /// <param name="texts">Lokalizované texty.</param>
        /// <param name="siteService">Nastavení webu.</param>
        /// <param name="authorizationService">Ověření oprávnění.</param>
        /// <param name="notifier">Notifikace v administraci.</param>
        /// <param name="htmlLocalizer">Lokalizace notifikací.</param>
        public PageSpeedController(
            PageSpeedQueryService queries,
            PageSpeedRunner runner,
            PageSpeedLauncher launcher,
            PageSpeedCoordinator coordinator,
            PageSpeedApiKeyProtector keyProtector,
            PageSpeedTexts texts,
            ISiteService siteService,
            IAuthorizationService authorizationService,
            INotifier notifier,
            IHtmlLocalizer<PageSpeedController> htmlLocalizer)
        {
            _queries = queries;
            _runner = runner;
            _launcher = launcher;
            _coordinator = coordinator;
            _keyProtector = keyProtector;
            _texts = texts;
            _siteService = siteService;
            _authorizationService = authorizationService;
            _notifier = notifier;
            H = htmlLocalizer;
        }

        /// <summary>
        /// Přehled: měřené stránky s posledními výsledky pro mobil a počítač, stav posledního běhu a průběh měření.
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

            var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<PageSpeedSettings>();
            var rows = await _queries.GetOverviewAsync();
            var state = await _runner.LoadStateAsync();

            return View(new PageSpeedIndexViewModel
            {
                Rows = rows,
                State = state,
                HasApiKey = !string.IsNullOrEmpty(_keyProtector.Unprotect(settings.ApiKey)),
                ScheduleDays = settings.ScheduleDays,
                NextRunUtc = settings.ScheduleDays > 0 && state.LastRunUtc != null ? state.LastRunUtc.Value.AddDays(settings.ScheduleDays) : null,
                LiveStatus = _coordinator.Status,
                ErrorMessage = state.LastError != null ? _texts.GetErrorMessage(state.LastError) : null,
                CruxErrorMessage = state.CruxError != null ? _texts.GetCruxErrorMessage(state.CruxError) : null,
                CanManage = await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole),
            });
        }

        /// <summary>
        /// Detail stránky pro jedno zařízení: poslední výsledky laboratoře i skutečných návštěvníků, příležitosti
        /// ke zrychlení a historie. Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="url">Adresa stránky.</param>
        /// <param name="strategy">Zařízení.</param>
        /// <returns>View detailu (bez měření pro zvolené zařízení s prázdným stavem); <see cref="NotFoundResult"/>, když chybí adresa.</returns>
        [HttpGet]
        public async Task<IActionResult> Detail(string url, PageSpeedStrategy strategy = PageSpeedStrategy.Mobile)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(url))
            {
                return NotFound();
            }

            var history = await _queries.GetHistoryAsync(url, strategy, HistorySize);
            var latest = await _queries.GetLatestAsync(url, strategy);
            var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<PageSpeedSettings>();
            var state = await _runner.LoadStateAsync();
            var crux = await _runner.LoadCruxStoreAsync();
            var origin = PageSpeedCruxClient.GetOrigin(url);

            return View(new PageSpeedDetailViewModel
            {
                PageCrux = crux.Find(url, false, strategy),
                OriginCrux = origin != null ? crux.Find(origin, true, strategy) : null,
                CruxErrorMessage = state.CruxError != null ? _texts.GetCruxErrorMessage(state.CruxError) : null,
                HasApiKey = !string.IsNullOrEmpty(_keyProtector.Unprotect(settings.ApiKey)),
                Url = url,
                Label = history.Count > 0 ? history[0].Label : null,
                Strategy = strategy,
                Latest = latest.Latest,
                LastSuccessful = latest.LastSuccessful,
                History = history,
            });
        }

        /// <summary>
        /// Srovnání měřených stránek (šablon) pro jedno zařízení: skóre, metriky a příležitosti, které se opakují na více
        /// stránkách. Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="strategy">Zařízení.</param>
        /// <returns>View srovnání, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpGet]
        public async Task<IActionResult> Compare(PageSpeedStrategy strategy = PageSpeedStrategy.Mobile)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            var site = await _siteService.GetSiteSettingsAsync();
            var pages = PageSpeedPages.Parse(site.GetOrCreate<PageSpeedSettings>().Pages, site.BaseUrl, out _);

            var rows = new List<PageSpeedCompareRow>();
            foreach (var page in pages)
            {
                rows.Add(new PageSpeedCompareRow(page, (await _queries.GetLatestAsync(page.Url, strategy)).LastSuccessful));
            }

            var common = rows
                .Where(row => row.Measurement != null)
                .SelectMany(row => row.Measurement!.Opportunities.Select(o => (row.Page, Opportunity: o)))
                .GroupBy(x => x.Opportunity.Id, StringComparer.Ordinal)
                .Where(group => group.Count() >= 2)
                .Select(group => new PageSpeedCommonOpportunity(
                    group.First().Opportunity.Title,
                    group.Select(x => x.Page.Label ?? x.Page.Url).ToList(),
                    group.Max(x => x.Opportunity.SavingsMs)))
                .OrderByDescending(o => o.Pages.Count)
                .ThenByDescending(o => o.MaxSavingsMs)
                .ToList();

            return View(new PageSpeedCompareViewModel
            {
                Strategy = strategy,
                Rows = rows,
                CommonOpportunities = common,
            });
        }

        /// <summary>
        /// Průběh běžícího měření pro <c>pagespeed.js</c>. Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>JSON <c>{ running, done, total, currentUrl }</c>.</returns>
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
                done = status?.Done ?? 0,
                total = status?.Total ?? 0,
                currentUrl = status?.CurrentUrl,
            });
        }

        /// <summary>
        /// Spustí měření na pozadí. Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>Přesměrování na přehled.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Run()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            var site = await _siteService.GetSiteSettingsAsync();
            if (PageSpeedPages.Parse(site.GetOrCreate<PageSpeedSettings>().Pages, site.BaseUrl, out _).Count == 0)
            {
                await _notifier.WarningAsync(H["There is no page to measure. Enter the pages in the settings, or set the base URL of the website."]);
            }
            else if (_launcher.TryStart())
            {
                await _notifier.SuccessAsync(H["The measurement has started. One page takes about half a minute."]);
            }
            else
            {
                await _notifier.WarningAsync(H["A measurement is already running."]);
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Zastaví běžící měření (hotové výsledky zůstanou). Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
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
                await _notifier.InformationAsync(H["The measurement will stop after the current page."]);
            }

            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Model přehledu měření rychlosti.
    /// </summary>
    public class PageSpeedIndexViewModel
    {
        /// <summary>Měřené stránky s výsledky.</summary>
        public IReadOnlyList<PageSpeedOverviewRow> Rows { get; set; } = [];

        /// <summary>Stav posledního běhu.</summary>
        public PageSpeedState State { get; set; } = new();

        /// <summary>Zda je uložený API klíč.</summary>
        public bool HasApiKey { get; set; }

        /// <summary>Interval automatického měření (dny); 0 = jen ručně.</summary>
        public int ScheduleDays { get; set; }

        /// <summary>Kdy proběhne příští automatické měření (UTC), nebo <c>null</c>.</summary>
        public DateTime? NextRunUtc { get; set; }

        /// <summary>Průběh běžícího měření, nebo <c>null</c>.</summary>
        public PageSpeedLiveStatus? LiveStatus { get; set; }

        /// <summary>Hláška chyby, kvůli které se poslední běh zastavil, nebo <c>null</c>.</summary>
        public string? ErrorMessage { get; set; }

        /// <summary>Hláška chyby, kvůli které se při posledním běhu nenačetla historie Chrome UX Report, nebo <c>null</c>.</summary>
        public string? CruxErrorMessage { get; set; }

        /// <summary>Zda uživatel smí spouštět měření.</summary>
        public bool CanManage { get; set; }
    }

    /// <summary>
    /// Řádek srovnání stránek.
    /// </summary>
    /// <param name="Page">Stránka z nastavení.</param>
    /// <param name="Measurement">Poslední úspěšné měření pro zvolené zařízení, nebo <c>null</c>.</param>
    public sealed record PageSpeedCompareRow(PageSpeedPage Page, PageSpeedMeasurement? Measurement);

    /// <summary>
    /// Příležitost ke zrychlení, která se opakuje na více stránkách (obvykle společná část šablony nebo webu).
    /// </summary>
    /// <param name="Title">Název doporučení (od Googlu).</param>
    /// <param name="Pages">Názvy stránek, kterých se týká.</param>
    /// <param name="MaxSavingsMs">Největší odhadovaná úspora na jedné stránce (ms).</param>
    public sealed record PageSpeedCommonOpportunity(string Title, IReadOnlyList<string> Pages, double MaxSavingsMs);

    /// <summary>
    /// Model srovnání stránek.
    /// </summary>
    public class PageSpeedCompareViewModel
    {
        /// <summary>Zařízení.</summary>
        public PageSpeedStrategy Strategy { get; set; }

        /// <summary>Stránky v pořadí nastavení.</summary>
        public IReadOnlyList<PageSpeedCompareRow> Rows { get; set; } = [];

        /// <summary>Příležitosti společné aspoň dvěma stránkám, od nejčastější.</summary>
        public IReadOnlyList<PageSpeedCommonOpportunity> CommonOpportunities { get; set; } = [];
    }

    /// <summary>
    /// Model detailu měřené stránky.
    /// </summary>
    public class PageSpeedDetailViewModel
    {
        /// <summary>Adresa stránky.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Název stránky z posledního měření, nebo <c>null</c>.</summary>
        public string? Label { get; set; }

        /// <summary>Zařízení.</summary>
        public PageSpeedStrategy Strategy { get; set; }

        /// <summary>Poslední měření (i neúspěšné).</summary>
        public PageSpeedMeasurement? Latest { get; set; }

        /// <summary>Poslední úspěšné měření.</summary>
        public PageSpeedMeasurement? LastSuccessful { get; set; }

        /// <summary>Historie od nejnovějšího.</summary>
        public IReadOnlyList<PageSpeedMeasurement> History { get; set; } = [];

        /// <summary>Historie Chrome UX Report stránky, nebo <c>null</c>.</summary>
        public PageSpeedCruxHistory? PageCrux { get; set; }

        /// <summary>Historie Chrome UX Report celého webu, nebo <c>null</c>.</summary>
        public PageSpeedCruxHistory? OriginCrux { get; set; }

        /// <summary>Hláška chyby, kvůli které se historie při posledním běhu nenačetla, nebo <c>null</c>.</summary>
        public string? CruxErrorMessage { get; set; }

        /// <summary>Zda je uložený API klíč (bez něj se historie nenačítá).</summary>
        public bool HasApiKey { get; set; }
    }
}
