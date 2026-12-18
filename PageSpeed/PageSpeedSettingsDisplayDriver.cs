using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Drivers;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;
using PV.GoogleSearchConsoleModule.PageSpeed.Services;

namespace PV.GoogleSearchConsoleModule.PageSpeed
{
    /// <summary>
    /// Editor nastavení měření rychlosti; zobrazuje se pod nastavením Google Search Console (stejná skupina nastavení).
    /// API klíč se ukládá zašifrovaný a do formuláře se nikdy nevrací; prázdné pole uložený klíč ponechá.
    /// </summary>
    public sealed class PageSpeedSettingsDisplayDriver : SiteDisplayDriver<PageSpeedSettings>
    {
        /// <summary>Největší délka API klíče (klíče Google mají 39 znaků).</summary>
        private const int MaxApiKeyLength = 200;

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthorizationService _authorizationService;
        private readonly PageSpeedApiKeyProtector _keyProtector;

        /// <summary>
        /// Lokalizace validačních hlášek.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří driver.
        /// </summary>
        /// <param name="httpContextAccessor">Přístup k aktuálnímu uživateli.</param>
        /// <param name="authorizationService">Ověření oprávnění.</param>
        /// <param name="keyProtector">Šifrování API klíče.</param>
        /// <param name="localizer">Lokalizace.</param>
        public PageSpeedSettingsDisplayDriver(
            IHttpContextAccessor httpContextAccessor,
            IAuthorizationService authorizationService,
            PageSpeedApiKeyProtector keyProtector,
            IStringLocalizer<PageSpeedSettingsDisplayDriver> localizer)
        {
            _httpContextAccessor = httpContextAccessor;
            _authorizationService = authorizationService;
            _keyProtector = keyProtector;
            S = localizer;
        }

        /// <inheritdoc/>
        protected override string SettingsGroupId => GoogleSearchConsoleSettingsDisplayDriver.GroupId;

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> EditAsync(ISite site, PageSpeedSettings settings, BuildEditorContext context)
        {
            if (!await IsAuthorizedAsync())
            {
                return null;
            }

            return Initialize<PageSpeedSettingsViewModel>("PageSpeedSettings_Edit", model =>
                {
                    model.ApiKey = null;
                    model.HasStoredKey = !string.IsNullOrEmpty(_keyProtector.Unprotect(settings.ApiKey));
                    model.Pages = settings.Pages;
                    model.ScheduleDays = settings.ScheduleDays;
                    model.KeepDays = settings.KeepDays;
                    model.SiteBaseUrl = site.BaseUrl;
                })
                .Location("Content:20")
                .OnGroup(GoogleSearchConsoleSettingsDisplayDriver.GroupId);
        }

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> UpdateAsync(ISite site, PageSpeedSettings settings, UpdateEditorContext context)
        {
            if (!await IsAuthorizedAsync())
            {
                return null;
            }

            var model = new PageSpeedSettingsViewModel();
            await context.Updater.TryUpdateModelAsync(model, Prefix);

            var apiKey = model.ApiKey?.Trim();
            if (!string.IsNullOrEmpty(apiKey) && (apiKey.Length > MaxApiKeyLength || apiKey.Any(char.IsWhiteSpace)))
            {
                context.Updater.ModelState.AddModelError(Prefix + "." + nameof(model.ApiKey), S["The API key is not valid."]);
            }

            var pages = PageSpeedPages.Parse(model.Pages, site.BaseUrl, out var errors);
            foreach (var (line, text) in errors.Take(5))
            {
                context.Updater.ModelState.AddModelError(
                    Prefix + "." + nameof(model.Pages),
                    S["Line {0} is not a valid address: {1}. Enter an absolute address (https://…) or a path starting with / (needs the base URL of the site).", line, text]);
            }

            if (pages.Count > PageSpeedSettings.MaxPages)
            {
                context.Updater.ModelState.AddModelError(
                    Prefix + "." + nameof(model.Pages),
                    S["Enter at most {0} pages.", PageSpeedSettings.MaxPages]);
            }

            if (context.Updater.ModelState.IsValid)
            {
                if (model.RemoveApiKey)
                {
                    settings.ApiKey = null;
                }
                else if (!string.IsNullOrEmpty(apiKey))
                {
                    settings.ApiKey = _keyProtector.Protect(apiKey);
                }

                settings.Pages = string.IsNullOrWhiteSpace(model.Pages) ? null : model.Pages.Trim();
                settings.ScheduleDays = model.ScheduleDays;
                settings.KeepDays = model.KeepDays;
            }

            return await EditAsync(site, settings, context);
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
