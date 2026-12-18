namespace PV.GoogleSearchConsoleModule.PageSpeed.Services
{
    /// <summary>
    /// Měřená stránka z nastavení.
    /// </summary>
    /// <param name="Label">Název (nepovinný).</param>
    /// <param name="Url">Absolutní adresa.</param>
    public sealed record PageSpeedPage(string? Label, string Url);

    /// <summary>
    /// Čte seznam měřených stránek z nastavení: jedna stránka na řádek, <c>adresa</c> nebo <c>Název | adresa</c>.
    /// </summary>
    public static class PageSpeedPages
    {
        /// <summary>
        /// Rozebere seznam stránek.
        /// </summary>
        /// <param name="text">Text z nastavení.</param>
        /// <param name="baseUrl">Základní URL webu (pro cesty od kořene a pro výchozí domovskou stránku), nebo <c>null</c>.</param>
        /// <param name="errors">Řádky, které nejde použít (neplatná adresa, cesta bez základní URL), s číslem řádku.</param>
        /// <returns>Stránky bez opakování; prázdný text = domovská stránka podle základní URL (když je nastavená).</returns>
        public static List<PageSpeedPage> Parse(string? text, string? baseUrl, out List<(int Line, string Text)> errors)
        {
            errors = [];
            var baseUri = Uri.TryCreate(baseUrl, UriKind.Absolute, out var parsedBase) && IsHttp(parsedBase) ? parsedBase : null;
            var pages = new List<PageSpeedPage>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var lines = (text ?? string.Empty).Split('\n');

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                string? label = null;
                var address = line;
                var separator = line.LastIndexOf('|');
                if (separator >= 0)
                {
                    label = line[..separator].Trim();
                    address = line[(separator + 1)..].Trim();
                    label = label.Length == 0 ? null : label;
                }

                Uri? uri = null;
                if (Uri.TryCreate(address, UriKind.Absolute, out var absolute) && IsHttp(absolute))
                {
                    uri = absolute;
                }
                else if (address.StartsWith('/') && baseUri != null)
                {
                    // Cesta od kořene webu včetně prefixu tenantu ze základní URL.
                    uri = new Uri(baseUri.GetLeftPart(UriPartial.Authority) + baseUri.AbsolutePath.TrimEnd('/') + address);
                }

                if (uri == null)
                {
                    errors.Add((i + 1, line));
                    continue;
                }

                if (seen.Add(uri.AbsoluteUri))
                {
                    pages.Add(new PageSpeedPage(label, uri.AbsoluteUri));
                }
            }

            if (pages.Count == 0 && errors.Count == 0 && baseUri != null)
            {
                pages.Add(new PageSpeedPage(null, new Uri(baseUri.GetLeftPart(UriPartial.Authority) + baseUri.AbsolutePath.TrimEnd('/') + "/").AbsoluteUri));
            }

            return pages;
        }

        /// <summary>
        /// Zda je adresa http nebo https.
        /// </summary>
        /// <param name="uri">Adresa.</param>
        /// <returns><c>true</c> pro http a https.</returns>
        private static bool IsHttp(Uri uri) => uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp;
    }
}
