namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Model formuláře nastavení. Uložený klíč servisního účtu se do formuláře nikdy nevrací.
    /// </summary>
    public class GoogleSearchConsoleSettingsViewModel
    {
        /// <summary>
        /// Zda je modul zapnutý.
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// Property v Search Console: <c>https://example.com/</c> (URL prefix) nebo <c>sc-domain:example.com</c> (doména).
        /// </summary>
        public string? SiteUrl { get; set; }

        /// <summary>
        /// Nově vložený JSON klíč servisního účtu. Prázdná hodnota znamená ponechat uložený klíč.
        /// </summary>
        public string? ServiceAccountKey { get; set; }

        /// <summary>
        /// Zda se má uložený klíč odebrat.
        /// </summary>
        public bool RemoveServiceAccountKey { get; set; }

        /// <summary>
        /// Zobrazované období přehledu ve dnech.
        /// </summary>
        public int DataRetentionDays { get; set; } = GoogleSearchConsoleSettings.DefaultDays;

        /// <summary>
        /// Regulární výraz značkových dotazů (syntaxe RE2); prázdný = bez filtru značky.
        /// </summary>
        public string? BrandRegex { get; set; }

        /// <summary>
        /// Zda je klíč servisního účtu uložen (jen pro zobrazení).
        /// </summary>
        public bool HasStoredKey { get; set; }

        /// <summary>
        /// E-mail servisního účtu z uloženého klíče (jen pro zobrazení).
        /// </summary>
        public string? StoredKeyClientEmail { get; set; }
    }
}
