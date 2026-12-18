using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Drivers;
using PV.GoogleSearchConsoleModule.Indexing.Models;

namespace PV.GoogleSearchConsoleModule.Indexing
{
    /// <summary>
    /// Editor nastavení kontroly indexace; zobrazuje se pod nastavením Google Search Console (stejná skupina nastavení).
    /// </summary>
    public sealed class IndexingSettingsDisplayDriver : SiteDisplayDriver<IndexingSettings>
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthorizationService _authorizationService;

        /// <summary>
        /// Vytvoří driver.
        /// </summary>
        /// <param name="httpContextAccessor">Přístup k aktuálnímu uživateli.</param>
        /// <param name="authorizationService">Ověření oprávnění.</param>
        public IndexingSettingsDisplayDriver(
            IHttpContextAccessor httpContextAccessor,
            IAuthorizationService authorizationService)
        {
            _httpContextAccessor = httpContextAccessor;
            _authorizationService = authorizationService;
        }

        /// <inheritdoc/>
        protected override string SettingsGroupId => GoogleSearchConsoleSettingsDisplayDriver.GroupId;

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> EditAsync(ISite site, IndexingSettings settings, BuildEditorContext context)
        {
            if (!await IsAuthorizedAsync())
            {
                return null;
            }

            return Initialize<IndexingSettingsViewModel>("IndexingSettings_Edit", model =>
                {
                    model.AutoInspect = settings.AutoInspect;
                    model.DailyLimit = settings.DailyLimit;
                    model.RecheckDays = settings.RecheckDays;
                    model.AllowSitemapSubmit = settings.AllowSitemapSubmit;
                })
                .Location("Content:15")
                .OnGroup(GoogleSearchConsoleSettingsDisplayDriver.GroupId);
        }

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> UpdateAsync(ISite site, IndexingSettings settings, UpdateEditorContext context)
        {
            if (!await IsAuthorizedAsync())
            {
                return null;
            }

            var model = new IndexingSettingsViewModel();
            await context.Updater.TryUpdateModelAsync(model, Prefix);

            if (context.Updater.ModelState.IsValid)
            {
                settings.AutoInspect = model.AutoInspect;
                settings.DailyLimit = model.DailyLimit;
                settings.RecheckDays = model.RecheckDays;
                settings.AllowSitemapSubmit = model.AllowSitemapSubmit;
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
