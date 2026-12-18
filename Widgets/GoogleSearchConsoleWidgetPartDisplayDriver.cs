using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.DisplayManagement.Views;
using PV.GoogleSearchConsoleModule.PageSpeed.Services;
using PV.GoogleSearchConsoleModule.SeoTasks.Models;
using PV.GoogleSearchConsoleModule.SeoTasks.Services;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Widgets
{
    /// <summary>
    /// Display driver části <see cref="GoogleSearchConsoleWidgetPart"/>: vykreslení widgetu na Admin Dashboardu
    /// (zobrazení <c>DetailAdmin</c>) a editor druhu dat a období.
    /// </summary>
    /// <remarks>
    /// Widget používá stejná data, cache a hlášky chyb jako dashboard modulu (<see cref="IGoogleSearchConsoleService"/>).
    /// Zobrazí se jen uživateli s oprávněním <see cref="Permissions.ViewGoogleSearchConsole"/>; bez konfigurace nebo při chybě API zobrazí místo dat hlášku.
    /// </remarks>
    public sealed class GoogleSearchConsoleWidgetPartDisplayDriver : ContentPartDisplayDriver<GoogleSearchConsoleWidgetPart>
    {
        /// <summary>Typ zobrazení, ve kterém Admin Dashboard vykresluje widgety.</summary>
        private const string DashboardDisplayType = "DetailAdmin";

        /// <summary>Název shape widgetu (šablona <c>Views/GoogleSearchConsoleWidget.cshtml</c>).</summary>
        private const string WidgetShapeType = "GoogleSearchConsoleWidget";

        /// <summary>Kolik otevřených SEO úkolů widget vypisuje.</summary>
        private const int SeoTaskCount = 5;

        private readonly IGoogleSearchConsoleService _searchConsoleService;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly IGoogleSearchConsoleErrorLocalizer _errorLocalizer;
        private readonly IAuthorizationService _authorizationService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<GoogleSearchConsoleWidgetPartDisplayDriver> _logger;
        private readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci driveru.
        /// </summary>
        /// <param name="searchConsoleService">Služba pro čtení dat z Google Search Console.</param>
        /// <param name="settingsService">Služba pro zjištění konfigurace modulu.</param>
        /// <param name="errorLocalizer">Lokalizované hlášky chyb Google Search Console.</param>
        /// <param name="authorizationService">Služba pro ověřování oprávnění.</param>
        /// <param name="httpContextAccessor">Přístup k aktuálnímu požadavku (uživatel).</param>
        /// <param name="logger">Logger.</param>
        /// <param name="stringLocalizer">Lokalizace textů.</param>
        public GoogleSearchConsoleWidgetPartDisplayDriver(
            IGoogleSearchConsoleService searchConsoleService,
            IGoogleSearchConsoleSettingsService settingsService,
            IGoogleSearchConsoleErrorLocalizer errorLocalizer,
            IAuthorizationService authorizationService,
            IHttpContextAccessor httpContextAccessor,
            ILogger<GoogleSearchConsoleWidgetPartDisplayDriver> logger,
            IStringLocalizer<GoogleSearchConsoleWidgetPartDisplayDriver> stringLocalizer)
        {
            _searchConsoleService = searchConsoleService;
            _settingsService = settingsService;
            _errorLocalizer = errorLocalizer;
            _authorizationService = authorizationService;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            S = stringLocalizer;
        }

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> DisplayAsync(GoogleSearchConsoleWidgetPart part, BuildPartDisplayContext context)
        {
            if (!string.Equals(context.DisplayType, DashboardDisplayType, StringComparison.Ordinal))
            {
                return null;
            }

            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null || !await _authorizationService.AuthorizeAsync(user, Permissions.ViewGoogleSearchConsole))
            {
                return null;
            }

            var model = new GoogleSearchConsoleWidgetViewModel
            {
                Kind = Enum.IsDefined(part.Kind) ? part.Kind : GoogleSearchConsoleWidgetKind.Overview,
                Days = NormalizeDays(part.Days),
            };
            model.Title = GetKindName(model.Kind);

            await FillDataAsync(model, user);

            return Initialize<GoogleSearchConsoleWidgetViewModel>(WidgetShapeType, shape =>
                {
                    shape.Kind = model.Kind;
                    shape.Title = model.Title;
                    shape.Days = model.Days;
                    shape.Data = model.Data;
                    shape.PageSpeedRows = model.PageSpeedRows;
                    shape.SeoState = model.SeoState;
                    shape.SeoCounts = model.SeoCounts;
                    shape.SeoTasks = model.SeoTasks;
                    shape.Message = model.Message;
                    shape.MessageLevel = model.MessageLevel;
                    shape.ShowSettingsLink = model.ShowSettingsLink;
                })
                .Location(DashboardDisplayType, "Content:5");
        }

        /// <inheritdoc/>
        public override IDisplayResult Edit(GoogleSearchConsoleWidgetPart part, BuildPartEditorContext context)
        {
            return Initialize<GoogleSearchConsoleWidgetPartEditViewModel>(GetEditorShapeType(context), model =>
            {
                model.Kind = part.Kind;
                model.Days = NormalizeDays(part.Days);
                model.PageSpeedAvailable = GetPageSpeedQueries() != null;
                model.SeoTasksAvailable = GetService<SeoTaskService>() != null;
            });
        }

        /// <inheritdoc/>
        public override async Task<IDisplayResult> UpdateAsync(GoogleSearchConsoleWidgetPart part, UpdatePartEditorContext context)
        {
            var model = new GoogleSearchConsoleWidgetPartEditViewModel();
            await context.Updater.TryUpdateModelAsync(model, Prefix);

            part.Kind = Enum.IsDefined(model.Kind) ? model.Kind : GoogleSearchConsoleWidgetKind.Overview;
            part.Days = NormalizeDays(model.Days);

            return Edit(part, context);
        }

        /// <summary>
        /// Doplní do modelu data, nebo hlášku, proč data nejsou k dispozici.
        /// </summary>
        /// <param name="model">Model widgetu (druh a období jsou už vyplněné).</param>
        /// <param name="user">Aktuální uživatel.</param>
        private async Task FillDataAsync(GoogleSearchConsoleWidgetViewModel model, ClaimsPrincipal user)
        {
            // SEO úkoly nepotřebují Search Console, jen zapnutou feature.
            if (model.Kind == GoogleSearchConsoleWidgetKind.SeoTasks)
            {
                if (GetService<SeoTaskService>() is { } tasks && GetService<SeoTaskTexts>() is { } texts)
                {
                    model.SeoState = await tasks.LoadStateAsync();
                    model.SeoCounts = await tasks.GetCountsAsync();
                    var (top, _) = await tasks.GetTasksAsync(new SeoTaskFilter(SeoTaskStatus.Open, null, null, null), 0, SeoTaskCount);
                    model.SeoTasks = top
                        .Select(x => new SeoTaskWidgetRow(x.Severity, texts.GetSeverityName(x.Severity), texts.GetName(x), x.Url, x.PageTitle))
                        .ToList();
                }
                else
                {
                    SetMessage(model, S["The SEO tasks feature is not enabled."], GoogleSearchConsoleWidgetMessageLevel.Warning);
                }

                return;
            }

            // Rychlost stránek nepotřebuje Search Console, jen zapnutou feature.
            if (model.Kind == GoogleSearchConsoleWidgetKind.PageSpeed)
            {
                if (GetPageSpeedQueries() is { } queries)
                {
                    model.PageSpeedRows = await queries.GetOverviewAsync();
                }
                else
                {
                    SetMessage(model, S["The Page speed feature is not enabled."], GoogleSearchConsoleWidgetMessageLevel.Warning);
                }

                return;
            }

            if (!await _settingsService.IsConfiguredAsync())
            {
                SetMessage(model, S["Google Search Console is not configured."], GoogleSearchConsoleWidgetMessageLevel.Warning);
                model.ShowSettingsLink = await _authorizationService.AuthorizeAsync(user, Permissions.ManageGoogleSearchConsole);
                return;
            }

            try
            {
                // Všechny druhy widgetu sdílí data (a cache) s dashboardem modulu.
                model.Data = await _searchConsoleService.GetDashboardDataAsync(new() { Days = model.Days });
            }
            catch (GoogleSearchConsoleException ex)
            {
                _logger.LogWarning(ex, "Widget Google Search Console nenačetl data ({Kind})", ex.Kind);
                SetMessage(model, _errorLocalizer.GetMessage(ex), GoogleSearchConsoleWidgetMessageLevel.Danger);
                model.ShowSettingsLink = await _authorizationService.AuthorizeAsync(user, Permissions.ManageGoogleSearchConsole);
            }
        }

        /// <summary>
        /// Služba výsledků rychlosti stránek; registruje ji jen feature Rychlost stránek.
        /// </summary>
        /// <returns>Služba, nebo <c>null</c>, když feature není zapnutá.</returns>
        private PageSpeedQueryService? GetPageSpeedQueries()
            => GetService<PageSpeedQueryService>();

        /// <summary>
        /// Služba volitelné feature z requestu.
        /// </summary>
        /// <typeparam name="T">Typ služby.</typeparam>
        /// <returns>Služba, nebo <c>null</c>, když feature není zapnutá.</returns>
        private T? GetService<T>() where T : class
            => _httpContextAccessor.HttpContext?.RequestServices.GetService<T>();

        /// <summary>
        /// Ponechá jen období nabízená v editoru; jiná hodnota znamená období z nastavení.
        /// </summary>
        /// <param name="days">Uložené nebo odeslané období.</param>
        /// <returns>Platné období, nebo <c>null</c>.</returns>
        private static int? NormalizeDays(int? days)
            => days.HasValue && GoogleSearchConsoleWidgetPartEditViewModel.DayOptions.Contains(days.Value) ? days : null;

        /// <summary>
        /// Nastaví hlášku zobrazenou místo dat.
        /// </summary>
        /// <param name="model">Model widgetu.</param>
        /// <param name="message">Lokalizovaná hláška.</param>
        /// <param name="level">Závažnost.</param>
        private static void SetMessage(GoogleSearchConsoleWidgetViewModel model, string message, GoogleSearchConsoleWidgetMessageLevel level)
        {
            model.Message = message;
            model.MessageLevel = level;
        }

        /// <summary>
        /// Lokalizovaný název druhu widgetu (nadpis widgetu).
        /// </summary>
        /// <param name="kind">Druh widgetu.</param>
        /// <returns>Název.</returns>
        private string GetKindName(GoogleSearchConsoleWidgetKind kind) => kind switch
        {
            GoogleSearchConsoleWidgetKind.TopQueries => S["Top search queries"],
            GoogleSearchConsoleWidgetKind.TopPages => S["Top pages in search"],
            GoogleSearchConsoleWidgetKind.TopCountries => S["Search by country"],
            GoogleSearchConsoleWidgetKind.Devices => S["Search by device"],
            GoogleSearchConsoleWidgetKind.PageSpeed => S["Page speed"],
            GoogleSearchConsoleWidgetKind.SeoTasks => S["SEO score and tasks"],
            _ => S["Search performance"],
        };
    }
}
