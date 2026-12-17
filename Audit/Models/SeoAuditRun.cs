namespace PV.GoogleSearchConsoleModule.Audit.Models
{
    /// <summary>
    /// Stav běhu SEO auditu.
    /// </summary>
    public enum SeoAuditRunStatus
    {
        /// <summary>Běh právě probíhá.</summary>
        Running,

        /// <summary>Běh doběhl.</summary>
        Completed,

        /// <summary>Běh zrušil uživatel.</summary>
        Cancelled,

        /// <summary>Běh skončil chybou.</summary>
        Failed,

        /// <summary>Běh přerušilo vypnutí nebo restart aplikace.</summary>
        Interrupted,
    }

    /// <summary>
    /// Co běh spustilo.
    /// </summary>
    public enum SeoAuditTrigger
    {
        /// <summary>Uživatel tlačítkem v administraci.</summary>
        Manual,

        /// <summary>Plán z nastavení.</summary>
        Scheduled,
    }

    /// <summary>
    /// Jeden běh SEO auditu (dokument YesSql). Výsledky stránek jsou samostatné dokumenty <see cref="SeoAuditPage"/>.
    /// </summary>
    public class SeoAuditRun
    {
        /// <summary>
        /// Id dokumentu YesSql (vyplňuje YesSql). Nutné: běh se ukládá opakovaně i po <c>SaveChangesAsync</c>, kdy už
        /// ho session nesleduje; bez Id by YesSql každé uložení vložil jako nový dokument.
        /// </summary>
        public long Id { get; set; }

        /// <summary>Identifikátor běhu (26 znaků).</summary>
        public string RunId { get; set; } = string.Empty;

        /// <summary>Stav.</summary>
        public SeoAuditRunStatus Status { get; set; }

        /// <summary>Co běh spustilo.</summary>
        public SeoAuditTrigger Trigger { get; set; }

        /// <summary>Uživatel, který běh spustil (u ručního spuštění).</summary>
        public string? StartedBy { get; set; }

        /// <summary>Začátek běhu (UTC).</summary>
        public DateTime StartedUtc { get; set; }

        /// <summary>Konec běhu (UTC).</summary>
        public DateTime? FinishedUtc { get; set; }

        /// <summary>Úvodní adresa.</summary>
        public string StartUrl { get; set; } = string.Empty;

        /// <summary>HTTP stav <c>robots.txt</c>; 0 = nepodařilo se načíst.</summary>
        public int RobotsStatusCode { get; set; }

        /// <summary>Počet adres nalezených ve sitemapě (jen z webu).</summary>
        public int SitemapUrls { get; set; }

        /// <summary>Počet zpracovaných adres.</summary>
        public int PagesCrawled { get; set; }

        /// <summary>Počet adres, které <c>robots.txt</c> zakazuje procházet.</summary>
        public int PagesBlocked { get; set; }

        /// <summary>Počet adres s chybou (stav 4xx, 5xx nebo chyba spojení).</summary>
        public int PagesWithErrors { get; set; }

        /// <summary>Zda běh skončil na limitu počtu stránek dřív, než prošel všechny nalezené adresy.</summary>
        public bool LimitReached { get; set; }

        /// <summary>Popis chyby, pokud běh selhal.</summary>
        public string? Error { get; set; }

        /// <summary>Čas vyhodnocení pravidel (UTC); <c>null</c> = výsledky zatím nejsou vyhodnocené.</summary>
        public DateTime? AnalyzedUtc { get; set; }

        /// <summary>Skóre webu 0–100 (průměr skóre hodnocených stránek); <c>null</c> = nevyhodnoceno.</summary>
        public int? Score { get; set; }

        /// <summary>Počet nálezů se závažností chyba.</summary>
        public int Errors { get; set; }

        /// <summary>Počet nálezů se závažností varování.</summary>
        public int Warnings { get; set; }

        /// <summary>Počet nálezů se závažností upozornění.</summary>
        public int Notices { get; set; }

        /// <summary>Počet stránek s nálezem podle identifikátoru pravidla.</summary>
        public Dictionary<string, int> RuleCounts { get; set; } = [];
    }
}
