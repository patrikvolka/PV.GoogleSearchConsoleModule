namespace PV.GoogleSearchConsoleModule.History.Models
{
    /// <summary>
    /// Snímek nejlepších stránek nebo dotazů webu (typ Web, finální data) za jeden ukončený měsíc, uložený natrvalo.
    /// Obsahuje nejvýše <see cref="MaxRows"/> řádků s nejvíce kliknutími.
    /// </summary>
    public class SearchConsoleMonthlySnapshot
    {
        /// <summary>Kolik řádků (stránek nebo dotazů) se za měsíc ukládá.</summary>
        public const int MaxRows = 500;

        /// <summary>Id dokumentu.</summary>
        public long Id { get; set; }

        /// <summary>Property v Search Console, ze které data pocházejí.</summary>
        public string Property { get; set; } = string.Empty;

        /// <summary>První den měsíce.</summary>
        public DateTime Month { get; set; }

        /// <summary>Dimenze: <c>page</c> nebo <c>query</c>.</summary>
        public string Dimension { get; set; } = string.Empty;

        /// <summary>Řádky seřazené podle kliknutí.</summary>
        public List<SearchConsoleSnapshotRow> Rows { get; set; } = [];

        /// <summary>Zda Google vrátil víc řádků, než se uložilo (méně významné stránky nebo dotazy chybí).</summary>
        public bool IsTruncated { get; set; }

        /// <summary>Kdy se snímek uložil (UTC).</summary>
        public DateTime UpdatedUtc { get; set; }
    }

    /// <summary>
    /// Řádek měsíčního snímku.
    /// </summary>
    public class SearchConsoleSnapshotRow
    {
        /// <summary>Adresa stránky nebo text dotazu.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Počet kliknutí.</summary>
        public int Clicks { get; set; }

        /// <summary>Počet zobrazení.</summary>
        public int Impressions { get; set; }

        /// <summary>Průměrná pozice.</summary>
        public double Position { get; set; }
    }
}
