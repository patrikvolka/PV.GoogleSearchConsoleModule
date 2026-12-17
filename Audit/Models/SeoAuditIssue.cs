namespace PV.GoogleSearchConsoleModule.Audit.Models
{
    /// <summary>
    /// Závažnost pravidla SEO auditu (pořadí = pořadí zobrazení).
    /// </summary>
    public enum SeoAuditSeverity
    {
        /// <summary>Chyba: stránka nefunguje nebo jí vyhledávač nemůže správně zpracovat.</summary>
        Error,

        /// <summary>Varování: problém, který zhoršuje výsledky ve vyhledávání.</summary>
        Warning,

        /// <summary>Upozornění: doporučení nebo stav ke kontrole.</summary>
        Notice,
    }

    /// <summary>
    /// Oblast pravidla SEO auditu (pořadí = pořadí zobrazení).
    /// </summary>
    public enum SeoAuditCategory
    {
        /// <summary>Stav stránek, přesměrování, indexace, sitemapa, canonical, hreflang, zabezpečení.</summary>
        Technical,

        /// <summary>Titulek a meta popis.</summary>
        Meta,

        /// <summary>Nadpisy, obrázky, množství textu, jazyk.</summary>
        Structure,

        /// <summary>Strukturovaná data (JSON-LD).</summary>
        StructuredData,

        /// <summary>Interní odkazy a hloubka prokliku.</summary>
        Links,
    }

    /// <summary>
    /// Nález pravidla SEO auditu u jedné stránky. Závažnost a oblast se berou z katalogu pravidel
    /// (<see cref="Services.SeoAuditRules"/>), takže se v uložených výsledcích nemusí měnit.
    /// </summary>
    public class SeoAuditIssue
    {
        /// <summary>Identifikátor pravidla (<see cref="Services.SeoAuditRules"/>).</summary>
        public string RuleId { get; set; } = string.Empty;

        /// <summary>Podrobnost nálezu (počet, délka, stav, text chyby); význam podle pravidla, bez lokalizace.</summary>
        public string? Detail { get; set; }

        /// <summary>Související adresa (cíl odkazu, canonical, stránka se stejným titulkem…).</summary>
        public string? Related { get; set; }
    }
}
