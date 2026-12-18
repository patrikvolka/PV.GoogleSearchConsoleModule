using System.ComponentModel.DataAnnotations;

namespace PV.GoogleSearchConsoleModule.Indexing.Models
{
    /// <summary>
    /// Nastavení kontroly indexace (URL Inspection API), uložené v nastavení webu (site settings).
    /// </summary>
    public class IndexingSettings
    {
        /// <summary>
        /// Denní kvóta URL Inspection API na jednu property (Google ji obnovuje o půlnoci pacifického času).
        /// </summary>
        public const int GoogleDailyQuota = 2000;

        /// <summary>Největší interval opakované kontroly (dny).</summary>
        public const int MaxRecheckDays = 180;

        /// <summary>
        /// Zda kontrolovat stránky automaticky na pozadí. Bez toho se kontroluje jen ručně z administrace.
        /// </summary>
        public bool AutoInspect { get; set; }

        /// <summary>
        /// Kolik kontrol modul nejvýše použije za den (1 až <see cref="GoogleDailyQuota"/>). Zbytek kvóty zůstane
        /// pro jiné nástroje, které volají API pro stejnou property.
        /// </summary>
        public int DailyLimit { get; set; } = 500;

        /// <summary>
        /// Po kolika dnech se už zkontrolovaná stránka zkontroluje znovu (nové a změněné stránky mají přednost).
        /// </summary>
        public int RecheckDays { get; set; } = 30;

        /// <summary>
        /// Zda smí modul odesílat sitemapy do Search Console. Odeslání vyžaduje oprávnění k zápisu (scope
        /// <c>webmasters</c>) a servisní účet s úplným oprávněním v Search Console; bez toho modul jen čte.
        /// </summary>
        public bool AllowSitemapSubmit { get; set; }
    }

    /// <summary>
    /// Formulář nastavení kontroly indexace.
    /// </summary>
    public class IndexingSettingsViewModel
    {
        /// <inheritdoc cref="IndexingSettings.AutoInspect"/>
        public bool AutoInspect { get; set; }

        /// <inheritdoc cref="IndexingSettings.DailyLimit"/>
        [Range(1, IndexingSettings.GoogleDailyQuota)]
        public int DailyLimit { get; set; }

        /// <inheritdoc cref="IndexingSettings.RecheckDays"/>
        [Range(1, IndexingSettings.MaxRecheckDays)]
        public int RecheckDays { get; set; }

        /// <inheritdoc cref="IndexingSettings.AllowSitemapSubmit"/>
        public bool AllowSitemapSubmit { get; set; }
    }
}
