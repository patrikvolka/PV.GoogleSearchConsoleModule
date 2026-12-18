using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Indexing.Services
{
    /// <summary>
    /// Sestaví veřejnou adresu stránky z property Search Console, základní URL webu a cesty Autoroute. Na rozdíl od
    /// panelu v editoru nepotřebuje HTTP požadavek, takže funguje i v úloze na pozadí.
    /// </summary>
    public sealed class IndexingAddressBuilder
    {
        private readonly string _siteUrl;
        private readonly string _basePath;
        private readonly string? _publicHost;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="siteUrl">Property v Search Console.</param>
        /// <param name="basePath">Cesta základní URL webu bez lomítka na konci (prefix tenantu), nebo prázdný text.</param>
        /// <param name="publicHost">Host ze základní URL webu, nebo <c>null</c>.</param>
        private IndexingAddressBuilder(string siteUrl, string basePath, string? publicHost)
        {
            _siteUrl = siteUrl;
            _basePath = basePath;
            _publicHost = publicHost;
        }

        /// <summary>
        /// Připraví sestavování adres.
        /// </summary>
        /// <param name="siteUrl">Property v Search Console (URL prefix nebo <c>sc-domain:</c>).</param>
        /// <param name="baseUrl">Základní URL webu z nastavení OrchardCore (včetně případného prefixu tenantu).</param>
        /// <returns>
        /// Instance, nebo <c>null</c>, když chybí property, nebo když je property typu doména a základní URL webu
        /// není nastavená (nejde určit host ani prefix tenantu).
        /// </returns>
        public static IndexingAddressBuilder? Create(string? siteUrl, string? baseUrl)
        {
            if (string.IsNullOrWhiteSpace(siteUrl))
            {
                return null;
            }

            if (Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri)
                && (baseUri.Scheme == Uri.UriSchemeHttps || baseUri.Scheme == Uri.UriSchemeHttp))
            {
                return new IndexingAddressBuilder(siteUrl, baseUri.AbsolutePath.TrimEnd('/'), baseUri.Host);
            }

            // Bez základní URL stačí property typu URL prefix: určuje schéma i host.
            return siteUrl.StartsWith("sc-domain:", StringComparison.OrdinalIgnoreCase)
                ? null
                : new IndexingAddressBuilder(siteUrl, string.Empty, null);
        }

        /// <summary>
        /// Sestaví adresu stránky.
        /// </summary>
        /// <param name="autoroutePath">Cesta z Autoroute (bez úvodního lomítka).</param>
        /// <param name="isHome">Zda je položka domovskou stránkou (pak je na kořeni webu).</param>
        /// <returns>Absolutní adresa (s procentovým kódováním), nebo <c>null</c>, když položka nemá cestu.</returns>
        public string? Build(string? autoroutePath, bool isHome)
        {
            string path;
            if (isHome)
            {
                path = _basePath + "/";
            }
            else
            {
                var trimmed = autoroutePath?.Trim().Trim('/');
                if (string.IsNullOrEmpty(trimmed))
                {
                    return null;
                }

                path = _basePath + "/" + trimmed;
            }

            var url = SearchConsolePageAddress.Create(_siteUrl, path, _publicHost)?.Url;
            return url != null && Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsoluteUri : url;
        }
    }
}
