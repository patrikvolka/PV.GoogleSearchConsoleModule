using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Modules;
using PV.GoogleSearchConsoleModule.Drivers;
using PV.GoogleSearchConsoleModule.History.Services;
using PV.GoogleSearchConsoleModule.Models;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Controllers
{
    /// <summary>
    /// Administrační controller modulu: přehled dat z Google Search Console, příležitosti a test připojení.
    /// Nastavení je na stránce Nastavení OrchardCore (<see cref="GoogleSearchConsoleSettingsDisplayDriver"/>).
    /// </summary>
    [Authorize]
    [RequireFeatures("PV.GoogleSearchConsoleModule")]
    public class AdminController : Controller
    {
        private readonly IGoogleSearchConsoleService _searchConsoleService;
        private readonly ISearchConsoleAnalysisService _analysisService;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly GoogleSearchConsoleSettingsValidator _validator;
        private readonly IAuthorizationService _authorizationService;
        private readonly IGoogleSearchConsoleErrorLocalizer _errorLocalizer;
        private readonly ILogger<AdminController> _logger;

        /// <summary>
        /// Lokalizace textů controlleru.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci controlleru.
        /// </summary>
        /// <param name="searchConsoleService">Služba pro čtení dat z Google Search Console API.</param>
        /// <param name="analysisService">Analýzy nad daty Search Console (příležitosti).</param>
        /// <param name="settingsService">Služba pro načítání nastavení modulu.</param>
        /// <param name="validator">Kontrola formuláře nastavení (test připojení).</param>
        /// <param name="authorizationService">Služba pro ověření oprávnění aktuálního uživatele.</param>
        /// <param name="errorLocalizer">Lokalizované hlášky chyb Google Search Console.</param>
        /// <param name="localizer">Lokalizace textů controlleru.</param>
        /// <param name="logger">Logger.</param>
        public AdminController(
            IGoogleSearchConsoleService searchConsoleService,
            ISearchConsoleAnalysisService analysisService,
            IGoogleSearchConsoleSettingsService settingsService,
            GoogleSearchConsoleSettingsValidator validator,
            IAuthorizationService authorizationService,
            IGoogleSearchConsoleErrorLocalizer errorLocalizer,
            IStringLocalizer<AdminController> localizer,
            ILogger<AdminController> logger)
        {
            _searchConsoleService = searchConsoleService;
            _analysisService = analysisService;
            _settingsService = settingsService;
            _validator = validator;
            _authorizationService = authorizationService;
            _errorLocalizer = errorLocalizer;
            S = localizer;
            _logger = logger;
        }

        /// <summary>
        /// Zobrazí přehled dat z Google Search Console. Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="request">
        /// Období (např. z odkazu widgetu dashboardu; mimo povolený rozsah = z nastavení), typ vyhledávání, filtr značky
        /// a čerstvá data.
        /// </param>
        /// <returns>View s přehledem, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] SearchConsoleReportRequest request)
        {
            var options = request.ToOptions();
            return await RenderAsync(
                () => _searchConsoleService.GetDashboardDataAsync(options),
                () => new SearchConsoleDashboardData { SearchType = options.SearchType, Brand = options.Brand, IncludesFreshData = options.IncludeFreshData });
        }

        /// <summary>
        /// Zobrazí příležitosti: dotazy „na dosah“ a stránky s nízkým CTR vůči pozici.
        /// Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="request">Období, typ vyhledávání, filtr značky a čerstvá data.</param>
        /// <returns>View s příležitostmi, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpGet]
        public async Task<IActionResult> Opportunities([FromQuery] SearchConsoleReportRequest request)
        {
            var options = request.ToOptions();
            return await RenderAsync(
                () => _analysisService.GetOpportunitiesAsync(options),
                () => new SearchConsoleOpportunitiesData { SearchType = options.SearchType, Brand = options.Brand, IncludesFreshData = options.IncludeFreshData });
        }

        /// <summary>
        /// Zobrazí srovnání s předchozím obdobím nebo meziročně. Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="request">Období, typ vyhledávání, filtr značky a režim srovnání (čerstvá data se ignorují).</param>
        /// <returns>View se srovnáním, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpGet]
        public async Task<IActionResult> Comparison([FromQuery] SearchConsoleReportRequest request)
        {
            var options = request.ToOptions();
            var mode = request.GetComparisonMode();
            return await RenderAsync(
                async () =>
                {
                    var data = await _analysisService.GetComparisonAsync(options, mode);
                    await ApplyHistoryAsync(data);
                    return data;
                },
                () => new SearchConsoleComparisonData { SearchType = options.SearchType, Brand = options.Brand, Mode = mode });
        }

        /// <summary>
        /// Když srovnávané období sahá za 16 měsíců uchovávaných Search Console a je zapnutá feature Historie, nahradí
        /// souhrn srovnávaného období součtem uložených dní. Jen pro typ Web bez filtru značky (historie ukládá souhrn
        /// celého webu) a jen když historie pokrývá všechny dny období.
        /// </summary>
        /// <param name="data">Data srovnání.</param>
        private async Task ApplyHistoryAsync(SearchConsoleComparisonData data)
        {
            if (!data.ComparisonStartsBeforeRetention
                || data.SearchType != SearchConsoleSearchType.Web
                || data.Brand != SearchConsoleBrandFilter.All
                || HttpContext.RequestServices.GetService<SearchConsoleHistoryService>() is not { } history)
            {
                return;
            }

            if (await history.TryGetTotalsAsync(data.ComparisonStartDate, data.ComparisonEndDate) is { } totals)
            {
                data.Previous = totals;
                data.PreviousFromHistory = true;
            }
        }

        /// <summary>
        /// Zobrazí kanibalizaci: dotazy, o jejichž zobrazení se dělí více stránek webu.
        /// Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="request">Období, typ vyhledávání, filtr značky a čerstvá data.</param>
        /// <returns>View s kanibalizací, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpGet]
        public async Task<IActionResult> Cannibalization([FromQuery] SearchConsoleReportRequest request)
        {
            var options = request.ToOptions();
            return await RenderAsync(
                () => _analysisService.GetCannibalizationAsync(options),
                () => new SearchConsoleCannibalizationData { SearchType = options.SearchType, Brand = options.Brand, IncludesFreshData = options.IncludeFreshData });
        }

        /// <summary>
        /// Zobrazí detail stránky (parametr <c>page</c>) nebo dotazu (parametr <c>query</c>).
        /// Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="request">Stránka nebo dotaz, období, typ vyhledávání, filtr značky a čerstvá data.</param>
        /// <returns>
        /// View s detailem; bez stránky i dotazu (nebo s příliš dlouhou hodnotou) přesměrování na přehled;
        /// <see cref="ForbidResult"/> bez oprávnění.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> Detail([FromQuery] SearchConsoleReportRequest request)
        {
            if (!request.TryGetDetail(out var kind, out var key))
            {
                return RedirectToAction(nameof(Index));
            }

            var options = request.ToOptions();
            return await RenderAsync(
                () => _analysisService.GetDetailAsync(options, kind, key),
                () => new SearchConsoleDetailData { Kind = kind, Key = key, SearchType = options.SearchType, Brand = options.Brand, IncludesFreshData = options.IncludeFreshData });
        }

        /// <summary>
        /// Společné vykreslení stránek s daty: ověří oprávnění a konfiguraci, načte data a chyby převede na hlášku
        /// (<c>ViewBag.Error</c>), nenakonfigurovaný modul na <c>ViewBag.NotConfigured</c>.
        /// </summary>
        /// <typeparam name="TModel">Typ modelu stránky.</typeparam>
        /// <param name="load">Načtení dat.</param>
        /// <param name="empty">Prázdný model pro chybu nebo nenakonfigurovaný modul.</param>
        /// <returns>View akce, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        private async Task<IActionResult> RenderAsync<TModel>(Func<Task<TModel>> load, Func<TModel> empty)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            if (!await _settingsService.IsConfiguredAsync())
            {
                ViewBag.NotConfigured = true;
                return View(empty());
            }

            try
            {
                return View(await load());
            }
            catch (GoogleSearchConsoleException ex)
            {
                _logger.LogWarning(ex, "Načtení dat z Google Search Console selhalo ({Kind})", ex.Kind);
                ViewBag.Error = _errorLocalizer.GetMessage(ex);
                return View(empty());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chyba při načítání stránky Google Search Console");
                ViewBag.Error = S["Could not load data from Google Search Console. Please check the settings."].Value;
                return View(empty());
            }
        }

        /// <summary>
        /// Původní adresa stránky nastavení; přesměruje na skupinu nastavení modulu ve stránce Nastavení OrchardCore.
        /// </summary>
        /// <returns>Přesměrování na stránku nastavení.</returns>
        [HttpGet]
        public IActionResult Settings()
            => RedirectToAction("Index", "Admin", new { area = "OrchardCore.Settings", groupId = GoogleSearchConsoleSettingsDisplayDriver.GroupId });

        /// <summary>
        /// Otestuje připojení k Google Search Console s hodnotami z formuláře (bez uložení).
        /// Prázdné pole klíče použije uložený klíč. Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="model">Aktuální obsah formuláře nastavení (názvy polí bez prefixu driveru).</param>
        /// <returns>JSON <c>{ success, message }</c>, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TestConnection(GoogleSearchConsoleSettingsViewModel model)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            var stored = await _settingsService.GetSettingsAsync();
            var settings = _validator.Validate(model, stored.ServiceAccountKey, requireConnection: true, ModelState);

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrEmpty(m))
                    .Distinct();
                return Json(new { success = false, message = string.Join(" ", errors) });
            }

            try
            {
                await _searchConsoleService.TestConnectionAsync(settings);
                return Json(new { success = true, message = S["The connection to Google Search Console works."].Value });
            }
            catch (GoogleSearchConsoleException ex)
            {
                _logger.LogWarning(ex, "Test připojení k Google Search Console selhal ({Kind})", ex.Kind);
                return Json(new { success = false, message = _errorLocalizer.GetMessage(ex) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chyba při testování připojení");
                return Json(new { success = false, message = S["Error while testing the connection."].Value });
            }
        }

        /// <summary>
        /// Vrátí data přehledu jako JSON. Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="request">
        /// Počet dní (<see cref="GoogleSearchConsoleSettings.MinDays"/>–<see cref="GoogleSearchConsoleSettings.MaxDays"/>;
        /// bez hodnoty se použije období z nastavení), typ vyhledávání, filtr značky a čerstvá data.
        /// </param>
        /// <returns>
        /// JSON s daty přehledu; <see cref="BadRequestObjectResult"/> pro neplatný počet dní;
        /// <see cref="ForbidResult"/> bez oprávnění.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> GetDashboardData([FromQuery] SearchConsoleReportRequest request)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            if (!ModelState.IsValid || (request.Days.HasValue && !GoogleSearchConsoleSettingsValidator.IsValidDays(request.Days.Value)))
            {
                return BadRequest(new { error = _validator.GetDaysErrorMessage() });
            }

            try
            {
                var data = await _searchConsoleService.GetDashboardDataAsync(request.ToOptions());
                return Json(data);
            }
            catch (GoogleSearchConsoleException ex)
            {
                _logger.LogWarning(ex, "Načtení dat z Google Search Console selhalo ({Kind})", ex.Kind);
                return Json(new { error = _errorLocalizer.GetMessage(ex) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chyba při načítání dashboard dat");
                return Json(new { error = S["Error while loading the data."].Value });
            }
        }
    }
}
