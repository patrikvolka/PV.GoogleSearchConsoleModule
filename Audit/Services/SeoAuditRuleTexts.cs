using System.Globalization;
using Microsoft.Extensions.Localization;
using PV.GoogleSearchConsoleModule.Audit.Models;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Lokalizované texty SEO auditu: názvy a doporučení pravidel, oblasti, závažnosti a čitelný popis nálezu.
    /// Podrobnosti nálezů se ukládají bez lokalizace (<see cref="SeoAuditIssue.Detail"/>) a převádí až zde.
    /// </summary>
    public sealed class SeoAuditRuleTexts
    {
        private readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="localizer">Lokalizace.</param>
        public SeoAuditRuleTexts(IStringLocalizer<SeoAuditRuleTexts> localizer)
        {
            S = localizer;
        }

        /// <summary>
        /// Název pravidla.
        /// </summary>
        /// <param name="ruleId">Identifikátor pravidla.</param>
        /// <returns>Název; u neznámého pravidla jeho identifikátor.</returns>
        public string GetName(string ruleId) => ruleId switch
        {
            SeoAuditRules.Http4xx => S["Page not found or client error (4xx)"],
            SeoAuditRules.Http5xx => S["Server error (5xx)"],
            SeoAuditRules.FetchFailed => S["Page could not be loaded"],
            SeoAuditRules.RedirectBroken => S["Broken redirect"],
            SeoAuditRules.RedirectChain => S["Redirect chain"],
            SeoAuditRules.RedirectTemporary => S["Temporary redirect"],
            SeoAuditRules.LinksToBroken => S["Links to broken pages"],
            SeoAuditRules.LinksToRedirect => S["Links to redirected addresses"],
            SeoAuditRules.CanonicalBroken => S["Canonical address does not work"],
            SeoAuditRules.CanonicalOther => S["Canonical address points to another page"],
            SeoAuditRules.Noindex => S["Page excluded from indexing (noindex)"],
            SeoAuditRules.SitemapNoindex => S["Page in the sitemap excluded from indexing"],
            SeoAuditRules.SitemapNonCanonical => S["Non-canonical page in the sitemap"],
            SeoAuditRules.SitemapNotOk => S["Sitemap address does not return a page"],
            SeoAuditRules.SitemapBlocked => S["Sitemap address blocked by robots.txt"],
            SeoAuditRules.MixedContent => S["Mixed content"],
            SeoAuditRules.SlowResponse => S["Slow response"],
            SeoAuditRules.HreflangNoSelf => S["hreflang without self-reference"],
            SeoAuditRules.HreflangNoReturn => S["hreflang without return link"],
            SeoAuditRules.HreflangBroken => S["hreflang to a non-working page"],
            SeoAuditRules.TitleMissing => S["Missing title"],
            SeoAuditRules.TitleTooLong => S["Title too long"],
            SeoAuditRules.TitleTooShort => S["Title too short"],
            SeoAuditRules.TitleDuplicate => S["Duplicate title"],
            SeoAuditRules.DescriptionMissing => S["Missing meta description"],
            SeoAuditRules.DescriptionTooLong => S["Meta description too long"],
            SeoAuditRules.DescriptionTooShort => S["Meta description too short"],
            SeoAuditRules.DescriptionDuplicate => S["Duplicate meta description"],
            SeoAuditRules.H1Missing => S["Missing H1 heading"],
            SeoAuditRules.H1Multiple => S["Multiple H1 headings"],
            SeoAuditRules.HeadingSkip => S["Skipped heading level"],
            SeoAuditRules.ImagesMissingAlt => S["Images without alternative text"],
            SeoAuditRules.ThinContent => S["Little text"],
            SeoAuditRules.LangMissing => S["Missing page language"],
            SeoAuditRules.JsonLdInvalid => S["Invalid JSON-LD"],
            SeoAuditRules.JsonLdMissingRequired => S["Structured data missing required properties"],
            SeoAuditRules.JsonLdMissingRecommended => S["Structured data missing recommended properties"],
            SeoAuditRules.Orphan => S["Orphan page"],
            SeoAuditRules.DeepPage => S["Page deep in the structure"],
            SeoAuditRules.NoOutgoingLinks => S["Page without internal links"],
            _ => ruleId,
        };

        /// <summary>
        /// Vysvětlení a doporučení k pravidlu.
        /// </summary>
        /// <param name="ruleId">Identifikátor pravidla.</param>
        /// <returns>Text; u neznámého pravidla prázdný.</returns>
        public string GetAdvice(string ruleId) => ruleId switch
        {
            SeoAuditRules.Http4xx => S["Fix or remove links to the address, or redirect it to a suitable page. The page where the link was found is shown with the address."],
            SeoAuditRules.Http5xx => S["The page fails on the server. Check the website log and fix the error."],
            SeoAuditRules.FetchFailed => S["The page did not respond in time or the connection failed. Check that the page works and is not too slow."],
            SeoAuditRules.RedirectBroken => S["The redirect leads to an error page, loops or has an invalid target. Point it to a working page."],
            SeoAuditRules.RedirectChain => S["The address redirects several times in a row. Redirect it directly to the final address."],
            SeoAuditRules.RedirectTemporary => S["The address uses a temporary redirect (302, 303 or 307). If the move is permanent, use a 301 redirect so that search engines replace the address with the target."],
            SeoAuditRules.LinksToBroken => S["The page links to addresses that return an error. Fix or remove the links."],
            SeoAuditRules.LinksToRedirect => S["The page links to addresses that redirect. Link directly to the final address."],
            SeoAuditRules.CanonicalBroken => S["The canonical link points to an address that returns an error, redirects or is blocked. Point it to a working page, usually the page itself."],
            SeoAuditRules.CanonicalOther => S["Search engines will index the other page instead of this one. That is correct for duplicates; otherwise change the canonical link to the page itself."],
            SeoAuditRules.Noindex => S["The page asks search engines not to index it. Check that this is intended."],
            SeoAuditRules.SitemapNoindex => S["The sitemap should list only pages meant for search results. Remove the page from the sitemap, or remove noindex."],
            SeoAuditRules.SitemapNonCanonical => S["The sitemap should list only canonical addresses. Replace the address with the canonical one."],
            SeoAuditRules.SitemapNotOk => S["The sitemap contains an address that redirects, returns an error or could not be loaded. List only final working addresses."],
            SeoAuditRules.SitemapBlocked => S["Search engines may not visit an address listed in the sitemap. Allow it in robots.txt, or remove it from the sitemap."],
            SeoAuditRules.MixedContent => S["An HTTPS page loads resources over HTTP. Browsers block them or mark the page as insecure. Change the addresses to https://."],
            SeoAuditRules.SlowResponse => S["The page took more than 2 seconds to load. Slow pages are worse for visitors and for crawling."],
            SeoAuditRules.HreflangNoSelf => S["Language versions should also list the page itself. Add an hreflang link to the page's own address."],
            SeoAuditRules.HreflangNoReturn => S["The linked language version does not link back to this page, so search engines ignore the pair. Add return links."],
            SeoAuditRules.HreflangBroken => S["A language version returns an error, redirects or is blocked. Link to the working final address."],
            SeoAuditRules.TitleMissing => S["Add a unique title that describes the page content. It is shown as the headline in search results."],
            SeoAuditRules.TitleTooLong => S["Titles longer than about 60 characters are cut off in search results. Shorten the title and put the important words first."],
            SeoAuditRules.TitleTooShort => S["A short title does not describe the page well. Extend it to 30–60 characters."],
            SeoAuditRules.TitleDuplicate => S["Several pages have the same title, so search engines and visitors cannot tell them apart. Give each page a unique title."],
            SeoAuditRules.DescriptionMissing => S["Without a description, search engines choose text from the page. Write a description of 70–160 characters that invites a click."],
            SeoAuditRules.DescriptionTooLong => S["Descriptions longer than about 160 characters are cut off in search results."],
            SeoAuditRules.DescriptionTooShort => S["A short description does not use the space in search results. Extend it to 70–160 characters."],
            SeoAuditRules.DescriptionDuplicate => S["Several pages have the same description. Write a unique description for each page."],
            SeoAuditRules.H1Missing => S["Each page should have one main H1 heading that describes its content."],
            SeoAuditRules.H1Multiple => S["The page has more than one H1 heading. Usually one main heading is enough, use H2 for the others."],
            SeoAuditRules.HeadingSkip => S["Headings skip a level (for example H2 followed by H4). Keep the order H1, H2, H3… for accessibility and clarity."],
            SeoAuditRules.ImagesMissingAlt => S["Add the alt attribute describing the image. Decorative images get an empty alt=\"\"."],
            SeoAuditRules.ThinContent => S["The page has less than 200 words. Pages with little content rarely rank well; extend the text or merge the page with a related one."],
            SeoAuditRules.LangMissing => S["The html element has no lang attribute. Add the page language (for example lang=\"cs\")."],
            SeoAuditRules.JsonLdInvalid => S["A structured data block is not valid JSON, so search engines ignore it. Fix the syntax and check the page in the Rich Results Test."],
            SeoAuditRules.JsonLdMissingRequired => S["Without the required properties, the type cannot be shown as a rich result. Add the listed properties."],
            SeoAuditRules.JsonLdMissingRecommended => S["Adding the recommended properties improves how the result can be shown."],
            SeoAuditRules.Orphan => S["No crawled page links to this page, it is only in the sitemap. Link to it from related pages or the menu."],
            SeoAuditRules.DeepPage => S["The page is more than 3 clicks away from the start page. Important pages should be reachable within 3 clicks."],
            SeoAuditRules.NoOutgoingLinks => S["The page does not link to any other page of the website. Add links to related pages."],
            _ => string.Empty,
        };

        /// <summary>
        /// Název oblasti.
        /// </summary>
        /// <param name="category">Oblast.</param>
        /// <returns>Název.</returns>
        public string GetCategoryName(SeoAuditCategory category) => category switch
        {
            SeoAuditCategory.Technical => S["Technical"],
            SeoAuditCategory.Meta => S["Title and description"],
            SeoAuditCategory.Structure => S["Content structure"],
            SeoAuditCategory.StructuredData => S["Structured data"],
            SeoAuditCategory.Links => S["Internal links"],
            _ => category.ToString(),
        };

        /// <summary>
        /// Název závažnosti.
        /// </summary>
        /// <param name="severity">Závažnost.</param>
        /// <returns>Název.</returns>
        public string GetSeverityName(SeoAuditSeverity severity) => severity switch
        {
            SeoAuditSeverity.Error => S["Error"],
            SeoAuditSeverity.Warning => S["Warning"],
            _ => S["Notice"],
        };

        /// <summary>
        /// Třída Bootstrap odznaku závažnosti.
        /// </summary>
        /// <param name="severity">Závažnost.</param>
        /// <returns>Třídy CSS.</returns>
        public static string GetSeverityCss(SeoAuditSeverity? severity) => severity switch
        {
            SeoAuditSeverity.Error => "text-bg-danger",
            SeoAuditSeverity.Warning => "text-bg-warning",
            _ => "text-bg-info",
        };

        /// <summary>
        /// Popisek související adresy nálezu.
        /// </summary>
        /// <param name="ruleId">Identifikátor pravidla.</param>
        /// <returns>Popisek.</returns>
        public string GetRelatedLabel(string ruleId) => ruleId switch
        {
            SeoAuditRules.Http4xx or SeoAuditRules.Http5xx or SeoAuditRules.FetchFailed => S["Found on"],
            SeoAuditRules.RedirectBroken or SeoAuditRules.RedirectChain or SeoAuditRules.RedirectTemporary or SeoAuditRules.SitemapNotOk => S["Target"],
            SeoAuditRules.CanonicalBroken or SeoAuditRules.CanonicalOther or SeoAuditRules.SitemapNonCanonical => S["Canonical"],
            SeoAuditRules.TitleDuplicate or SeoAuditRules.DescriptionDuplicate => S["Also on"],
            _ => S["For example"],
        };

        /// <summary>
        /// Čitelný popis podrobnosti nálezu.
        /// </summary>
        /// <param name="issue">Nález.</param>
        /// <returns>Text, nebo prázdný text bez podrobnosti.</returns>
        public string DescribeDetail(SeoAuditIssue issue)
        {
            ArgumentNullException.ThrowIfNull(issue);
            var detail = issue.Detail;
            if (string.IsNullOrEmpty(detail))
            {
                return string.Empty;
            }

            var number = int.TryParse(detail, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : (int?)null;

            return issue.RuleId switch
            {
                SeoAuditRules.Http4xx or SeoAuditRules.Http5xx or SeoAuditRules.RedirectTemporary or SeoAuditRules.SitemapNotOk
                    => number is { } status ? S["Status {0}", status] : GetErrorText(detail),
                SeoAuditRules.FetchFailed => GetErrorText(detail),
                SeoAuditRules.RedirectBroken or SeoAuditRules.CanonicalBroken
                    => detail == "robots.txt" ? S["The target is blocked by robots.txt."]
                        : number is { } target ? S["The target returns status {0}.", target] : GetErrorText(detail),
                SeoAuditRules.RedirectChain => S["{0} redirects in a row", n],
                SeoAuditRules.LinksToBroken or SeoAuditRules.LinksToRedirect => S["{0} links", n],
                SeoAuditRules.MixedContent => S["{0} resources over HTTP", n],
                SeoAuditRules.SlowResponse => S["{0} ms", n],
                SeoAuditRules.HreflangNoReturn or SeoAuditRules.HreflangBroken => S["{0} language versions", n],
                SeoAuditRules.TitleTooLong or SeoAuditRules.TitleTooShort or SeoAuditRules.DescriptionTooLong or SeoAuditRules.DescriptionTooShort
                    => S["{0} characters", n],
                SeoAuditRules.TitleDuplicate or SeoAuditRules.DescriptionDuplicate => S["Same text on {0} pages", n],
                SeoAuditRules.H1Multiple => S["{0} H1 headings", n],
                SeoAuditRules.ThinContent => S["{0} words", n],
                SeoAuditRules.DeepPage => S["{0} clicks from the start page", n],
                SeoAuditRules.ImagesMissingAlt when detail.Split('/') is [var missing, var total]
                    => S["{0} of {1} images", missing, total],
                _ => detail,
            };
        }

        /// <summary>
        /// Text chyby načtení stránky (crawler ukládá anglické kódy chyb).
        /// </summary>
        /// <param name="error">Kód nebo text chyby.</param>
        /// <returns>Lokalizovaný text.</returns>
        public string GetErrorText(string? error) => error switch
        {
            null or "" => string.Empty,
            "Timeout" => S["The page did not respond in time."],
            "Too many redirects" => S["Too many redirects."],
            "Invalid redirect location" => S["Invalid redirect target."],
            _ => error,
        };
    }
}
