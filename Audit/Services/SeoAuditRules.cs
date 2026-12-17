using PV.GoogleSearchConsoleModule.Audit.Models;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Pravidlo SEO auditu.
    /// </summary>
    /// <param name="Id">Identifikátor (ukládá se do výsledků, neměnit).</param>
    /// <param name="Category">Oblast.</param>
    /// <param name="Severity">Závažnost.</param>
    public sealed record SeoAuditRule(string Id, SeoAuditCategory Category, SeoAuditSeverity Severity);

    /// <summary>
    /// Katalog pravidel SEO auditu a jejich prahů. Názvy a doporučení pravidel jsou v <see cref="SeoAuditRuleTexts"/>.
    /// Identifikátory se ukládají do výsledků, proto se nesmí měnit; závažnost a oblast se měnit mohou.
    /// </summary>
    public static class SeoAuditRules
    {
        /// <summary>Stav 4xx.</summary>
        public const string Http4xx = "http-4xx";

        /// <summary>Stav 5xx.</summary>
        public const string Http5xx = "http-5xx";

        /// <summary>Adresu se nepodařilo načíst.</summary>
        public const string FetchFailed = "fetch-failed";

        /// <summary>Přesměrování vede na chybu, zacyklí se nebo má neplatný cíl.</summary>
        public const string RedirectBroken = "redirect-broken";

        /// <summary>Řetězec přesměrování.</summary>
        public const string RedirectChain = "redirect-chain";

        /// <summary>Dočasné přesměrování.</summary>
        public const string RedirectTemporary = "redirect-temporary";

        /// <summary>Odkazy na nefunkční adresy.</summary>
        public const string LinksToBroken = "links-to-broken";

        /// <summary>Odkazy na přesměrované adresy.</summary>
        public const string LinksToRedirect = "links-to-redirect";

        /// <summary>Canonical na nefunkční adresu.</summary>
        public const string CanonicalBroken = "canonical-broken";

        /// <summary>Canonical na jinou stránku.</summary>
        public const string CanonicalOther = "canonical-other";

        /// <summary>Stránka s <c>noindex</c>.</summary>
        public const string Noindex = "noindex";

        /// <summary>Stránka s <c>noindex</c> ve sitemapě.</summary>
        public const string SitemapNoindex = "sitemap-noindex";

        /// <summary>Nekanonická stránka ve sitemapě.</summary>
        public const string SitemapNonCanonical = "sitemap-non-canonical";

        /// <summary>Adresa ze sitemapy nevrací stránku (přesměrování, chyba, jiný typ).</summary>
        public const string SitemapNotOk = "sitemap-not-ok";

        /// <summary>Adresa ze sitemapy blokovaná v <c>robots.txt</c>.</summary>
        public const string SitemapBlocked = "sitemap-blocked";

        /// <summary>Smíšený obsah.</summary>
        public const string MixedContent = "mixed-content";

        /// <summary>Pomalá odpověď.</summary>
        public const string SlowResponse = "slow-response";

        /// <summary>hreflang bez odkazu na sebe.</summary>
        public const string HreflangNoSelf = "hreflang-no-self";

        /// <summary>hreflang bez zpětného odkazu.</summary>
        public const string HreflangNoReturn = "hreflang-no-return";

        /// <summary>hreflang na nefunkční adresu.</summary>
        public const string HreflangBroken = "hreflang-broken";

        /// <summary>Chybí titulek.</summary>
        public const string TitleMissing = "title-missing";

        /// <summary>Dlouhý titulek.</summary>
        public const string TitleTooLong = "title-too-long";

        /// <summary>Krátký titulek.</summary>
        public const string TitleTooShort = "title-too-short";

        /// <summary>Duplicitní titulek.</summary>
        public const string TitleDuplicate = "title-duplicate";

        /// <summary>Chybí meta popis.</summary>
        public const string DescriptionMissing = "description-missing";

        /// <summary>Dlouhý meta popis.</summary>
        public const string DescriptionTooLong = "description-too-long";

        /// <summary>Krátký meta popis.</summary>
        public const string DescriptionTooShort = "description-too-short";

        /// <summary>Duplicitní meta popis.</summary>
        public const string DescriptionDuplicate = "description-duplicate";

        /// <summary>Chybí H1.</summary>
        public const string H1Missing = "h1-missing";

        /// <summary>Více H1.</summary>
        public const string H1Multiple = "h1-multiple";

        /// <summary>Přeskočená úroveň nadpisu.</summary>
        public const string HeadingSkip = "heading-skip";

        /// <summary>Obrázky bez <c>alt</c>.</summary>
        public const string ImagesMissingAlt = "images-missing-alt";

        /// <summary>Málo textu.</summary>
        public const string ThinContent = "thin-content";

        /// <summary>Chybí jazyk stránky.</summary>
        public const string LangMissing = "lang-missing";

        /// <summary>Neplatný JSON-LD.</summary>
        public const string JsonLdInvalid = "jsonld-invalid";

        /// <summary>Chybí povinné vlastnosti strukturovaných dat.</summary>
        public const string JsonLdMissingRequired = "jsonld-missing-required";

        /// <summary>Chybí doporučené vlastnosti strukturovaných dat.</summary>
        public const string JsonLdMissingRecommended = "jsonld-missing-recommended";

        /// <summary>Sirotek: na stránku neodkazuje žádná procházená stránka.</summary>
        public const string Orphan = "orphan";

        /// <summary>Stránka hluboko ve struktuře.</summary>
        public const string DeepPage = "deep-page";

        /// <summary>Stránka bez interních odkazů.</summary>
        public const string NoOutgoingLinks = "no-outgoing-links";

        /// <summary>Nejdelší titulek, který se ve výsledcích obvykle nezkrátí (znaky).</summary>
        public const int TitleMaxLength = 60;

        /// <summary>Nejkratší doporučený titulek (znaky).</summary>
        public const int TitleMinLength = 30;

        /// <summary>Nejdelší meta popis, který se ve výsledcích obvykle nezkrátí (znaky).</summary>
        public const int DescriptionMaxLength = 160;

        /// <summary>Nejkratší doporučený meta popis (znaky).</summary>
        public const int DescriptionMinLength = 70;

        /// <summary>Hranice tenkého obsahu (slova).</summary>
        public const int ThinContentWords = 200;

        /// <summary>Hranice pomalé odpovědi (ms).</summary>
        public const int SlowResponseMs = 2000;

        /// <summary>Největší doporučená hloubka prokliku.</summary>
        public const int MaxRecommendedDepth = 3;

        /// <summary>Srážka ze skóre stránky za chybu.</summary>
        public const int ErrorPenalty = 25;

        /// <summary>Srážka ze skóre stránky za varování.</summary>
        public const int WarningPenalty = 8;

        /// <summary>Srážka ze skóre stránky za upozornění.</summary>
        public const int NoticePenalty = 2;

        /// <summary>Všechna pravidla v pořadí zobrazení v rámci oblasti.</summary>
        public static IReadOnlyList<SeoAuditRule> All { get; } =
        [
            new(Http4xx, SeoAuditCategory.Technical, SeoAuditSeverity.Error),
            new(Http5xx, SeoAuditCategory.Technical, SeoAuditSeverity.Error),
            new(FetchFailed, SeoAuditCategory.Technical, SeoAuditSeverity.Error),
            new(RedirectBroken, SeoAuditCategory.Technical, SeoAuditSeverity.Error),
            new(LinksToBroken, SeoAuditCategory.Technical, SeoAuditSeverity.Error),
            new(CanonicalBroken, SeoAuditCategory.Technical, SeoAuditSeverity.Error),
            new(RedirectChain, SeoAuditCategory.Technical, SeoAuditSeverity.Warning),
            new(SitemapNotOk, SeoAuditCategory.Technical, SeoAuditSeverity.Warning),
            new(SitemapBlocked, SeoAuditCategory.Technical, SeoAuditSeverity.Warning),
            new(SitemapNoindex, SeoAuditCategory.Technical, SeoAuditSeverity.Warning),
            new(SitemapNonCanonical, SeoAuditCategory.Technical, SeoAuditSeverity.Warning),
            new(MixedContent, SeoAuditCategory.Technical, SeoAuditSeverity.Warning),
            new(HreflangNoReturn, SeoAuditCategory.Technical, SeoAuditSeverity.Warning),
            new(HreflangBroken, SeoAuditCategory.Technical, SeoAuditSeverity.Warning),
            new(RedirectTemporary, SeoAuditCategory.Technical, SeoAuditSeverity.Notice),
            new(LinksToRedirect, SeoAuditCategory.Technical, SeoAuditSeverity.Notice),
            new(CanonicalOther, SeoAuditCategory.Technical, SeoAuditSeverity.Notice),
            new(Noindex, SeoAuditCategory.Technical, SeoAuditSeverity.Notice),
            new(SlowResponse, SeoAuditCategory.Technical, SeoAuditSeverity.Notice),
            new(HreflangNoSelf, SeoAuditCategory.Technical, SeoAuditSeverity.Notice),

            new(TitleMissing, SeoAuditCategory.Meta, SeoAuditSeverity.Error),
            new(TitleTooLong, SeoAuditCategory.Meta, SeoAuditSeverity.Warning),
            new(TitleDuplicate, SeoAuditCategory.Meta, SeoAuditSeverity.Warning),
            new(DescriptionMissing, SeoAuditCategory.Meta, SeoAuditSeverity.Warning),
            new(DescriptionDuplicate, SeoAuditCategory.Meta, SeoAuditSeverity.Warning),
            new(TitleTooShort, SeoAuditCategory.Meta, SeoAuditSeverity.Notice),
            new(DescriptionTooLong, SeoAuditCategory.Meta, SeoAuditSeverity.Notice),
            new(DescriptionTooShort, SeoAuditCategory.Meta, SeoAuditSeverity.Notice),

            new(H1Missing, SeoAuditCategory.Structure, SeoAuditSeverity.Warning),
            new(ImagesMissingAlt, SeoAuditCategory.Structure, SeoAuditSeverity.Warning),
            new(H1Multiple, SeoAuditCategory.Structure, SeoAuditSeverity.Notice),
            new(HeadingSkip, SeoAuditCategory.Structure, SeoAuditSeverity.Notice),
            new(ThinContent, SeoAuditCategory.Structure, SeoAuditSeverity.Notice),
            new(LangMissing, SeoAuditCategory.Structure, SeoAuditSeverity.Notice),

            new(JsonLdInvalid, SeoAuditCategory.StructuredData, SeoAuditSeverity.Error),
            new(JsonLdMissingRequired, SeoAuditCategory.StructuredData, SeoAuditSeverity.Warning),
            new(JsonLdMissingRecommended, SeoAuditCategory.StructuredData, SeoAuditSeverity.Notice),

            new(Orphan, SeoAuditCategory.Links, SeoAuditSeverity.Warning),
            new(DeepPage, SeoAuditCategory.Links, SeoAuditSeverity.Notice),
            new(NoOutgoingLinks, SeoAuditCategory.Links, SeoAuditSeverity.Notice),
        ];

        private static readonly Dictionary<string, SeoAuditRule> _byId = All.ToDictionary(r => r.Id, StringComparer.Ordinal);

        /// <summary>
        /// Najde pravidlo podle identifikátoru.
        /// </summary>
        /// <param name="id">Identifikátor.</param>
        /// <returns>Pravidlo, nebo <c>null</c> (neznámé, např. z novější verze modulu).</returns>
        public static SeoAuditRule? Find(string? id)
            => id != null && _byId.TryGetValue(id, out var rule) ? rule : null;

        /// <summary>
        /// Spočítá skóre stránky z jejích nálezů.
        /// </summary>
        /// <param name="issues">Nálezy stránky.</param>
        /// <returns>Skóre 0–100.</returns>
        public static int ComputePageScore(IEnumerable<SeoAuditIssue> issues)
        {
            var score = 100;
            foreach (var issue in issues)
            {
                score -= Find(issue.RuleId)?.Severity switch
                {
                    SeoAuditSeverity.Error => ErrorPenalty,
                    SeoAuditSeverity.Warning => WarningPenalty,
                    SeoAuditSeverity.Notice => NoticePenalty,
                    _ => 0,
                };
            }

            return Math.Max(0, score);
        }
    }
}
