using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using OrchardCore.ContentManagement;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.ContentPanel
{
    /// <summary>
    /// Převede publikovanou položku obsahu na veřejnou adresu, pod kterou ji vidí Google, a na výraz pro filtr Search
    /// Console.
    /// </summary>
    public sealed class ContentPageAddressResolver
    {
        private readonly IContentManager _contentManager;
        private readonly ISiteService _siteService;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="contentManager">Správce obsahu (metadata položky s cestou zobrazení).</param>
        /// <param name="siteService">Nastavení webu (domovská stránka, základní URL).</param>
        /// <param name="settingsService">Nastavení modulu (property Search Console).</param>
        public ContentPageAddressResolver(
            IContentManager contentManager,
            ISiteService siteService,
            IGoogleSearchConsoleSettingsService settingsService)
        {
            _contentManager = contentManager;
            _siteService = siteService;
            _settingsService = settingsService;
        }

        /// <summary>
        /// Zjistí veřejnou adresu položky.
        /// </summary>
        /// <param name="contentItem">Publikovaná verze položky.</param>
        /// <param name="url">URL helper aktuálního požadavku (Autoroute přes něj vrací cestu položky včetně prefixu tenantu).</param>
        /// <returns>Adresa, nebo <c>null</c>, když položka nemá veřejnou cestu nebo property v nastavení není platná.</returns>
        public async Task<SearchConsolePageAddress?> ResolveAsync(ContentItem contentItem, IUrlHelper url)
        {
            ArgumentNullException.ThrowIfNull(contentItem);
            ArgumentNullException.ThrowIfNull(url);

            var metadata = await _contentManager.PopulateAspectAsync<ContentItemMetadata>(contentItem);
            if (metadata.DisplayRouteValues is not { Count: > 0 } displayRouteValues)
            {
                return null;
            }

            var site = await _siteService.GetSiteSettingsAsync();
            var request = url.ActionContext.HttpContext.Request;

            // Domovská stránka je veřejně na kořeni webu, ne na své vlastní cestě.
            var path = IsHomeRoute(site.HomeRoute, displayRouteValues)
                ? $"{request.PathBase}/"
                : url.RouteUrl(new RouteValueDictionary(displayRouteValues));

            var publicHost = Uri.TryCreate(site.BaseUrl, UriKind.Absolute, out var baseUri) ? baseUri.Host : request.Host.Host;
            var settings = await _settingsService.GetSettingsAsync();
            return SearchConsolePageAddress.Create(settings.SiteUrl, path, publicHost);
        }

        /// <summary>
        /// Zjistí, zda cesta zobrazení položky je domovskou stránkou webu.
        /// </summary>
        /// <param name="homeRoute">Domovská cesta z nastavení webu.</param>
        /// <param name="displayRouteValues">Cesta zobrazení položky.</param>
        /// <returns><c>true</c>, když se shodují všechny hodnoty domovské cesty.</returns>
        private static bool IsHomeRoute(RouteValueDictionary? homeRoute, RouteValueDictionary displayRouteValues)
        {
            if (homeRoute is not { Count: > 0 })
            {
                return false;
            }

            foreach (var (key, value) in homeRoute)
            {
                if (!displayRouteValues.TryGetValue(key, out var other)
                    || !string.Equals(value?.ToString(), other?.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
