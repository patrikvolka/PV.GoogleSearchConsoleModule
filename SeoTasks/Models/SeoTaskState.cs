namespace PV.GoogleSearchConsoleModule.SeoTasks.Models
{
    /// <summary>
    /// Stav SEO úkolů: poslední přepočet, SEO skóre a jeho složky a historie skóre (jediný dokument YesSql bez indexu).
    /// </summary>
    public class SeoTaskState
    {
        /// <summary>Kolik bodů historie skóre se nejvýše uchovává (jeden za den).</summary>
        public const int MaxHistory = 180;

        /// <summary>Id dokumentu.</summary>
        public long Id { get; set; }

        /// <summary>Kdy proběhl poslední přepočet (UTC), nebo <c>null</c>.</summary>
        public DateTime? LastRefreshUtc { get; set; }

        /// <summary>Souhrnné SEO skóre 0–100, nebo <c>null</c>, když není k dispozici žádný zdroj.</summary>
        public int? Score { get; set; }

        /// <summary>Skóre posledního vyhodnoceného SEO auditu, nebo <c>null</c>.</summary>
        public int? AuditScore { get; set; }

        /// <summary>Kdy začal běh auditu, ze kterého skóre pochází (UTC), nebo <c>null</c>.</summary>
        public DateTime? AuditRunUtc { get; set; }

        /// <summary>Podíl zkontrolovaných stránek v indexu Google v procentech, nebo <c>null</c>.</summary>
        public int? IndexedPercent { get; set; }

        /// <summary>Počet zkontrolovaných stránek, ze kterých se počítá <see cref="IndexedPercent"/>.</summary>
        public int IndexingInspected { get; set; }

        /// <summary>Skóre rychlosti 0–100 (Core Web Vitals, bez nich skóre Lighthouse), nebo <c>null</c>.</summary>
        public int? SpeedScore { get; set; }

        /// <summary>Počet měření (stránka × zařízení), ze kterých se počítá <see cref="SpeedScore"/>.</summary>
        public int SpeedMeasured { get; set; }

        /// <summary>Zda se při přepočtu načetla návštěvnost stránek ze Search Console.</summary>
        public bool TrafficLoaded { get; set; }

        /// <summary>Zda načtení návštěvnosti selhalo (Search Console je nastavená, ale dotaz skončil chybou).</summary>
        public bool TrafficFailed { get; set; }

        /// <summary>Historie skóre od nejstaršího, jeden bod za den.</summary>
        public List<SeoScorePoint> History { get; set; } = [];

        /// <summary>Kdy se naposledy odeslal týdenní e-mail (UTC), nebo <c>null</c>.</summary>
        public DateTime? LastEmailUtc { get; set; }

        /// <summary>Kdy se naposledy zkusil odeslat týdenní e-mail (UTC), i neúspěšně; brání opakování každou hodinu.</summary>
        public DateTime? LastEmailAttemptUtc { get; set; }

        /// <summary>Chyba posledního odeslání týdenního e-mailu, nebo <c>null</c>.</summary>
        public string? LastEmailError { get; set; }
    }

    /// <summary>
    /// Bod historie SEO skóre.
    /// </summary>
    public class SeoScorePoint
    {
        /// <summary>Den (UTC, bez času).</summary>
        public DateTime DateUtc { get; set; }

        /// <summary>Skóre 0–100.</summary>
        public int Score { get; set; }
    }
}
