using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Druh tabulky srovnání (určuje zobrazené sloupce).
    /// </summary>
    public enum SearchConsoleComparisonTableKind
    {
        /// <summary>Řádky v obou obdobích: hodnoty a změny.</summary>
        Change,

        /// <summary>Nové řádky: jen aktuální období.</summary>
        New,

        /// <summary>Ztracené řádky: jen srovnávané období.</summary>
        Lost,
    }

    /// <summary>
    /// Model jedné tabulky srovnání (šablona <c>Views/Admin/_ComparisonTable.cshtml</c>).
    /// </summary>
    /// <param name="Title">Lokalizovaný nadpis.</param>
    /// <param name="KeyHeader">Lokalizovaný nadpis sloupce s dotazem nebo stránkou.</param>
    /// <param name="Rows">Řádky.</param>
    /// <param name="Kind">Druh tabulky.</param>
    /// <param name="Toolbar">Aktuální volby stránky (pro odkazy na detail).</param>
    /// <param name="DetailKind">Druh detailu, na který vedou odkazy z prvního sloupce.</param>
    /// <param name="ShowPosition">Zda zobrazit pozici (Discover a Google Zprávy ji nemají).</param>
    public sealed record SearchConsoleComparisonTableViewModel(
        string Title,
        string KeyHeader,
        IReadOnlyList<SearchConsoleRowComparison> Rows,
        SearchConsoleComparisonTableKind Kind,
        SearchConsoleToolbarViewModel Toolbar,
        SearchConsoleDetailKind DetailKind,
        bool ShowPosition = true);
}
