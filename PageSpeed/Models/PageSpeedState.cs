namespace PV.GoogleSearchConsoleModule.PageSpeed.Models
{
    /// <summary>
    /// Stav měření rychlosti stránek (jediný dokument YesSql bez indexu).
    /// </summary>
    public class PageSpeedState
    {
        /// <summary>Id dokumentu (nutné, aby YesSql dokument po uložení znovu nevložil).</summary>
        public long Id { get; set; }

        /// <summary>Kdy začalo poslední dokončené nebo přerušené měření (UTC).</summary>
        public DateTime? LastRunUtc { get; set; }

        /// <summary>Kolik měření poslední běh provedl (včetně neúspěšných).</summary>
        public int LastRunMeasured { get; set; }

        /// <summary>Kolik měření posledního běhu selhalo.</summary>
        public int LastRunFailed { get; set; }

        /// <summary>
        /// Chyba, kvůli které se poslední běh zastavil (název <see cref="Services.PageSpeedErrorKind"/>), nebo <c>null</c>.
        /// </summary>
        public string? LastError { get; set; }

        /// <summary>
        /// Chyba, kvůli které se při posledním běhu nenačetla historie Chrome UX Report (název
        /// <see cref="Services.PageSpeedErrorKind"/>), nebo <c>null</c>.
        /// </summary>
        public string? CruxError { get; set; }
    }
}
