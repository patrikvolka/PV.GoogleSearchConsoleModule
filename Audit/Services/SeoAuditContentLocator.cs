using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement.Routing;
using OrchardCore.Settings;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Najde položku obsahu, která odpovídá adrese z SEO auditu (pro odkaz do editoru): cesta se hledá v trasách
    /// Autoroute, kořen webu podle domovské trasy. Funguje jen pro adresy tohoto webu (host z požadavku nebo
    /// ze základní URL webu, s <c>www</c> i bez) a jen se zapnutým OrchardCore.Autoroute; jinak vrací <c>null</c>.
    /// </summary>
    public sealed class SeoAuditContentLocator
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ISiteService _siteService;
        private readonly Dictionary<string, string?> _cache = new(StringComparer.Ordinal);

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="httpContextAccessor">Přístup k požadavku (host, prefix tenantu, služby).</param>
        /// <param name="siteService">Nastavení webu (základní URL, domovská trasa).</param>
        public SeoAuditContentLocator(IHttpContextAccessor httpContextAccessor, ISiteService siteService)
        {
            _httpContextAccessor = httpContextAccessor;
            _siteService = siteService;
        }

        /// <summary>
        /// Najde Id položky obsahu pro adresu.
        /// </summary>
        /// <param name="url">Absolutní adresa stránky z auditu.</param>
        /// <returns>Id položky, nebo <c>null</c> (jiný web, adresa bez položky, Autoroute vypnuté).</returns>
        public async Task<string?> FindContentItemIdAsync(string? url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return null;
            }

            if (_cache.TryGetValue(url, out var cached))
            {
                return cached;
            }

            var result = await FindCoreAsync(url);
            _cache[url] = result;
            return result;
        }

        /// <summary>
        /// Vlastní hledání (bez cache).
        /// </summary>
        /// <param name="url">Absolutní adresa.</param>
        /// <returns>Id položky, nebo <c>null</c>.</returns>
        private async Task<string?> FindCoreAsync(string url)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return null;
            }

            var site = await _siteService.GetSiteSettingsAsync();
            if (!IsThisSite(uri, httpContext.Request.Host.Host, site.BaseUrl))
            {
                return null;
            }

            var path = Uri.UnescapeDataString(uri.AbsolutePath);
            var pathBase = httpContext.Request.PathBase.Value;
            if (!string.IsNullOrEmpty(pathBase))
            {
                if (!path.StartsWith(pathBase, StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }

                path = path[pathBase.Length..];
            }

            path = "/" + path.Trim('/');
            if (path == "/")
            {
                // Domovská stránka: položka z domovské trasy (Contents/Item/Display/{contentItemId}).
                return site.HomeRoute != null
                    && site.HomeRoute.TryGetValue("contentItemId", out var homeId)
                    && homeId is string homeContentItemId
                    && !string.IsNullOrEmpty(homeContentItemId)
                    ? homeContentItemId
                    : null;
            }

            var entries = httpContext.RequestServices.GetService<IAutorouteEntries>();
            if (entries == null)
            {
                return null;
            }

            var (found, entry) = await entries.TryGetEntryByPathAsync(path);
            return found ? entry.ContentItemId : null;
        }

        /// <summary>
        /// Zjistí, zda adresa patří tomuto webu.
        /// </summary>
        /// <param name="uri">Adresa.</param>
        /// <param name="requestHost">Host aktuálního požadavku.</param>
        /// <param name="baseUrl">Základní URL webu.</param>
        /// <returns><c>true</c> pro adresu tohoto webu.</returns>
        private static bool IsThisSite(Uri uri, string requestHost, string? baseUrl)
        {
            var host = StripWww(uri.Host);
            if (string.Equals(host, StripWww(requestHost), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri)
                && string.Equals(host, StripWww(baseUri.Host), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Odebere z hostu předponu <c>www.</c>.
        /// </summary>
        /// <param name="host">Host.</param>
        /// <returns>Host bez <c>www.</c>.</returns>
        private static string StripWww(string host)
            => host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;
    }
}
