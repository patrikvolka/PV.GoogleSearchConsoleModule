using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Email;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Drivers;
using PV.GoogleSearchConsoleModule.SeoTasks.Models;
using PV.GoogleSearchConsoleModule.SeoTasks.Services;

namespace PV.GoogleSearchConsoleModule.SeoTasks
{
    /// <summary>
    /// Editor nastavení SEO úkolů (týdenní e-mail se souhrnem); zobrazuje se pod nastavením Google Search Console
    /// (stejná skupina nastavení).
    /// </summary>
    public sealed class SeoTaskSettingsDisplayDriver : SiteDisplayDriver<SeoTaskSettings>
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthorizationService _authorizationService;
        private readonly SeoTaskService _taskService;

        /// <summary>
        /// Lokalizace validačních hlášek.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří driver.
        /// </summary>
        /// <param name="httpContextAccessor">Přístup k aktuálnímu uživateli a službám requestu.</param>
        /// <param name="authorizationService">Ověření oprávnění.</param>
        /// <param name="taskService">Stav SEO úkolů (poslední odeslání e-mailu).</param>
        /// <param name="localizer">Lokalizace.</param>
        public SeoTaskSettingsDisplayDriver(
            IHttpContextAccessor httpContextAccessor,
            IAuthorizationService authorizationService,
            SeoTaskService taskService,
            IStringLocalizer<SeoTaskSettingsDisplayDriver> localizer)
        {
            _httpContextAccessor = httpContextAccessor;
            _authorizationService = authorizationService;
            _taskService = taskService;
            S = localizer;
        }

        /// <inheritdoc/>
        protected override string SettingsGroupId => GoogleSearchConsoleSettingsDisplayDriver.GroupId;

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> EditAsync(ISite site, SeoTaskSettings settings, BuildEditorContext context)
        {
            if (!await IsAuthorizedAsync())
            {
                return null;
            }

            var state = await _taskService.LoadStateAsync();
            return Initialize<SeoTaskSettingsViewModel>("SeoTaskSettings_Edit", model =>
                {
                    model.WeeklyEmailEnabled = settings.WeeklyEmailEnabled;
                    model.Recipients = settings.Recipients;
                    model.DayOfWeek = settings.DayOfWeek;
                    model.EmailAvailable = _httpContextAccessor.HttpContext?.RequestServices.GetService<IEmailService>() != null;
                    model.LastEmailUtc = state.LastEmailUtc;
                    model.LastEmailError = state.LastEmailError;
                })
                .Location("Content:25")
                .OnGroup(GoogleSearchConsoleSettingsDisplayDriver.GroupId);
        }

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> UpdateAsync(ISite site, SeoTaskSettings settings, UpdateEditorContext context)
        {
            if (!await IsAuthorizedAsync())
            {
                return null;
            }

            var model = new SeoTaskSettingsViewModel();
            await context.Updater.TryUpdateModelAsync(model, Prefix);

            var recipients = SeoTaskSettings.ParseRecipients(model.Recipients, out var invalid);
            var field = Prefix + "." + nameof(model.Recipients);
            foreach (var text in invalid.Take(5))
            {
                context.Updater.ModelState.AddModelError(field, S["\"{0}\" is not a valid e-mail address.", text]);
            }

            if (recipients.Count > SeoTaskSettings.MaxRecipients)
            {
                context.Updater.ModelState.AddModelError(field, S["Enter at most {0} recipients.", SeoTaskSettings.MaxRecipients]);
            }

            if (model.WeeklyEmailEnabled && recipients.Count == 0 && invalid.Count == 0)
            {
                context.Updater.ModelState.AddModelError(field, S["Enter at least one recipient of the weekly e-mail."]);
            }

            if (!Enum.IsDefined(model.DayOfWeek))
            {
                context.Updater.ModelState.AddModelError(Prefix + "." + nameof(model.DayOfWeek), S["Choose a day of the week."]);
            }

            if (context.Updater.ModelState.IsValid)
            {
                settings.WeeklyEmailEnabled = model.WeeklyEmailEnabled;
                settings.Recipients = recipients.Count == 0 ? null : string.Join(", ", recipients);
                settings.DayOfWeek = model.DayOfWeek;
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
