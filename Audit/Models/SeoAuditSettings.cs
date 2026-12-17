using System.ComponentModel.DataAnnotations;

namespace PV.GoogleSearchConsoleModule.Audit.Models
{
    /// <summary>
    /// Nastavení SEO auditu webu, uložené v nastavení webu (site settings).
    /// </summary>
    public class SeoAuditSettings
    {
        /// <summary>Nejmenší počet procházených stránek.</summary>
        public const int MinPages = 10;

        /// <summary>Největší počet procházených stránek.</summary>
        public const int MaxPagesLimit = 5000;

        /// <summary>Největší hloubka prokliku od úvodní stránky.</summary>
        public const int MaxDepthLimit = 50;

        /// <summary>Nejmenší prodleva mezi požadavky (ms), aby audit nezatížil web.</summary>
        public const int MinDelayMs = 100;

        /// <summary>Největší prodleva mezi požadavky (ms).</summary>
        public const int MaxDelayMs = 10_000;

        /// <summary>Největší interval automatického spouštění (dny).</summary>
        public const int MaxScheduleDays = 30;

        /// <summary>Největší počet uchovávaných běhů.</summary>
        public const int MaxKeepRuns = 20;

        /// <summary>
        /// Adresa, od které audit začíná (obvykle domovská stránka). Prázdná = základní URL webu z nastavení OrchardCore.
        /// </summary>
        public string? StartUrl { get; set; }

        /// <summary>Zda brát adresy i ze sitemapy.</summary>
        public bool UseSitemap { get; set; } = true;

        /// <summary>
        /// Adresa sitemapy. Prázdná = sitemapy z <c>robots.txt</c>, jinak <c>/sitemap.xml</c>.
        /// </summary>
        public string? SitemapUrl { get; set; }

        /// <summary>Zda procházet odkazy na nalezených stránkách.</summary>
        public bool FollowLinks { get; set; } = true;

        /// <summary>Nejvyšší počet procházených adres v jednom běhu.</summary>
        public int MaxPages { get; set; } = 500;

        /// <summary>Nejvyšší hloubka prokliku od úvodní stránky.</summary>
        public int MaxDepth { get; set; } = 10;

        /// <summary>Prodleva mezi požadavky (ms).</summary>
        public int DelayMs { get; set; } = 500;

        /// <summary>Interval automatického spouštění ve dnech; 0 = jen ručně.</summary>
        public int ScheduleDays { get; set; }

        /// <summary>Počet uchovávaných běhů; starší se smažou i s výsledky.</summary>
        public int KeepRuns { get; set; } = 5;
    }

    /// <summary>
    /// Formulář nastavení SEO auditu.
    /// </summary>
    public class SeoAuditSettingsViewModel
    {
        /// <inheritdoc cref="SeoAuditSettings.StartUrl"/>
        public string? StartUrl { get; set; }

        /// <inheritdoc cref="SeoAuditSettings.UseSitemap"/>
        public bool UseSitemap { get; set; }

        /// <inheritdoc cref="SeoAuditSettings.SitemapUrl"/>
        public string? SitemapUrl { get; set; }

        /// <inheritdoc cref="SeoAuditSettings.FollowLinks"/>
        public bool FollowLinks { get; set; }

        /// <inheritdoc cref="SeoAuditSettings.MaxPages"/>
        [Range(SeoAuditSettings.MinPages, SeoAuditSettings.MaxPagesLimit)]
        public int MaxPages { get; set; }

        /// <inheritdoc cref="SeoAuditSettings.MaxDepth"/>
        [Range(1, SeoAuditSettings.MaxDepthLimit)]
        public int MaxDepth { get; set; }

        /// <inheritdoc cref="SeoAuditSettings.DelayMs"/>
        [Range(SeoAuditSettings.MinDelayMs, SeoAuditSettings.MaxDelayMs)]
        public int DelayMs { get; set; }

        /// <inheritdoc cref="SeoAuditSettings.ScheduleDays"/>
        [Range(0, SeoAuditSettings.MaxScheduleDays)]
        public int ScheduleDays { get; set; }

        /// <inheritdoc cref="SeoAuditSettings.KeepRuns"/>
        [Range(1, SeoAuditSettings.MaxKeepRuns)]
        public int KeepRuns { get; set; }

        /// <summary>Základní URL webu z nastavení OrchardCore (nápověda u prázdné úvodní adresy).</summary>
        public string? SiteBaseUrl { get; set; }
    }
}
