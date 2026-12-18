namespace PV.GoogleSearchConsoleModule.PageSpeed.Models
{
    /// <summary>
    /// Uložené historie Chrome UX Report (jediný dokument YesSql bez indexu). Klíč slovníku vytváří
    /// <see cref="PageSpeedCruxHistory.MakeKey"/>.
    /// </summary>
    public class PageSpeedCruxHistoryStore
    {
        /// <summary>Id dokumentu (nutné, aby YesSql dokument po uložení znovu nevložil).</summary>
        public long Id { get; set; }

        /// <summary>Historie podle klíče (adresa nebo origin × zařízení).</summary>
        public Dictionary<string, PageSpeedCruxHistory> Entries { get; set; } = [];

        /// <summary>
        /// Najde historii.
        /// </summary>
        /// <param name="target">Adresa stránky, nebo origin webu.</param>
        /// <param name="isOrigin">Zda jde o celý web (origin).</param>
        /// <param name="strategy">Zařízení.</param>
        /// <returns>Historie, nebo <c>null</c>.</returns>
        public PageSpeedCruxHistory? Find(string target, bool isOrigin, PageSpeedStrategy strategy)
            => Entries.TryGetValue(PageSpeedCruxHistory.MakeKey(target, isOrigin, strategy), out var history) ? history : null;
    }

    /// <summary>
    /// Vývoj 75. percentilu metrik skutečných návštěvníků za posledních až 25 týdnů (CrUX History API). Každý bod
    /// je klouzavé 28denní období končící v den <see cref="PeriodEnds"/>.
    /// </summary>
    public class PageSpeedCruxHistory
    {
        /// <summary>Adresa stránky, nebo origin webu (<c>https://www.example.cz</c>).</summary>
        public string Target { get; set; } = string.Empty;

        /// <summary>Zda jde o celý web (origin).</summary>
        public bool IsOrigin { get; set; }

        /// <summary>Zařízení.</summary>
        public PageSpeedStrategy Strategy { get; set; }

        /// <summary>Kdy se historie naposledy načítala (UTC).</summary>
        public DateTime FetchedUtc { get; set; }

        /// <summary>Google pro adresu nemá data (málo návštěv z Chromu).</summary>
        public bool NoData { get; set; }

        /// <summary>Chyba posledního načtení (název <see cref="Services.PageSpeedErrorKind"/>), nebo <c>null</c>.</summary>
        public string? Error { get; set; }

        /// <summary>Poslední dny sběrných období, od nejstaršího.</summary>
        public List<DateTime> PeriodEnds { get; set; } = [];

        /// <summary>p75 LCP v ms (<c>null</c> = v období bez dat).</summary>
        public List<double?> Lcp { get; set; } = [];

        /// <summary>p75 INP v ms.</summary>
        public List<double?> Inp { get; set; } = [];

        /// <summary>p75 CLS.</summary>
        public List<double?> Cls { get; set; } = [];

        /// <summary>p75 FCP v ms.</summary>
        public List<double?> Fcp { get; set; } = [];

        /// <summary>p75 TTFB v ms.</summary>
        public List<double?> Ttfb { get; set; } = [];

        /// <summary>
        /// Zda historie obsahuje aspoň jedno období.
        /// </summary>
        public bool HasData => !NoData && PeriodEnds.Count > 0;

        /// <summary>
        /// Klíč do <see cref="PageSpeedCruxHistoryStore.Entries"/>.
        /// </summary>
        /// <param name="target">Adresa stránky, nebo origin.</param>
        /// <param name="isOrigin">Zda jde o origin.</param>
        /// <param name="strategy">Zařízení.</param>
        /// <returns>Klíč.</returns>
        public static string MakeKey(string target, bool isOrigin, PageSpeedStrategy strategy)
            => $"{(isOrigin ? "origin" : "url")}|{(int)strategy}|{target}";
    }
}
