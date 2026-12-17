using System.Globalization;
using System.Text.RegularExpressions;
using PV.GoogleSearchConsoleModule.Audit.Models;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Vyhodnocení pravidel SEO auditu nad výsledky jednoho běhu. Pracuje ve dvou průchodech, aby nemusel držet celé
    /// stránky v paměti: <see cref="Collect"/> zaznamená z každé stránky jen údaje potřebné pro pravidla napříč
    /// stránkami (stav adres, odkazy, titulky, hreflang), <see cref="Analyze"/> pak stránce zapíše nálezy a skóre.
    /// Bez databáze a sítě.
    /// </summary>
    public sealed partial class SeoAuditAnalyzer
    {
        private readonly Dictionary<string, UrlInfo> _urls = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _inlinks = new(StringComparer.Ordinal);
        private readonly Dictionary<string, DuplicateGroup> _titles = new(StringComparer.Ordinal);
        private readonly Dictionary<string, DuplicateGroup> _descriptions = new(StringComparer.Ordinal);
        private bool _collecting = true;

        /// <summary>
        /// První průchod: zaznamená údaje stránky pro pravidla napříč stránkami. Volá se pro všechny stránky běhu
        /// před prvním voláním <see cref="Analyze"/>.
        /// </summary>
        /// <param name="page">Výsledek stránky.</param>
        /// <exception cref="InvalidOperationException">Volání po začátku druhého průchodu.</exception>
        public void Collect(SeoAuditPage page)
        {
            ArgumentNullException.ThrowIfNull(page);
            if (!_collecting)
            {
                throw new InvalidOperationException("Collect must be called before Analyze.");
            }

            var noindex = IsNoindex(page);
            var canonicalOther = IsCanonicalOther(page);

            _urls[page.Url] = new UrlInfo(
                ClassifyStatus(page),
                page.StatusCode,
                page.IsHtml,
                page.IsHtml ? page.Hreflang.Select(h => h.Url).ToHashSet(StringComparer.Ordinal) : null);

            if (!page.IsHtml)
            {
                return;
            }

            foreach (var link in page.InternalLinks)
            {
                if (!string.Equals(link, page.Url, StringComparison.Ordinal))
                {
                    _inlinks[link] = _inlinks.GetValueOrDefault(link) + 1;
                }
            }

            if (!noindex && !canonicalOther)
            {
                AddDuplicate(_titles, page.Title, page.Url);
                AddDuplicate(_descriptions, page.MetaDescription, page.Url);
            }
        }

        /// <summary>
        /// Druhý průchod: vyhodnotí pravidla stránky a zapíše do ní nálezy, počet odkazujících stránek a skóre.
        /// </summary>
        /// <param name="page">Výsledek stránky (tentýž, který prošel <see cref="Collect"/>).</param>
        public void Analyze(SeoAuditPage page)
        {
            ArgumentNullException.ThrowIfNull(page);
            _collecting = false;

            var issues = new List<SeoAuditIssue>();
            page.Inlinks = _inlinks.GetValueOrDefault(page.Url);

            AnalyzeStatus(page, issues);
            if (page.IsHtml)
            {
                AnalyzeHtml(page, issues);
            }

            page.Issues = issues;
            page.Score = page.BlockedByRobots ? null : SeoAuditRules.ComputePageScore(issues);
        }

        /// <summary>
        /// Pravidla stavu adresy: chyby, přesměrování, sitemapa.
        /// </summary>
        /// <param name="page">Výsledek stránky.</param>
        /// <param name="issues">Nálezy.</param>
        private static void AnalyzeStatus(SeoAuditPage page, List<SeoAuditIssue> issues)
        {
            var status = page.StatusCode;

            if (page.BlockedByRobots)
            {
                if (page.InSitemap)
                {
                    Add(issues, SeoAuditRules.SitemapBlocked);
                }

                return;
            }

            if (status == 0)
            {
                Add(issues, SeoAuditRules.FetchFailed, page.Error, page.FoundOn);
            }
            else if (status >= 500)
            {
                Add(issues, SeoAuditRules.Http5xx, Number(status), page.FoundOn);
            }
            else if (status >= 400)
            {
                Add(issues, SeoAuditRules.Http4xx, Number(status), page.FoundOn);
            }
            else if (status >= 300)
            {
                if (IsBrokenRedirect(page))
                {
                    Add(issues, SeoAuditRules.RedirectBroken, page.Error ?? Number(page.FinalStatusCode), page.FinalUrl);
                }
                else if (status is 302 or 303 or 307)
                {
                    Add(issues, SeoAuditRules.RedirectTemporary, Number(status), page.FinalUrl);
                }

                if (page.Redirects.Count > 1)
                {
                    Add(issues, SeoAuditRules.RedirectChain, Number(page.Redirects.Count), page.FinalUrl);
                }
            }

            if (page.InSitemap && status != 200)
            {
                Add(issues, SeoAuditRules.SitemapNotOk, status == 0 ? page.Error : Number(status), page.FinalUrl);
            }
        }

        /// <summary>
        /// Pravidla obsahu HTML stránky.
        /// </summary>
        /// <param name="page">Výsledek HTML stránky.</param>
        /// <param name="issues">Nálezy.</param>
        private void AnalyzeHtml(SeoAuditPage page, List<SeoAuditIssue> issues)
        {
            var noindex = IsNoindex(page);
            var canonicalOther = IsCanonicalOther(page);
            var indexable = !noindex && !canonicalOther;

            // Indexace a canonical.
            if (noindex)
            {
                Add(issues, page.InSitemap ? SeoAuditRules.SitemapNoindex : SeoAuditRules.Noindex, page.MetaRobots ?? page.XRobotsTag);
            }

            if (canonicalOther)
            {
                var target = Lookup(page.Canonical);
                if (target is { Status: not TargetStatus.Ok })
                {
                    Add(issues, SeoAuditRules.CanonicalBroken, StatusDetail(target), page.Canonical);
                }
                else
                {
                    Add(issues, SeoAuditRules.CanonicalOther, null, page.Canonical);
                }

                if (page.InSitemap && !noindex)
                {
                    Add(issues, SeoAuditRules.SitemapNonCanonical, null, page.Canonical);
                }
            }

            // Odkazy na nefunkční a přesměrované adresy.
            AddLinkTargets(page, issues);

            if (page.InsecureResources.Count > 0)
            {
                Add(issues, SeoAuditRules.MixedContent, Number(page.InsecureResources.Count), page.InsecureResources[0]);
            }

            if (page.ResponseTimeMs > SeoAuditRules.SlowResponseMs)
            {
                Add(issues, SeoAuditRules.SlowResponse, Number(page.ResponseTimeMs));
            }

            AnalyzeHreflang(page, issues);
            AnalyzeStructuredData(page, issues);

            if (page.InternalLinks.Count == 0)
            {
                Add(issues, SeoAuditRules.NoOutgoingLinks);
            }

            if (!indexable)
            {
                // Obsahová pravidla jen pro stránky, které mají být ve výsledcích vyhledávání.
                return;
            }

            AnalyzeMeta(page, issues);
            AnalyzeStructure(page, issues);

            if (page.Source == SeoAuditPageSource.Sitemap && page.Inlinks == 0)
            {
                Add(issues, SeoAuditRules.Orphan);
            }

            if (page.Depth > SeoAuditRules.MaxRecommendedDepth)
            {
                Add(issues, SeoAuditRules.DeepPage, Number(page.Depth));
            }
        }

        /// <summary>
        /// Pravidla titulku a meta popisu.
        /// </summary>
        /// <param name="page">Výsledek indexovatelné stránky.</param>
        /// <param name="issues">Nálezy.</param>
        private void AnalyzeMeta(SeoAuditPage page, List<SeoAuditIssue> issues)
        {
            var title = page.Title?.Trim();
            if (string.IsNullOrEmpty(title))
            {
                Add(issues, SeoAuditRules.TitleMissing);
            }
            else
            {
                if (title.Length > SeoAuditRules.TitleMaxLength)
                {
                    Add(issues, SeoAuditRules.TitleTooLong, Number(title.Length));
                }
                else if (title.Length < SeoAuditRules.TitleMinLength)
                {
                    Add(issues, SeoAuditRules.TitleTooShort, Number(title.Length));
                }

                AddDuplicateIssue(_titles, title, page.Url, SeoAuditRules.TitleDuplicate, issues);
            }

            var description = page.MetaDescription?.Trim();
            if (string.IsNullOrEmpty(description))
            {
                Add(issues, SeoAuditRules.DescriptionMissing);
            }
            else
            {
                if (description.Length > SeoAuditRules.DescriptionMaxLength)
                {
                    Add(issues, SeoAuditRules.DescriptionTooLong, Number(description.Length));
                }
                else if (description.Length < SeoAuditRules.DescriptionMinLength)
                {
                    Add(issues, SeoAuditRules.DescriptionTooShort, Number(description.Length));
                }

                AddDuplicateIssue(_descriptions, description, page.Url, SeoAuditRules.DescriptionDuplicate, issues);
            }
        }

        /// <summary>
        /// Pravidla struktury: nadpisy, obrázky, množství textu, jazyk.
        /// </summary>
        /// <param name="page">Výsledek indexovatelné stránky.</param>
        /// <param name="issues">Nálezy.</param>
        private static void AnalyzeStructure(SeoAuditPage page, List<SeoAuditIssue> issues)
        {
            var h1 = page.H1.Count(h => !string.IsNullOrWhiteSpace(h));
            if (h1 == 0)
            {
                Add(issues, SeoAuditRules.H1Missing);
            }
            else if (h1 > 1)
            {
                Add(issues, SeoAuditRules.H1Multiple, Number(h1));
            }

            var previous = 0;
            foreach (var level in page.HeadingLevels)
            {
                if (previous > 0 && level > previous + 1)
                {
                    Add(issues, SeoAuditRules.HeadingSkip, $"H{previous} → H{level}");
                    break;
                }

                previous = level;
            }

            if (page.ImagesWithoutAlt > 0)
            {
                Add(issues, SeoAuditRules.ImagesMissingAlt, $"{Number(page.ImagesWithoutAlt)}/{Number(page.ImageCount)}");
            }

            if (page.WordCount < SeoAuditRules.ThinContentWords)
            {
                Add(issues, SeoAuditRules.ThinContent, Number(page.WordCount));
            }

            if (string.IsNullOrWhiteSpace(page.Language))
            {
                Add(issues, SeoAuditRules.LangMissing);
            }
        }

        /// <summary>
        /// Odkazy na nefunkční a přesměrované adresy webu (jen procházené adresy).
        /// </summary>
        /// <param name="page">Výsledek HTML stránky.</param>
        /// <param name="issues">Nálezy.</param>
        private void AddLinkTargets(SeoAuditPage page, List<SeoAuditIssue> issues)
        {
            var broken = 0;
            var redirected = 0;
            string? firstBroken = null;
            string? firstRedirected = null;

            foreach (var link in page.InternalLinks)
            {
                switch (Lookup(link)?.Status)
                {
                    case TargetStatus.Broken:
                        broken++;
                        firstBroken ??= link;
                        break;
                    case TargetStatus.Redirect:
                        redirected++;
                        firstRedirected ??= link;
                        break;
                }
            }

            if (broken > 0)
            {
                Add(issues, SeoAuditRules.LinksToBroken, Number(broken), firstBroken);
            }

            if (redirected > 0)
            {
                Add(issues, SeoAuditRules.LinksToRedirect, Number(redirected), firstRedirected);
            }
        }

        /// <summary>
        /// Pravidla hreflang: odkaz na sebe, zpětné odkazy, funkční cíle.
        /// </summary>
        /// <param name="page">Výsledek HTML stránky.</param>
        /// <param name="issues">Nálezy.</param>
        private void AnalyzeHreflang(SeoAuditPage page, List<SeoAuditIssue> issues)
        {
            if (page.Hreflang.Count == 0)
            {
                return;
            }

            var self = page.Hreflang.Any(h => IsSelf(h.Url, page));
            if (!self)
            {
                Add(issues, SeoAuditRules.HreflangNoSelf);
            }

            var noReturn = 0;
            var broken = 0;
            string? firstNoReturn = null;
            string? firstBroken = null;

            foreach (var url in page.Hreflang.Select(h => h.Url).Distinct(StringComparer.Ordinal))
            {
                if (IsSelf(url, page) || Lookup(url) is not { } target)
                {
                    continue;
                }

                if (target.Status != TargetStatus.Ok)
                {
                    broken++;
                    firstBroken ??= url;
                }
                else if (target.IsHtml && !(target.Hreflang?.Contains(page.Url) ?? false)
                    && !(page.Canonical != null && (target.Hreflang?.Contains(page.Canonical) ?? false)))
                {
                    noReturn++;
                    firstNoReturn ??= url;
                }
            }

            if (broken > 0)
            {
                Add(issues, SeoAuditRules.HreflangBroken, Number(broken), firstBroken);
            }

            if (noReturn > 0)
            {
                Add(issues, SeoAuditRules.HreflangNoReturn, Number(noReturn), firstNoReturn);
            }
        }

        /// <summary>
        /// Pravidla strukturovaných dat.
        /// </summary>
        /// <param name="page">Výsledek HTML stránky.</param>
        /// <param name="issues">Nálezy.</param>
        private static void AnalyzeStructuredData(SeoAuditPage page, List<SeoAuditIssue> issues)
        {
            if (page.JsonLd.Count == 0)
            {
                return;
            }

            var result = SeoAuditStructuredData.Check(page.JsonLd, SeoAuditHtmlParser.MaxJsonLdLength);
            if (result.InvalidMessage != null)
            {
                Add(issues, SeoAuditRules.JsonLdInvalid, Clip(result.InvalidMessage));
            }

            if (result.MissingRequired.Count > 0)
            {
                Add(issues, SeoAuditRules.JsonLdMissingRequired, Clip(string.Join(", ", result.MissingRequired)));
            }

            if (result.MissingRecommended.Count > 0)
            {
                Add(issues, SeoAuditRules.JsonLdMissingRecommended, Clip(string.Join(", ", result.MissingRecommended)));
            }
        }

        /// <summary>
        /// Přidá k nálezům duplicitu, pokud stejný text má víc stránek.
        /// </summary>
        /// <param name="groups">Skupiny textů.</param>
        /// <param name="text">Text stránky.</param>
        /// <param name="url">Adresa stránky.</param>
        /// <param name="ruleId">Pravidlo duplicity.</param>
        /// <param name="issues">Nálezy.</param>
        private static void AddDuplicateIssue(Dictionary<string, DuplicateGroup> groups, string text, string url, string ruleId, List<SeoAuditIssue> issues)
        {
            if (groups.TryGetValue(DuplicateKey(text), out var group) && group.Count > 1)
            {
                var other = string.Equals(group.First, url, StringComparison.Ordinal) ? group.Second : group.First;
                Add(issues, ruleId, Number(group.Count), other);
            }
        }

        /// <summary>
        /// Zaznamená text do skupin pro hledání duplicit.
        /// </summary>
        /// <param name="groups">Skupiny textů.</param>
        /// <param name="text">Text (titulek, popis).</param>
        /// <param name="url">Adresa stránky.</param>
        private static void AddDuplicate(Dictionary<string, DuplicateGroup> groups, string? text, string url)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            var key = DuplicateKey(text.Trim());
            groups[key] = groups.TryGetValue(key, out var group)
                ? group with { Count = group.Count + 1, Second = group.Second ?? url }
                : new DuplicateGroup(1, url, null);
        }

        /// <summary>
        /// Klíč pro porovnání textů bez ohledu na velikost písmen.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>Klíč.</returns>
        private static string DuplicateKey(string text) => text.ToLowerInvariant();

        /// <summary>
        /// Najde zaznamenaný stav adresy.
        /// </summary>
        /// <param name="url">Adresa.</param>
        /// <returns>Stav, nebo <c>null</c> (adresa se neprocházela).</returns>
        private UrlInfo? Lookup(string? url)
            => url != null && _urls.TryGetValue(url, out var info) ? info : null;

        /// <summary>
        /// Rozliší stav adresy pro pravidla odkazů, canonical a hreflang.
        /// </summary>
        /// <param name="page">Výsledek stránky.</param>
        /// <returns>Stav cíle.</returns>
        private static TargetStatus ClassifyStatus(SeoAuditPage page)
        {
            if (page.BlockedByRobots)
            {
                return TargetStatus.Blocked;
            }

            if (page.StatusCode == 0 || page.StatusCode >= 400 || IsBrokenRedirect(page))
            {
                return TargetStatus.Broken;
            }

            return page.StatusCode >= 300 ? TargetStatus.Redirect : TargetStatus.Ok;
        }

        /// <summary>
        /// Zjistí, zda přesměrování vede na chybu, zacyklí se nebo má neplatný cíl.
        /// </summary>
        /// <param name="page">Výsledek stránky.</param>
        /// <returns><c>true</c> pro nefunkční přesměrování.</returns>
        private static bool IsBrokenRedirect(SeoAuditPage page)
            => page.StatusCode is >= 300 and < 400 && (page.Error != null || page.FinalStatusCode >= 400);

        /// <summary>
        /// Zjistí, zda stránka zakazuje indexaci (meta robots nebo <c>X-Robots-Tag</c>).
        /// </summary>
        /// <param name="page">Výsledek stránky.</param>
        /// <returns><c>true</c> pro <c>noindex</c> nebo <c>none</c>.</returns>
        private static bool IsNoindex(SeoAuditPage page)
            => (page.MetaRobots != null && NoindexRegex().IsMatch(page.MetaRobots))
                || (page.XRobotsTag != null && NoindexRegex().IsMatch(page.XRobotsTag));

        /// <summary>
        /// Zjistí, zda canonical stránky vede na jinou adresu.
        /// </summary>
        /// <param name="page">Výsledek stránky.</param>
        /// <returns><c>true</c>, když stránka určuje jako kanonickou jinou adresu.</returns>
        private static bool IsCanonicalOther(SeoAuditPage page)
            => page.Canonical != null && !string.Equals(page.Canonical, page.Url, StringComparison.Ordinal);

        /// <summary>
        /// Zjistí, zda adresa odkazuje na stránku samotnou (její adresu nebo canonical).
        /// </summary>
        /// <param name="url">Adresa.</param>
        /// <param name="page">Výsledek stránky.</param>
        /// <returns><c>true</c> pro odkaz na sebe.</returns>
        private static bool IsSelf(string url, SeoAuditPage page)
            => string.Equals(url, page.Url, StringComparison.Ordinal)
                || string.Equals(url, page.Canonical, StringComparison.Ordinal);

        /// <summary>
        /// Podrobnost se stavem cíle (HTTP stav, nebo <c>robots.txt</c>).
        /// </summary>
        /// <param name="target">Cíl.</param>
        /// <returns>Text podrobnosti.</returns>
        private static string StatusDetail(UrlInfo target)
            => target.Status == TargetStatus.Blocked ? "robots.txt" : Number(target.StatusCode);

        /// <summary>
        /// Přidá nález.
        /// </summary>
        /// <param name="issues">Nálezy.</param>
        /// <param name="ruleId">Pravidlo.</param>
        /// <param name="detail">Podrobnost.</param>
        /// <param name="related">Související adresa.</param>
        private static void Add(List<SeoAuditIssue> issues, string ruleId, string? detail = null, string? related = null)
            => issues.Add(new SeoAuditIssue { RuleId = ruleId, Detail = detail, Related = related });

        /// <summary>
        /// Číslo jako text nezávislý na kultuře.
        /// </summary>
        /// <param name="value">Číslo.</param>
        /// <returns>Text.</returns>
        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// Zkrátí dlouhou podrobnost.
        /// </summary>
        /// <param name="value">Text.</param>
        /// <returns>Nejvýše 500 znaků.</returns>
        private static string Clip(string value) => value.Length > 500 ? value[..500] + "…" : value;

        [GeneratedRegex(@"\b(noindex|none)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex NoindexRegex();

        /// <summary>
        /// Stav cíle odkazu.
        /// </summary>
        private enum TargetStatus
        {
            /// <summary>Funkční (2xx).</summary>
            Ok,

            /// <summary>Přesměrování na funkční cíl.</summary>
            Redirect,

            /// <summary>Chyba, nenačteno nebo nefunkční přesměrování.</summary>
            Broken,

            /// <summary>Blokováno v <c>robots.txt</c>.</summary>
            Blocked,
        }

        /// <summary>
        /// Údaje o adrese z prvního průchodu.
        /// </summary>
        /// <param name="Status">Stav cíle.</param>
        /// <param name="StatusCode">HTTP stav.</param>
        /// <param name="IsHtml">Zda jde o HTML stránku.</param>
        /// <param name="Hreflang">Adresy jazykových verzí stránky (jen HTML).</param>
        private sealed record UrlInfo(TargetStatus Status, int StatusCode, bool IsHtml, HashSet<string>? Hreflang);

        /// <summary>
        /// Skupina stránek se stejným textem.
        /// </summary>
        /// <param name="Count">Počet stránek.</param>
        /// <param name="First">První stránka.</param>
        /// <param name="Second">Druhá stránka.</param>
        private sealed record DuplicateGroup(int Count, string First, string? Second);
    }
}
