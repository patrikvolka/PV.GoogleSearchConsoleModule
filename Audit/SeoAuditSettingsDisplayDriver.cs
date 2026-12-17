using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Audit.Models;
using PV.GoogleSearchConsoleModule.Drivers;

namespace PV.GoogleSearchConsoleModule.Audit
{
    /// <summary>
    /// Editor nastavení SEO auditu; zobrazuje se pod nastavením Google Search Console (stejná skupina nastavení).
    /// </summary>
    public sealed class SeoAuditSettingsDisplayDriver : SiteDisplayDriver<SeoAuditSettings>
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuthorizationService _authorizationService;

        /// <summary>
        /// Lokalizace chybových hlášek.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří driver.
        /// </summary>
        /// <param name="httpContextAccessor">Přístup k aktuálnímu uživateli.</param>
        /// <param name="authorizationService">Ověření oprávnění.</param>
        /// <param name="localizer">Lokalizace chybových hlášek.</param>
        public SeoAuditSettingsDisplayDriver(
            IHttpContextAccessor httpContextAccessor,
            IAuthorizationService authorizationService,
            IStringLocalizer<SeoAuditSettingsDisplayDriver> localizer)
        {
            _httpContextAccessor = httpContextAccessor;
            _authorizationService = authorizationService;
            S = localizer;
        }

        /// <inheritdoc/>
        protected override string SettingsGroupId => GoogleSearchConsoleSettingsDisplayDriver.GroupId;

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> EditAsync(ISite site, SeoAuditSettings settings, BuildEditorContext context)
        {
            if (!await IsAuthorizedAsync())
            {
                return null;
            }

            return Initialize<SeoAuditSettingsViewModel>("SeoAuditSettings_Edit", model =>
                {
                    model.StartUrl = settings.StartUrl;
                    model.UseSitemap = settings.UseSitemap;
                    model.SitemapUrl = settings.SitemapUrl;
                    model.FollowLinks = settings.FollowLinks;
                    model.MaxPages = settings.MaxPages;
                    model.MaxDepth = settings.MaxDepth;
                    model.DelayMs = settings.DelayMs;
                    model.ScheduleDays = settings.ScheduleDays;
                    model.KeepRuns = settings.KeepRuns;
                    model.SiteBaseUrl = site.BaseUrl;
                })
                .Location("Content:10")
                .OnGroup(GoogleSearchConsoleSettingsDisplayDriver.GroupId);
        }

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> UpdateAsync(ISite site, SeoAuditSettings settings, UpdateEditorContext context)
        {
            if (!await IsAuthorizedAsync())
            {
                return null;
            }

            var model = new SeoAuditSettingsViewModel();
            await context.Updater.TryUpdateModelAsync(model, Prefix);

            var startUrl = NormalizeUrl(model.StartUrl, nameof(model.StartUrl), context);
            var sitemapUrl = NormalizeUrl(model.SitemapUrl, nameof(model.SitemapUrl), context);

            if (context.Updater.ModelState.IsValid)
            {
                settings.StartUrl = startUrl;
                settings.UseSitemap = model.UseSitemap;
                settings.SitemapUrl = sitemapUrl;
                settings.FollowLinks = model.FollowLinks;
                settings.MaxPages = model.MaxPages;
                settings.MaxDepth = model.MaxDepth;
                settings.DelayMs = model.DelayMs;
                settings.ScheduleDays = model.ScheduleDays;
                settings.KeepRuns = model.KeepRuns;
            }

            return await EditAsync(site, settings, context);
        }

        /// <summary>
        /// Zkontroluje nepovinnou absolutní adresu <c>http</c>/<c>https</c>; chybu zapíše k poli.
        /// </summary>
        /// <param name="value">Hodnota z formuláře.</param>
        /// <param name="field">Název pole.</param>
        /// <param name="context">Kontext aktualizace.</param>
        /// <returns>Oříznutá adresa, nebo <c>null</c> pro prázdnou hodnotu.</returns>
        private string? NormalizeUrl(string? value, string field, UpdateEditorContext context)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            value = value.Trim();
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                context.Updater.ModelState.AddModelError(
                    Prefix + "." + field,
                    S["Enter an absolute address starting with https:// or http://."]);
            }

            return value;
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
