using System.ComponentModel.DataAnnotations;

namespace PV.GoogleSearchConsoleModule.PageSpeed.Models
{
    /// <summary>
    /// Nastavení měření rychlosti stránek (PageSpeed Insights API), uložené v nastavení webu (site settings).
    /// </summary>
    public class PageSpeedSettings
    {
        /// <summary>Kolik stránek jde nejvýše měřit (každá se měří pro mobil i počítač).</summary>
        public const int MaxPages = 20;

        /// <summary>Nejdelší interval automatického měření (dny).</summary>
        public const int MaxScheduleDays = 30;

        /// <summary>Nejkratší doba uchování výsledků (dny).</summary>
        public const int MinKeepDays = 30;

        /// <summary>Nejdelší doba uchování výsledků (dny).</summary>
        public const int MaxKeepDays = 730;

        /// <summary>
        /// API klíč Google Cloud pro PageSpeed Insights API, v úložišti zašifrovaný (prefix <c>protected:</c>).
        /// Bez klíče API funguje jen s velmi nízkým limitem dotazů.
        /// </summary>
        public string? ApiKey { get; set; }

        /// <summary>
        /// Měřené stránky, jedna na řádek: adresa, nebo <c>Název | adresa</c>. Adresa může být absolutní, nebo cesta
        /// od kořene webu (<c>/blog</c>). Prázdné = jen domovská stránka.
        /// </summary>
        public string? Pages { get; set; }

        /// <summary>Po kolika dnech měřit automaticky; 0 = jen ručně.</summary>
        public int ScheduleDays { get; set; } = 7;

        /// <summary>Jak dlouho se uchovávají výsledky měření (dny).</summary>
        public int KeepDays { get; set; } = 400;
    }

    /// <summary>
    /// Formulář nastavení měření rychlosti stránek.
    /// </summary>
    public class PageSpeedSettingsViewModel
    {
        /// <summary>Nově zadaný API klíč; prázdné = ponechat uložený.</summary>
        public string? ApiKey { get; set; }

        /// <summary>Zda je uložený API klíč (klíč samotný se do formuláře nevrací).</summary>
        public bool HasStoredKey { get; set; }

        /// <summary>Odebrat uložený API klíč.</summary>
        public bool RemoveApiKey { get; set; }

        /// <inheritdoc cref="PageSpeedSettings.Pages"/>
        public string? Pages { get; set; }

        /// <inheritdoc cref="PageSpeedSettings.ScheduleDays"/>
        [Range(0, PageSpeedSettings.MaxScheduleDays)]
        public int ScheduleDays { get; set; }

        /// <inheritdoc cref="PageSpeedSettings.KeepDays"/>
        [Range(PageSpeedSettings.MinKeepDays, PageSpeedSettings.MaxKeepDays)]
        public int KeepDays { get; set; }

        /// <summary>Základní URL webu z obecného nastavení (nápověda pro cesty od kořene).</summary>
        public string? SiteBaseUrl { get; set; }
    }
}
