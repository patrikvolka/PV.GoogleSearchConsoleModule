namespace PV.GoogleSearchConsoleModule.Indexing.Models
{
    /// <summary>
    /// Stav kontroly indexace v tenantu: čerpání denní kvóty, poslední synchronizace stránek a poslední chyba.
    /// Jediný dokument YesSql.
    /// </summary>
    public class IndexingState
    {
        /// <summary>Id dokumentu (vyplňuje YesSql).</summary>
        public long Id { get; set; }

        /// <summary>Den kvóty podle pacifického času (<c>yyyy-MM-dd</c>), ke kterému patří <see cref="QuotaUsed"/>.</summary>
        public string? QuotaDay { get; set; }

        /// <summary>Počet kontrol použitých v den <see cref="QuotaDay"/>.</summary>
        public int QuotaUsed { get; set; }

        /// <summary>
        /// Do kdy (UTC) se nekontroluje, protože Google ohlásil vyčerpanou kvótu (příští půlnoc pacifického času).
        /// </summary>
        public DateTime? QuotaBlockedUntilUtc { get; set; }

        /// <summary>Kdy proběhla poslední synchronizace sledovaných stránek s publikovaným obsahem (UTC).</summary>
        public DateTime? LastSyncUtc { get; set; }

        /// <summary>Kdy proběhla poslední dávka kontrol (UTC).</summary>
        public DateTime? LastRunUtc { get; set; }

        /// <summary>
        /// Druh poslední chyby, kvůli které se kontroly zastavily (název <see cref="PV.GoogleSearchConsoleModule.Services.GoogleSearchConsoleErrorKind"/>
        /// nebo <see cref="BaseUrlMissingError"/>); <c>null</c> po úspěšné kontrole.
        /// </summary>
        public string? LastError { get; set; }

        /// <summary>Kdy nastala <see cref="LastError"/> (UTC).</summary>
        public DateTime? LastErrorUtc { get; set; }

        /// <summary>Chyba synchronizace: adresy stránek nejde sestavit (chybí základní URL webu u property typu doména).</summary>
        public const string BaseUrlMissingError = "BaseUrlMissing";

        /// <summary>
        /// Aktuální verze indexu <see cref="Indexes.IndexingPageIndex"/>. Když je <see cref="IndexVersion"/> nižší,
        /// synchronizace uloží všechny dokumenty znovu, aby se doplnily nové sloupce indexu.
        /// </summary>
        public const int CurrentIndexVersion = 2;

        /// <summary>Verze indexu, se kterou byly dokumenty naposledy uložené.</summary>
        public int IndexVersion { get; set; }
    }
}
