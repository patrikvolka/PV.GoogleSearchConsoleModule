using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using PV.GoogleSearchConsoleModule.Audit.Models;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Vytáhne z HTML stránky údaje pro SEO audit (titulek, meta, nadpisy, obrázky, odkazy, JSON-LD…) a zapíše je
    /// do <see cref="SeoAuditPage"/>. Bez síťových požadavků.
    /// </summary>
    public static class SeoAuditHtmlParser
    {
        /// <summary>Největší počet uložených interních odkazů stránky.</summary>
        public const int MaxInternalLinks = 500;

        /// <summary>Největší počet uložených externích odkazů stránky.</summary>
        public const int MaxExternalLinks = 200;

        /// <summary>Největší počet uložených bloků JSON-LD.</summary>
        private const int MaxJsonLdBlocks = 10;

        /// <summary>Největší délka jednoho bloku JSON-LD (znaky); delší se zkrátí.</summary>
        public const int MaxJsonLdLength = 50_000;

        /// <summary>Největší počet uložených nadpisů H1 a úrovní nadpisů.</summary>
        private const int MaxHeadings = 200;

        /// <summary>Největší délka uloženého textu (titulek, popis, nadpis).</summary>
        private const int MaxTextLength = 1000;

        /// <summary>Největší počet uložených zdrojů se smíšeným obsahem.</summary>
        private const int MaxInsecureResources = 20;

        /// <summary>
        /// Zpracuje HTML stránky.
        /// </summary>
        /// <param name="html">HTML.</param>
        /// <param name="pageUri">Adresa stránky (základ relativních odkazů, pokud stránka nemá <c>&lt;base&gt;</c>).</param>
        /// <param name="siteUri">Úvodní adresa auditu (rozlišení interních a externích odkazů).</param>
        /// <param name="page">Výsledek, do kterého se údaje zapíší.</param>
        /// <returns>Interní odkazy k dalšímu procházení (všechny, bez limitu pro ukládání).</returns>
        public static IReadOnlyList<Uri> Parse(string html, Uri pageUri, Uri siteUri, SeoAuditPage page)
        {
            ArgumentNullException.ThrowIfNull(html);
            ArgumentNullException.ThrowIfNull(page);

            var document = new HtmlParser().ParseDocument(html);

            var baseHref = document.QuerySelector("base[href]")?.GetAttribute("href");
            var baseUri = Uri.TryCreate(pageUri, baseHref ?? string.Empty, out var b) ? b : pageUri;

            page.Title = Clip(document.QuerySelector("head title")?.TextContent ?? document.QuerySelector("title")?.TextContent);
            page.Language = NullIfEmpty(document.DocumentElement.GetAttribute("lang"));

            var robots = new List<string>();
            foreach (var meta in document.QuerySelectorAll("meta[name]"))
            {
                var name = meta.GetAttribute("name")?.Trim().ToLowerInvariant();
                var content = meta.GetAttribute("content");
                if (name == "description" && page.MetaDescription == null)
                {
                    page.MetaDescription = Clip(content);
                }
                else if ((name == "robots" || name == "googlebot") && !string.IsNullOrWhiteSpace(content))
                {
                    robots.Add(content.Trim());
                }
            }

            page.MetaRobots = robots.Count > 0 ? string.Join(", ", robots) : null;

            foreach (var link in document.QuerySelectorAll("link[rel][href]"))
            {
                var rel = (link.GetAttribute("rel") ?? string.Empty).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var href = SeoAuditUrl.Normalize(link.GetAttribute("href"), baseUri);
                if (href == null)
                {
                    continue;
                }

                if (rel.Contains("canonical") && page.Canonical == null)
                {
                    page.Canonical = href.AbsoluteUri;
                }
                else if (rel.Contains("alternate") && link.GetAttribute("hreflang") is { Length: > 0 } language)
                {
                    page.Hreflang.Add(new SeoAuditHreflang(language.Trim(), href.AbsoluteUri));
                }
            }

            var headings = document.QuerySelectorAll("h1, h2, h3, h4, h5, h6");
            page.HeadingLevels = headings.Take(MaxHeadings).Select(h => h.LocalName[1] - '0').ToList();
            page.H1 = headings.Where(h => h.LocalName == "h1").Take(MaxHeadings).Select(h => Clip(h.TextContent) ?? string.Empty).ToList();

            var images = document.QuerySelectorAll("img");
            page.ImageCount = images.Length;
            page.ImagesWithoutAlt = images.Count(i => !i.HasAttribute("alt"));

            page.JsonLd = document.QuerySelectorAll("script[type]")
                .Where(s => string.Equals(s.GetAttribute("type")?.Trim(), "application/ld+json", StringComparison.OrdinalIgnoreCase))
                .Select(s => s.TextContent.Trim())
                .Where(t => t.Length > 0)
                .Take(MaxJsonLdBlocks)
                .Select(t => t.Length > MaxJsonLdLength ? t[..MaxJsonLdLength] : t)
                .ToList();

            if (pageUri.Scheme == Uri.UriSchemeHttps)
            {
                page.InsecureResources = FindInsecureResources(document);
            }

            var crawlable = CollectLinks(document, baseUri, siteUri, page);

            // Text pro počet slov bez skriptů, stylů a šablon.
            foreach (var element in document.QuerySelectorAll("script, style, noscript, template").ToList())
            {
                element.Remove();
            }

            page.WordCount = CountWords(document.Body?.TextContent);
            return crawlable;
        }

        /// <summary>
        /// Projde odkazy <c>&lt;a href&gt;</c>, uloží interní a externí a vrátí interní k procházení.
        /// </summary>
        /// <param name="document">Dokument.</param>
        /// <param name="baseUri">Základ relativních odkazů.</param>
        /// <param name="siteUri">Úvodní adresa auditu.</param>
        /// <param name="page">Výsledek stránky.</param>
        /// <returns>Interní odkazy bez duplicit.</returns>
        private static List<Uri> CollectLinks(IDocument document, Uri baseUri, Uri siteUri, SeoAuditPage page)
        {
            var internalLinks = new List<Uri>();
            var seenInternal = new HashSet<string>(StringComparer.Ordinal);
            var seenExternal = new HashSet<string>(StringComparer.Ordinal);

            foreach (var anchor in document.QuerySelectorAll("a[href]"))
            {
                var uri = SeoAuditUrl.Normalize(anchor.GetAttribute("href"), baseUri);
                if (uri == null)
                {
                    continue;
                }

                var key = SeoAuditUrl.Key(uri);
                if (SeoAuditUrl.IsSameSite(uri, siteUri))
                {
                    if (seenInternal.Add(key))
                    {
                        internalLinks.Add(uri);
                        if (page.InternalLinks.Count < MaxInternalLinks)
                        {
                            page.InternalLinks.Add(key);
                        }
                    }
                }
                else if (seenExternal.Add(key) && page.ExternalLinks.Count < MaxExternalLinks)
                {
                    page.ExternalLinks.Add(key);
                }
            }

            return internalLinks;
        }

        /// <summary>
        /// Najde zdroje načítané přes <c>http://</c> (obrázky, skripty, styly, rámce, média).
        /// </summary>
        /// <param name="document">Dokument stránky s <c>https://</c>.</param>
        /// <returns>Adresy zdrojů bez duplicit.</returns>
        private static List<string> FindInsecureResources(IDocument document)
        {
            var sources = document.QuerySelectorAll("img[src], script[src], iframe[src], video[src], audio[src], source[src], embed[src]")
                .Select(e => e.GetAttribute("src"))
                .Concat(document.QuerySelectorAll("link[href]")
                    .Where(l => (l.GetAttribute("rel") ?? string.Empty).Contains("stylesheet", StringComparison.OrdinalIgnoreCase))
                    .Select(l => l.GetAttribute("href")));

            return sources
                .Select(s => s?.Trim())
                .Where(s => s != null && s.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                .Select(s => s!)
                .Distinct(StringComparer.Ordinal)
                .Take(MaxInsecureResources)
                .ToList();
        }

        /// <summary>
        /// Spočítá slova (posloupnosti obsahující písmeno nebo číslici).
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>Počet slov.</returns>
        private static int CountWords(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return 0;
            }

            var count = 0;
            var inWord = false;
            foreach (var c in text)
            {
                if (char.IsLetterOrDigit(c))
                {
                    if (!inWord)
                    {
                        count++;
                        inWord = true;
                    }
                }
                else if (char.IsWhiteSpace(c))
                {
                    inWord = false;
                }
            }

            return count;
        }

        /// <summary>
        /// Ořízne bílé znaky, sloučí je do jedné mezery a zkrátí text na <see cref="MaxTextLength"/>.
        /// </summary>
        /// <param name="value">Text.</param>
        /// <returns>Upravený text, nebo <c>null</c> pro <c>null</c>.</returns>
        private static string? Clip(string? value)
        {
            if (value == null)
            {
                return null;
            }

            var normalized = string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return normalized.Length > MaxTextLength ? normalized[..MaxTextLength] : normalized;
        }

        /// <summary>
        /// Vrátí <c>null</c> pro prázdný text.
        /// </summary>
        /// <param name="value">Text.</param>
        /// <returns>Oříznutý text, nebo <c>null</c>.</returns>
        private static string? NullIfEmpty(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
