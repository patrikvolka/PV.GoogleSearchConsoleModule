namespace PV.GoogleSearchConsoleModule.History.Models
{
    /// <summary>
    /// Souhrnné metriky webu ve vyhledávání (typ Web, finální data) za jeden den, uložené natrvalo. Search Console
    /// uchovává data jen 16 měsíců, uložená historie se nemaže.
    /// </summary>
    public class SearchConsoleDailyMetric
    {
        /// <summary>Id dokumentu.</summary>
        public long Id { get; set; }

        /// <summary>Property v Search Console, ze které data pocházejí (po změně property se historie nemíchá).</summary>
        public string Property { get; set; } = string.Empty;

        /// <summary>Den (podle časového pásma dat Search Console, bez času).</summary>
        public DateTime Date { get; set; }

        /// <summary>Počet kliknutí.</summary>
        public int Clicks { get; set; }

        /// <summary>Počet zobrazení.</summary>
        public int Impressions { get; set; }

        /// <summary>Průměrná pozice za den (vážená zobrazeními už v datech Googlu).</summary>
        public double Position { get; set; }

        /// <summary>Kdy se den naposledy načetl (UTC).</summary>
        public DateTime UpdatedUtc { get; set; }
    }

    /// <summary>
    /// Stav historie metrik (jediný dokument YesSql bez indexu): poslední synchronizace a chyba.
    /// </summary>
    public class SearchConsoleHistoryState
    {
        /// <summary>Id dokumentu.</summary>
        public long Id { get; set; }

        /// <summary>Kdy proběhla poslední úspěšná synchronizace (UTC), nebo <c>null</c>.</summary>
        public DateTime? LastSyncUtc { get; set; }

        /// <summary>Kdy se naposledy synchronizace zkusila (UTC), i neúspěšně; brání opakování každou hodinu.</summary>
        public DateTime? LastAttemptUtc { get; set; }

        /// <summary>Chyba poslední synchronizace (lokalizovaná hláška), nebo <c>null</c>.</summary>
        public string? LastError { get; set; }

        /// <summary>Property, pro kterou proběhla poslední synchronizace.</summary>
        public string? Property { get; set; }
    }
}
