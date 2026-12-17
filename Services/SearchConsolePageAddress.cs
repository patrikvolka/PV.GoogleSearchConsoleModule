using System.Text;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Veřejná adresa stránky webu a regulární výraz, kterým se v Search Analytics najdou všechny její varianty.
    /// </summary>
    /// <param name="Url">Adresa pro zobrazení (schéma, host a cesta).</param>
    /// <param name="PageRegex">Regulární výraz (RE2) pro filtr dimenze <c>page</c>.</param>
    public sealed record SearchConsolePageAddress(string Url, string PageRegex)
    {
        /// <summary>Prefix property typu doména.</summary>
        private const string DomainPrefix = "sc-domain:";

        /// <summary>
        /// Sestaví adresu stránky z property Search Console a cesty stránky na webu.
        /// </summary>
        /// <param name="siteUrl">
        /// Property z nastavení: URL prefix (<c>https://www.example.com/</c>) nebo doména (<c>sc-domain:example.com</c>).
        /// </param>
        /// <param name="path">Cesta stránky včetně případného prefixu tenantu (<c>/blog/clanek</c>, <c>/</c>).</param>
        /// <param name="publicHost">
        /// Host, pod kterým web běží (ze základní URL webu nebo z požadavku). Použije se jen u property typu doména,
        /// a to jen tehdy, když do domény patří; jinak se hledají stránky domény a všech jejích subdomén.
        /// </param>
        /// <returns>Adresa, nebo <c>null</c>, když property ani cesta nejsou platné.</returns>
        public static SearchConsolePageAddress? Create(string? siteUrl, string? path, string? publicHost)
        {
            if (string.IsNullOrWhiteSpace(siteUrl) || string.IsNullOrEmpty(path) || !path.StartsWith('/'))
            {
                return null;
            }

            // Dotaz a fragment do cesty nepatří (Search Console je u stejné stránky vrací jako varianty).
            var end = path.IndexOfAny(['?', '#']);
            if (end >= 0)
            {
                path = path[..end];
            }

            string scheme;
            string host;
            bool includeSubdomains;

            if (siteUrl.StartsWith(DomainPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var domain = siteUrl[DomainPrefix.Length..].Trim().ToLowerInvariant();
                if (domain.Length == 0)
                {
                    return null;
                }

                var candidate = publicHost?.Trim().ToLowerInvariant();
                var belongs = !string.IsNullOrEmpty(candidate)
                    && (candidate == domain || candidate.EndsWith("." + domain, StringComparison.Ordinal));

                scheme = Uri.UriSchemeHttps;
                host = belongs ? candidate! : domain;
                includeSubdomains = !belongs;
            }
            else if (Uri.TryCreate(siteUrl, UriKind.Absolute, out var prefix)
                && (prefix.Scheme == Uri.UriSchemeHttps || prefix.Scheme == Uri.UriSchemeHttp))
            {
                scheme = prefix.Scheme;
                host = prefix.IsDefaultPort ? prefix.Host.ToLowerInvariant() : $"{prefix.Host.ToLowerInvariant()}:{prefix.Port}";
                includeSubdomains = false;
            }
            else
            {
                return null;
            }

            return new SearchConsolePageAddress($"{scheme}://{host}{path}", BuildPageRegex(host, includeSubdomains, path));
        }

        /// <summary>
        /// Sestaví regulární výraz, který zachytí varianty adresy stránky: <c>http</c> i <c>https</c>, s <c>www</c>
        /// i bez (nebo libovolnou subdoménu), s lomítkem na konci i bez, s dotazem nebo fragmentem.
        /// </summary>
        /// <param name="host">Host (případně s portem), bez schématu.</param>
        /// <param name="includeSubdomains">Zda připustit libovolnou subdoménu (property typu doména bez známého hostu).</param>
        /// <param name="path">Cesta stránky začínající lomítkem.</param>
        /// <returns>Výraz pro operátor <c>includingRegex</c> (syntaxe RE2).</returns>
        public static string BuildPageRegex(string host, bool includeSubdomains, string path)
        {
            ArgumentException.ThrowIfNullOrEmpty(host);
            ArgumentNullException.ThrowIfNull(path);

            var bareHost = host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;
            var builder = new StringBuilder("^https?://");
            builder.Append(includeSubdomains ? @"([^/?#]+\.)?" : @"(www\.)?");
            builder.Append(Escape(bareHost));
            builder.Append(Escape(path.TrimEnd('/')));
            builder.Append(@"/?([?#].*)?$");
            return builder.ToString();
        }

        /// <summary>
        /// Escapuje metaznaky RE2. Ostatní znaky (včetně <c>%</c> z URL kódování) zůstanou, jak jsou: RE2 nepovoluje
        /// escapování písmen a mezer, které by <see cref="System.Text.RegularExpressions.Regex.Escape"/> vytvořil.
        /// </summary>
        /// <param name="value">Text.</param>
        /// <returns>Text bezpečný jako literál ve výrazu.</returns>
        private static string Escape(string value)
        {
            var builder = new StringBuilder(value.Length + 8);
            foreach (var c in value)
            {
                if (@"\.+*?()|[]{}^$".Contains(c))
                {
                    builder.Append('\\');
                }

                builder.Append(c);
            }

            return builder.ToString();
        }
    }
}
