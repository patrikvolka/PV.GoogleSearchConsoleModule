using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Modules;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Indexing;
using PV.GoogleSearchConsoleModule.Indexing.Models;
using PV.GoogleSearchConsoleModule.Indexing.Services;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Controllers
{
    /// <summary>
    /// Administrace kontroly indexace: přehled sledovaných stránek, stav kvóty a ruční spuštění kontrol.
    /// </summary>
    [Admin]
    [Authorize]
    [Feature(IndexingConstants.FeatureId)]
    public sealed class IndexingController : Controller
    {
        /// <summary>Počet stránek na stránku přehledu.</summary>
        private const int PageSize = 50;

        private readonly IndexingQueryService _queries;
        private readonly IndexingInspector _inspector;
        private readonly IndexingTexts _texts;
        private readonly IndexingCoordinator _coordinator;
        private readonly IndexingSitemapService _sitemaps;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly ISiteService _siteService;
        private readonly IAuthorizationService _authorizationService;
        private readonly INotifier _notifier;
        private readonly IClock _clock;

        /// <summary>
        /// Lokalizace notifikací.
        /// </summary>
        internal readonly IHtmlLocalizer H;

        /// <summary>
        /// Vytvoří instanci controlleru.
        /// </summary>
        /// <param name="queries">Čtení sledovaných stránek.</param>
        /// <param name="inspector">Synchronizace a kontroly.</param>
        /// <param name="texts">Lokalizované texty indexace.</param>
        /// <param name="coordinator">Zámek kontrol (zda právě probíhají).</param>
        /// <param name="sitemaps">Kontrola a odeslání sitemap.</param>
        /// <param name="settingsService">Nastavení modulu (konfigurace).</param>
        /// <param name="siteService">Nastavení webu (nastavení indexace).</param>
        /// <param name="authorizationService">Ověření oprávnění.</param>
        /// <param name="notifier">Notifikace v administraci.</param>
        /// <param name="clock">Hodiny.</param>
        /// <param name="htmlLocalizer">Lokalizace notifikací.</param>
        public IndexingController(
            IndexingQueryService queries,
            IndexingInspector inspector,
            IndexingTexts texts,
            IndexingCoordinator coordinator,
            IndexingSitemapService sitemaps,
            IGoogleSearchConsoleSettingsService settingsService,
            ISiteService siteService,
            IAuthorizationService authorizationService,
            INotifier notifier,
            IClock clock,
            IHtmlLocalizer<IndexingController> htmlLocalizer)
        {
            _queries = queries;
            _inspector = inspector;
            _texts = texts;
            _coordinator = coordinator;
            _sitemaps = sitemaps;
            _settingsService = settingsService;
            _siteService = siteService;
            _authorizationService = authorizationService;
            _notifier = notifier;
            _clock = clock;
            H = htmlLocalizer;
        }

        /// <summary>
        /// Přehled: počty stránek podle stavu, čerpání kvóty, poslední chyba a seznam sledovaných stránek.
        /// Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="filter">Filtr stavu.</param>
        /// <param name="q">Hledaný text v adrese nebo názvu.</param>
        /// <param name="reason">Stav pokrytí podle Googlu (anglicky, jak ho vrací API).</param>
        /// <param name="p">Číslo stránky přehledu (od 1).</param>
        /// <returns>View přehledu, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpGet]
        public async Task<IActionResult> Index(IndexingPageFilter filter = IndexingPageFilter.All, string? q = null, string? reason = null, int p = 1)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            var now = _clock.UtcNow;
            var state = await _inspector.LoadStateAsync();
            IndexingQuota.Refresh(state, now);
            var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<IndexingSettings>();
            var pageNumber = Math.Max(1, p);
            reason = string.IsNullOrWhiteSpace(reason) ? null : reason;
            var (items, total) = await _queries.GetPagesAsync(filter, q, reason, (pageNumber - 1) * PageSize, PageSize);

            return View(new IndexingIndexViewModel
            {
                IsConfigured = await _settingsService.IsConfiguredAsync(),
                Settings = settings,
                State = state,
                QuotaLimit = IndexingQuota.ClampLimit(settings.DailyLimit),
                QuotaRemaining = IndexingQuota.GetRemaining(state, settings.DailyLimit, now),
                QuotaResetUtc = IndexingQuota.GetNextReset(now),
                ErrorMessage = state.LastError != null ? _texts.GetErrorMessage(state.LastError) : null,
                Summary = await _queries.GetSummaryAsync(),
                Reasons = await _queries.GetReasonsAsync(),
                Pages = items,
                Total = total,
                Filter = filter,
                Search = q,
                Reason = reason,
                PageNumber = pageNumber,
                PageSize = PageSize,
                IsBusy = _coordinator.IsBusy,
                CanManage = await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole),
            });
        }

        /// <summary>
        /// Detail sledované stránky: celý výsledek poslední kontroly (stav, canonical Googlu a stránky, procházení,
        /// sitemapy, odkazující adresy, rozšířené výsledky). Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="contentItemId">Id položky obsahu.</param>
        /// <returns>View detailu; <see cref="NotFoundResult"/>, když se stránka nesleduje.</returns>
        [HttpGet]
        public async Task<IActionResult> Detail(string contentItemId)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(contentItemId) || await _queries.GetPageAsync(contentItemId) is not { } page)
            {
                return NotFound();
            }

            var now = _clock.UtcNow;
            var state = await _inspector.LoadStateAsync();
            IndexingQuota.Refresh(state, now);
            var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<IndexingSettings>();

            return View(new IndexingDetailViewModel
            {
                Page = page,
                CanInspect = await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole)
                    && await _settingsService.IsConfiguredAsync()
                    && IndexingQuota.GetRemaining(state, settings.DailyLimit, now) > 0,
            });
        }

        /// <summary>
        /// Synchronizuje sledované stránky a hned zkontroluje až <see cref="IndexingInspector.ManualBatchSize"/> stránek.
        /// Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>Přesměrování na přehled.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RunNow()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            var result = await _inspector.RunNowAsync(HttpContext.RequestAborted);
            await NotifyAsync(result);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Synchronizuje sledované stránky s publikovaným obsahem (bez kontrol).
        /// Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>Přesměrování na přehled.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sync()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            var result = await _inspector.SyncNowAsync(HttpContext.RequestAborted);
            if (result == null)
            {
                await _notifier.WarningAsync(H["Another inspection is running. Try again in a moment."]);
            }
            else if (!result.Succeeded)
            {
                await _notifier.ErrorAsync(H["{0}", _texts.GetErrorMessage(IndexingState.BaseUrlMissingError)]);
            }
            else
            {
                await _notifier.SuccessAsync(H["Pages synchronized: {0} added, {1} updated, {2} removed.", result.Added, result.Updated, result.Removed]);
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Hned zkontroluje jednu sledovanou stránku. Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="contentItemId">Id položky obsahu.</param>
        /// <param name="filter">Filtr přehledu (pro návrat).</param>
        /// <param name="q">Hledaný text přehledu (pro návrat).</param>
        /// <param name="reason">Filtr důvodu přehledu (pro návrat).</param>
        /// <param name="p">Stránka přehledu (pro návrat).</param>
        /// <param name="toDetail">Vrátit se na detail stránky místo přehledu.</param>
        /// <returns>Přesměrování na přehled nebo detail.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Inspect(string contentItemId, IndexingPageFilter filter = IndexingPageFilter.All, string? q = null, string? reason = null, int p = 1, bool toDetail = false)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(contentItemId))
            {
                return NotFound();
            }

            var result = await _inspector.InspectPageAsync(contentItemId, HttpContext.RequestAborted);
            if (result.Outcome == IndexingRunOutcome.Completed)
            {
                if (result.Inspected > 0)
                {
                    await _notifier.SuccessAsync(H["The page was inspected."]);
                }
                else
                {
                    await _notifier.WarningAsync(H["{0}", _texts.GetErrorMessage(nameof(GoogleSearchConsoleErrorKind.Unknown))]);
                }
            }
            else
            {
                await NotifyAsync(result);
            }

            return toDetail
                ? RedirectToAction(nameof(Detail), new { contentItemId })
                : RedirectToAction(nameof(Index), new { filter, q, reason, p });
        }

        /// <summary>
        /// Sitemapy: sitemapy v Search Console, sitemapy webu a porovnání jejich adres se sledovanými stránkami
        /// (z poslední kontroly). Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>View, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpGet]
        public async Task<IActionResult> Sitemaps()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            var report = await _sitemaps.GetReportAsync();
            var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<IndexingSettings>();

            return View(new IndexingSitemapsViewModel
            {
                Report = report,
                IsConfigured = await _settingsService.IsConfiguredAsync(),
                AllowSubmit = settings.AllowSitemapSubmit,
                AutoInspect = settings.AutoInspect,
                IsBusy = _coordinator.IsBusy,
                CanManage = await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole),
                GoogleErrorMessage = report?.GoogleError switch
                {
                    null => null,
                    nameof(GoogleSearchConsoleErrorKind.Unknown) => H["Google did not return the list of sitemaps. Try again later."].Value,
                    var error => _texts.GetErrorMessage(error),
                },
            });
        }

        /// <summary>
        /// Hned zkontroluje sitemapy. Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>Přesměrování na sitemapy.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefreshSitemaps()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            switch (await _sitemaps.RefreshNowAsync(HttpContext.RequestAborted))
            {
                case IndexingSitemapRefreshOutcome.Completed:
                    await _notifier.SuccessAsync(H["The sitemaps were checked."]);
                    break;
                case IndexingSitemapRefreshOutcome.NotConfigured:
                    await _notifier.WarningAsync(H["Google Search Console is not configured."]);
                    break;
                case IndexingSitemapRefreshOutcome.BaseUrlMissing:
                    await _notifier.ErrorAsync(H["{0}", _texts.GetErrorMessage(IndexingState.BaseUrlMissingError)]);
                    break;
                default:
                    await _notifier.WarningAsync(H["Another inspection is running. Try again in a moment."]);
                    break;
            }

            return RedirectToAction(nameof(Sitemaps));
        }

        /// <summary>
        /// Odešle sitemapu do Search Console (jen s povolením v nastavení). Vyžaduje oprávnění
        /// <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="url">Adresa sitemapy z poslední kontroly.</param>
        /// <returns>Přesměrování na sitemapy.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitSitemap(string url)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(url))
            {
                return BadRequest();
            }

            var (outcome, error) = await _sitemaps.SubmitAsync(url, HttpContext.RequestAborted);
            switch (outcome)
            {
                case IndexingSitemapSubmitOutcome.Submitted:
                    await _notifier.SuccessAsync(H["The sitemap was submitted to Search Console. Google processes it within a few days."]);
                    break;
                case IndexingSitemapSubmitOutcome.NotAllowed:
                    await _notifier.WarningAsync(H["Submitting sitemaps is not allowed in the settings."]);
                    break;
                case IndexingSitemapSubmitOutcome.NotConfigured:
                    await _notifier.WarningAsync(H["Google Search Console is not configured."]);
                    break;
                case IndexingSitemapSubmitOutcome.UnknownSitemap:
                    await _notifier.WarningAsync(H["The sitemap is not among the checked sitemaps. Check the sitemaps again first."]);
                    break;
                case IndexingSitemapSubmitOutcome.Busy:
                    await _notifier.WarningAsync(H["Another inspection is running. Try again in a moment."]);
                    break;
                default:
                    await _notifier.ErrorAsync(error == GoogleSearchConsoleErrorKind.PermissionDenied
                        ? H["Google refused the sitemap. The service account needs the Full permission (or ownership) in Search Console, and the sitemap must belong to the property."]
                        : H["{0}", _texts.GetErrorMessage(error?.ToString())]);
                    break;
            }

            return RedirectToAction(nameof(Sitemaps));
        }

        /// <summary>
        /// Zobrazí notifikaci podle výsledku dávky kontrol.
        /// </summary>
        /// <param name="result">Výsledek.</param>
        /// <returns>Úloha.</returns>
        private async Task NotifyAsync(IndexingRunResult result)
        {
            switch (result.Outcome)
            {
                case IndexingRunOutcome.Completed:
                    await _notifier.SuccessAsync(H["Pages inspected: {0}.", result.Inspected]);
                    break;
                case IndexingRunOutcome.NothingDue:
                    await _notifier.InformationAsync(H["No page is waiting for an inspection."]);
                    break;
                case IndexingRunOutcome.NotConfigured:
                    await _notifier.WarningAsync(H["Google Search Console is not configured."]);
                    break;
                case IndexingRunOutcome.Busy:
                    await _notifier.WarningAsync(H["Another inspection is running. Try again in a moment."]);
                    break;
                case IndexingRunOutcome.QuotaExhausted:
                    await _notifier.WarningAsync(H["The daily inspection limit has been reached (pages inspected: {0}). Inspections continue after the quota resets.", result.Inspected]);
                    break;
                case IndexingRunOutcome.PageNotFound:
                    await _notifier.WarningAsync(H["The page is not tracked. Synchronize the pages first."]);
                    break;
                default:
                    await _notifier.ErrorAsync(H["{0}", _texts.GetErrorMessage(result.Error)]);
                    break;
            }
        }
    }

    /// <summary>
    /// Model přehledu kontroly indexace.
    /// </summary>
    public class IndexingIndexViewModel
    {
        /// <summary>Zda je modul nakonfigurovaný (property, klíč, zapnutí).</summary>
        public bool IsConfigured { get; set; }

        /// <summary>Nastavení kontroly indexace.</summary>
        public IndexingSettings Settings { get; set; } = new();

        /// <summary>Stav kontroly (kvóta, poslední synchronizace a chyba).</summary>
        public IndexingState State { get; set; } = new();

        /// <summary>Denní limit kontrol (platný).</summary>
        public int QuotaLimit { get; set; }

        /// <summary>Zbývající kontroly dnes.</summary>
        public int QuotaRemaining { get; set; }

        /// <summary>Kdy se kvóta obnoví (UTC).</summary>
        public DateTime QuotaResetUtc { get; set; }

        /// <summary>Hláška poslední chyby, nebo <c>null</c>.</summary>
        public string? ErrorMessage { get; set; }

        /// <summary>Počty stránek podle stavu.</summary>
        public IndexingSummary Summary { get; set; } = new(0, 0, 0, 0, 0, 0);

        /// <summary>Stránky na aktuální stránce přehledu.</summary>
        public IReadOnlyList<IndexingPage> Pages { get; set; } = [];

        /// <summary>Počet stránek odpovídajících filtru.</summary>
        public int Total { get; set; }

        /// <summary>Filtr stavu.</summary>
        public IndexingPageFilter Filter { get; set; }

        /// <summary>Hledaný text.</summary>
        public string? Search { get; set; }

        /// <summary>Filtr podle stavu pokrytí (anglicky z API), nebo <c>null</c>.</summary>
        public string? Reason { get; set; }

        /// <summary>Skupiny zkontrolovaných stránek podle stavu pokrytí.</summary>
        public IReadOnlyList<IndexingReason> Reasons { get; set; } = [];

        /// <summary>Číslo stránky přehledu (od 1).</summary>
        public int PageNumber { get; set; }

        /// <summary>Počet záznamů na stránku.</summary>
        public int PageSize { get; set; }

        /// <summary>Počet stránek přehledu.</summary>
        public int PageCount => Total == 0 ? 1 : (Total + PageSize - 1) / PageSize;

        /// <summary>Zda právě probíhá kontrola nebo synchronizace.</summary>
        public bool IsBusy { get; set; }

        /// <summary>Zda uživatel smí spouštět kontroly.</summary>
        public bool CanManage { get; set; }
    }

    /// <summary>
    /// Model záložky Sitemapy.
    /// </summary>
    public class IndexingSitemapsViewModel
    {
        /// <summary>Poslední kontrola sitemap, nebo <c>null</c>, když ještě neproběhla.</summary>
        public IndexingSitemapReport? Report { get; set; }

        /// <summary>Zda je modul nakonfigurovaný.</summary>
        public bool IsConfigured { get; set; }

        /// <summary>Zda je v nastavení povolené odesílání sitemap.</summary>
        public bool AllowSubmit { get; set; }

        /// <summary>Zda je zapnutá automatická kontrola (sitemapy se pak kontrolují jednou denně).</summary>
        public bool AutoInspect { get; set; }

        /// <summary>Zda právě probíhá kontrola.</summary>
        public bool IsBusy { get; set; }

        /// <summary>Zda uživatel smí spouštět kontroly a odesílat sitemapy.</summary>
        public bool CanManage { get; set; }

        /// <summary>Lokalizovaná hláška chyby načtení sitemap ze Search Console, nebo <c>null</c>.</summary>
        public string? GoogleErrorMessage { get; set; }
    }

    /// <summary>
    /// Model detailu sledované stránky.
    /// </summary>
    public class IndexingDetailViewModel
    {
        /// <summary>Sledovaná stránka s výsledkem poslední kontroly.</summary>
        public IndexingPage Page { get; set; } = new();

        /// <summary>Zda uživatel může stránku hned zkontrolovat (oprávnění, konfigurace, zbývající kvóta).</summary>
        public bool CanInspect { get; set; }
    }
}
