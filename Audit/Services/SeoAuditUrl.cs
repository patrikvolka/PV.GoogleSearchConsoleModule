namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Práce s adresami v SEO auditu: normalizace, příslušnost k webu a soubory, které se neprocházejí.
    /// </summary>
    public static class SeoAuditUrl
    {
        /// <summary>
        /// Přípony souborů, které nejsou stránky a audit je neprochází (obrázky, dokumenty, archivy, styly, skripty, fonty, média).
        /// </summary>
        private static readonly HashSet<string> _assetExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp", ".avif", ".svg", ".ico", ".bmp", ".tif", ".tiff",
            ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".odt", ".ods", ".txt", ".csv", ".xml", ".json",
            ".zip", ".rar", ".7z", ".gz", ".tar",
            ".css", ".js", ".mjs", ".map",
            ".woff", ".woff2", ".ttf", ".otf", ".eot",
            ".mp3", ".mp4", ".webm", ".ogg", ".wav", ".avi", ".mov",
        };

        /// <summary>
        /// Převede odkaz na absolutní adresu bez fragmentu.
        /// </summary>
        /// <param name="href">Hodnota odkazu (relativní i absolutní).</param>
        /// <param name="baseUri">Adresa stránky nebo hodnota <c>&lt;base href&gt;</c>.</param>
        /// <returns>Adresa <c>http</c>/<c>https</c>, nebo <c>null</c> (jiné schéma, neplatný odkaz).</returns>
        public static Uri? Normalize(string? href, Uri baseUri)
        {
            if (string.IsNullOrWhiteSpace(href))
            {
                return null;
            }

            href = href.Trim();
            if (href.StartsWith('#'))
            {
                return null;
            }

            if (!Uri.TryCreate(baseUri, href, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return null;
            }

            var builder = new UriBuilder(uri) { Fragment = string.Empty, Host = uri.Host.ToLowerInvariant() };
            if (uri.IsDefaultPort)
            {
                builder.Port = -1;
            }

            return builder.Uri;
        }

        /// <summary>
        /// Zjistí, zda adresa patří ke stejnému webu jako úvodní adresa: stejný host (s <c>www</c> i bez) a port.
        /// Schéma se neporovnává, odkaz na <c>http://</c> verzi webu je pořád odkaz na web.
        /// </summary>
        /// <param name="uri">Adresa.</param>
        /// <param name="site">Úvodní adresa auditu.</param>
        /// <returns><c>true</c> pro adresu webu.</returns>
        public static bool IsSameSite(Uri uri, Uri site)
            => string.Equals(StripWww(uri.Host), StripWww(site.Host), StringComparison.OrdinalIgnoreCase)
                && (uri.IsDefaultPort && site.IsDefaultPort || uri.Port == site.Port);

        /// <summary>
        /// Zjistí, zda adresa vede na soubor, který není stránka (podle přípony).
        /// </summary>
        /// <param name="uri">Adresa.</param>
        /// <returns><c>true</c> pro obrázky, dokumenty a podobně.</returns>
        public static bool IsAsset(Uri uri)
        {
            var path = uri.AbsolutePath;
            var slash = path.LastIndexOf('/');
            var dot = path.LastIndexOf('.');
            return dot > slash && _assetExtensions.Contains(path[dot..]);
        }

        /// <summary>
        /// Klíč adresy pro rozpoznání již navštívených adres.
        /// </summary>
        /// <param name="uri">Normalizovaná adresa.</param>
        /// <returns>Absolutní adresa jako text.</returns>
        public static string Key(Uri uri) => uri.AbsoluteUri;

        /// <summary>
        /// Odebere z hostu předponu <c>www.</c>.
        /// </summary>
        /// <param name="host">Host.</param>
        /// <returns>Host bez <c>www.</c>.</returns>
        private static string StripWww(string host)
            => host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;
    }
}
