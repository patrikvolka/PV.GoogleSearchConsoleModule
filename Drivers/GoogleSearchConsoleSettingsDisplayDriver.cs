using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Models;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Drivers
{
    /// <summary>
    /// Editor nastavení modulu na stránce Nastavení OrchardCore (Nastavení → Integrace → Google Search Console).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Klíč servisního účtu se do formuláře nikdy nevypisuje; prázdné pole ho ponechá, vložený ho nahradí,
    /// zaškrtnutí <see cref="GoogleSearchConsoleSettingsViewModel.RemoveServiceAccountKey"/> ho odebere.
    /// Ukládá se zašifrovaný (<see cref="IGoogleSearchConsoleKeyProtector"/>).</item>
    /// <item>Nastavení webu ukládá OrchardCore až po driverech, a jen když je formulář platný. Proto se po úspěšné
    /// kontrole zneplatní cache dat a u zapnutého modulu se otestuje připojení s odeslanými hodnotami.</item>
    /// </list>
    /// </remarks>
    public sealed class GoogleSearchConsoleSettingsDisplayDriver : SiteDisplayDriver<GoogleSearchConsoleSettings>
    {
        /// <summary>
        /// Skupina nastavení (část URL stránky nastavení).
        /// </summary>
        public const string GroupId = "googlesearchconsole";

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthorizationService _authorizationService;
        private readonly IGoogleSearchConsoleKeyProtector _keyProtector;
        private readonly GoogleSearchConsoleSettingsValidator _validator;
        private readonly IGoogleSearchConsoleService _searchConsoleService;
        private readonly IGoogleSearchConsoleCache _cache;
        private readonly IGoogleSearchConsoleErrorLocalizer _errorLocalizer;
        private readonly INotifier _notifier;
        private readonly ILogger<GoogleSearchConsoleSettingsDisplayDriver> _logger;

        /// <summary>
        /// Lokalizace textů notifikací.
        /// </summary>
        internal readonly IHtmlLocalizer H;

        /// <summary>
        /// Vytvoří driver.
        /// </summary>
        /// <param name="httpContextAccessor">Přístup k aktuálnímu požadavku (uživatel).</param>
        /// <param name="authorizationService">Ověření oprávnění.</param>
        /// <param name="keyProtector">Šifrování klíče servisního účtu.</param>
        /// <param name="validator">Kontrola formuláře nastavení.</param>
        /// <param name="searchConsoleService">Služba Google Search Console (test připojení).</param>
        /// <param name="cache">Cache dat Search Console, zneplatní se po změně nastavení.</param>
        /// <param name="errorLocalizer">Lokalizované hlášky chyb Google Search Console.</param>
        /// <param name="notifier">Notifikace (toasty) v administraci.</param>
        /// <param name="htmlLocalizer">Lokalizace textů notifikací.</param>
        /// <param name="logger">Logger.</param>
        public GoogleSearchConsoleSettingsDisplayDriver(
            IHttpContextAccessor httpContextAccessor,
            IAuthorizationService authorizationService,
            IGoogleSearchConsoleKeyProtector keyProtector,
            GoogleSearchConsoleSettingsValidator validator,
            IGoogleSearchConsoleService searchConsoleService,
            IGoogleSearchConsoleCache cache,
            IGoogleSearchConsoleErrorLocalizer errorLocalizer,
            INotifier notifier,
            IHtmlLocalizer<GoogleSearchConsoleSettingsDisplayDriver> htmlLocalizer,
            ILogger<GoogleSearchConsoleSettingsDisplayDriver> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _authorizationService = authorizationService;
            _keyProtector = keyProtector;
            _validator = validator;
            _searchConsoleService = searchConsoleService;
            _cache = cache;
            _errorLocalizer = errorLocalizer;
            _notifier = notifier;
            H = htmlLocalizer;
            _logger = logger;
        }

        /// <inheritdoc/>
        protected override string SettingsGroupId => GroupId;

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> EditAsync(ISite site, GoogleSearchConsoleSettings settings, BuildEditorContext context)
        {
            if (!await IsAuthorizedAsync())
            {
                return null;
            }

            // Dešifrovaný klíč jen pro příznak „uložen“ a e-mail – do formuláře se nevypisuje.
            var storedKey = _keyProtector.Unprotect(settings.ServiceAccountKey);

            return Initialize<GoogleSearchConsoleSettingsViewModel>("GoogleSearchConsoleSettings_Edit", model =>
                {
                    model.IsEnabled = settings.IsEnabled;
                    model.SiteUrl = settings.SiteUrl;
                    model.DataRetentionDays = settings.DataRetentionDays;
                    model.BrandRegex = settings.BrandRegex;
                    model.ServiceAccountKey = null;
                    model.HasStoredKey = !string.IsNullOrEmpty(storedKey);

                    if (model.HasStoredKey)
                    {
                        ServiceAccountKeyParser.Parse(storedKey, out var clientEmail);
                        model.StoredKeyClientEmail = clientEmail;
                    }
                })
                .Location("Content:5")
                .OnGroup(GroupId);
        }

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> UpdateAsync(ISite site, GoogleSearchConsoleSettings settings, UpdateEditorContext context)
        {
            if (!await IsAuthorizedAsync())
            {
                return null;
            }

            var model = new GoogleSearchConsoleSettingsViewModel();
            await context.Updater.TryUpdateModelAsync(model, Prefix);

            var validated = _validator.Validate(
                model,
                _keyProtector.Unprotect(settings.ServiceAccountKey),
                model.IsEnabled,
                context.Updater.ModelState,
                Prefix);

            // Neplatný formulář: nic neměnit, OrchardCore pak nastavení neuloží. Pole se znovu vykreslí
            // s odeslanými hodnotami z ModelState, klíč ne.
            if (!context.Updater.ModelState.IsValid)
            {
                return await EditAsync(site, settings, context);
            }

            settings.IsEnabled = validated.IsEnabled;
            settings.SiteUrl = validated.SiteUrl;
            settings.DataRetentionDays = validated.DataRetentionDays;
            settings.BrandRegex = validated.BrandRegex;
            settings.ServiceAccountKey = _keyProtector.Protect(validated.ServiceAccountKey);

            // Uložená data mohla patřit jiné property nebo klíči.
            _cache.Invalidate();

            if (validated.IsEnabled)
            {
                await TestConnectionAsync(validated);
            }

            return await EditAsync(site, settings, context);
        }

        /// <summary>
        /// Otestuje připojení s právě odeslaným nastavením a výsledek zobrazí jako notifikaci.
        /// </summary>
        /// <param name="settings">Odeslané nastavení s nešifrovaným klíčem.</param>
        private async Task TestConnectionAsync(GoogleSearchConsoleSettings settings)
        {
            try
            {
                await _searchConsoleService.TestConnectionAsync(settings);
                await _notifier.SuccessAsync(H["The connection to Google Search Console works."]);
            }
            catch (GoogleSearchConsoleException ex)
            {
                _logger.LogWarning(ex, "Test připojení k Google Search Console po uložení selhal ({Kind})", ex.Kind);
                await _notifier.WarningAsync(H["The settings were saved, but the connection to Google Search Console failed: {0}", _errorLocalizer.GetMessage(ex)]);
            }
            catch (Exception ex)
            {
                // Uložení nastavení nesmí shodit neočekávaná chyba testu.
                _logger.LogError(ex, "Chyba při testování připojení k Google Search Console po uložení");
                await _notifier.WarningAsync(H["The settings were saved, but the connection test failed with an unexpected error."]);
            }
        }

        /// <summary>
        /// Zda aktuální uživatel smí spravovat nastavení modulu.
        /// </summary>
        /// <returns><c>true</c>, pokud má oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.</returns>
        private async Task<bool> IsAuthorizedAsync()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            return user != null && await _authorizationService.AuthorizeAsync(user, Permissions.ManageGoogleSearchConsole);
        }
    }
}
