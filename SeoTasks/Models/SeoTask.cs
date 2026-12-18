using PV.GoogleSearchConsoleModule.Audit.Models;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;

namespace PV.GoogleSearchConsoleModule.SeoTasks.Models
{
    /// <summary>
    /// Odkud problém pochází.
    /// </summary>
    public enum SeoTaskSource
    {
        /// <summary>Nález SEO auditu.</summary>
        Audit = 0,

        /// <summary>Stav indexace v Googlu.</summary>
        Indexing = 1,

        /// <summary>Rychlost stránky (PageSpeed Insights).</summary>
        PageSpeed = 2,
    }

    /// <summary>
    /// Závažnost úkolu (vyšší číslo = závažnější).
    /// </summary>
    public enum SeoTaskSeverity
    {
        /// <summary>Upozornění.</summary>
        Notice = 1,

        /// <summary>Varování.</summary>
        Warning = 2,

        /// <summary>Chyba.</summary>
        Error = 3,
    }

    /// <summary>
    /// Stav úkolu.
    /// </summary>
    public enum SeoTaskStatus
    {
        /// <summary>Otevřený: problém trvá.</summary>
        Open = 0,

        /// <summary>Vyřešený: ručně, nebo automaticky, když problém při přepočtu zmizel.</summary>
        Resolved = 1,

        /// <summary>Ignorovaný: problém se vědomě neřeší, přepočet stav nemění.</summary>
        Ignored = 2,
    }

    /// <summary>
    /// Úkol: jeden problém na jedné stránce ze SEO auditu, indexace nebo měření rychlosti (dokument YesSql,
    /// index <see cref="Indexes.SeoTaskIndex"/>).
    /// </summary>
    public class SeoTask
    {
        /// <summary>Id dokumentu.</summary>
        public long Id { get; set; }

        /// <summary>Stálý klíč problému (hash zdroje, kódu, zařízení a adresy), podle něj se úkol páruje při přepočtu.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Zdroj.</summary>
        public SeoTaskSource Source { get; set; }

        /// <summary>
        /// Kód problému: Id pravidla auditu, nebo kód z <see cref="Services.SeoTaskCodes"/> (indexace, rychlost).
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Adresa stránky.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Název stránky (titulek z auditu, název položky z indexace, název z nastavení rychlosti), nebo <c>null</c>.</summary>
        public string? PageTitle { get; set; }

        /// <summary>Položka obsahu (indexace), nebo <c>null</c>.</summary>
        public string? ContentItemId { get; set; }

        /// <summary>Závažnost.</summary>
        public SeoTaskSeverity Severity { get; set; }

        /// <summary>Nález auditu (podrobnost a související adresa), nebo <c>null</c>.</summary>
        public SeoAuditIssue? AuditIssue { get; set; }

        /// <summary>Běh auditu, ze kterého nález pochází, nebo <c>null</c>.</summary>
        public string? AuditRunId { get; set; }

        /// <summary>Stav pokrytí podle Googlu (indexace), nebo <c>null</c>.</summary>
        public string? CoverageState { get; set; }

        /// <summary>Zařízení (rychlost), nebo <c>null</c>.</summary>
        public PageSpeedStrategy? Strategy { get; set; }

        /// <summary>Skóre výkonu Lighthouse (rychlost), nebo <c>null</c>.</summary>
        public int? PerformanceScore { get; set; }

        /// <summary>Hodnocení Core Web Vitals skutečných návštěvníků (rychlost), nebo <c>null</c>.</summary>
        public string? FieldCategory { get; set; }

        /// <summary>Kliknutí na stránku ve vyhledávání za posledních 28 dní (bez dat Search Console 0).</summary>
        public int Clicks { get; set; }

        /// <summary>Zobrazení stránky ve vyhledávání za posledních 28 dní.</summary>
        public int Impressions { get; set; }

        /// <summary>Dopad: váha závažnosti × návštěvnost stránky (řazení úkolů), viz <see cref="Services.SeoTaskScoring.GetImpact"/>.</summary>
        public int Impact { get; set; }

        /// <summary>Stav.</summary>
        public SeoTaskStatus Status { get; set; }

        /// <summary>Úkol byl označený jako vyřešený, ale přepočet problém našel znovu.</summary>
        public bool Reopened { get; set; }

        /// <summary>Úkol vyřešil přepočet (problém zmizel), ne uživatel.</summary>
        public bool AutoResolved { get; set; }

        /// <summary>Kdy se problém poprvé objevil (UTC).</summary>
        public DateTime FirstSeenUtc { get; set; }

        /// <summary>Kdy byl úkol vyřešen (UTC), nebo <c>null</c>.</summary>
        public DateTime? ResolvedUtc { get; set; }

        /// <summary>Kdy uživatel naposledy změnil stav (UTC), nebo <c>null</c>.</summary>
        public DateTime? StatusChangedUtc { get; set; }

        /// <summary>Kdo naposledy změnil stav, nebo <c>null</c>.</summary>
        public string? StatusChangedBy { get; set; }
    }
}
