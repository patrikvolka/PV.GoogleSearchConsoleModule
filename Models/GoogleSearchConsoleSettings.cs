namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Nastavení modulu uložené v nastavení webu.
    /// </summary>
    public class GoogleSearchConsoleSettings
    {
        /// <summary>
        /// Nejmenší povolené zobrazované období (dny).
        /// </summary>
        public const int MinDays = 7;

        /// <summary>
        /// Největší povolené zobrazované období (dny). Search Console uchovává data 16 měsíců.
        /// </summary>
        public const int MaxDays = 480;

        /// <summary>
        /// Výchozí zobrazované období (dny).
        /// </summary>
        public const int DefaultDays = 30;

        /// <summary>
        /// JSON klíč servisního účtu. V úložišti je zašifrovaný (prefix <c>protected:</c>),
        /// <see cref="Services.IGoogleSearchConsoleSettingsService.GetSettingsAsync"/> ho vrací dešifrovaný.
        /// </summary>
        public string? ServiceAccountKey { get; set; }

        /// <summary>
        /// Property v Search Console: <c>https://example.com/</c> (URL prefix) nebo <c>sc-domain:example.com</c> (doména).
        /// </summary>
        public string? SiteUrl { get; set; }

        /// <summary>
        /// Zda je modul zapnutý.
        /// </summary>
        public bool IsEnabled { get; set; } = false;

        /// <summary>
        /// Zobrazované období přehledu ve dnech (<see cref="MinDays"/>–<see cref="MaxDays"/>).
        /// Název vlastnosti zůstal kvůli kompatibilitě s uloženým nastavením; modul žádná data neuchovává.
        /// </summary>
        public int DataRetentionDays { get; set; } = DefaultDays;

        /// <summary>
        /// Největší délka regulárního výrazu značky.
        /// </summary>
        public const int MaxBrandRegexLength = 4096;

        /// <summary>
        /// Regulární výraz (syntaxe RE2) pro značkové dotazy, např. <c>(?i)firma|firma\.cz</c>; prázdný = filtr
        /// značky se nenabízí.
        /// </summary>
        public string? BrandRegex { get; set; }
    }
}
