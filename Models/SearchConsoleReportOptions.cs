namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Filtr značkových dotazů (podle regulárního výrazu značky v nastavení).
    /// </summary>
    public enum SearchConsoleBrandFilter
    {
        /// <summary>Všechny dotazy, bez filtru.</summary>
        All,

        /// <summary>Jen značkové dotazy (odpovídají regulárnímu výrazu značky).</summary>
        Brand,

        /// <summary>Jen neznačkové dotazy (neodpovídají regulárnímu výrazu značky).</summary>
        NonBrand,
    }

    /// <summary>
    /// Se kterým obdobím se aktuální období srovnává.
    /// </summary>
    public enum SearchConsoleComparisonMode
    {
        /// <summary>Stejně dlouhé období bezprostředně před aktuálním.</summary>
        PreviousPeriod,

        /// <summary>Stejné období o rok dříve.</summary>
        YearOverYear,
    }

    /// <summary>
    /// Volby stránek a widgetů s daty: období, typ vyhledávání, filtr značky a čerstvá data.
    /// </summary>
    public sealed record SearchConsoleReportOptions
    {
        /// <summary>Počet dní; <c>null</c> = období z nastavení.</summary>
        public int? Days { get; init; }

        /// <summary>Typ vyhledávání.</summary>
        public SearchConsoleSearchType SearchType { get; init; } = SearchConsoleSearchType.Web;

        /// <summary>
        /// Filtr značkových dotazů. Použije se jen při vyplněném regulárním výrazu značky v nastavení a u typů
        /// vyhledávání s dotazy.
        /// </summary>
        public SearchConsoleBrandFilter Brand { get; init; } = SearchConsoleBrandFilter.All;

        /// <summary>
        /// Zahrnout čerstvá (neúplná) data za poslední dny (<c>dataState = all</c>); období pak končí včera.
        /// </summary>
        public bool IncludeFreshData { get; init; }
    }

    /// <summary>
    /// Výsledek obecného dotazu na Search Analytics API.
    /// </summary>
    public sealed class SearchConsoleQueryResult
    {
        /// <summary>Prázdný výsledek (nenakonfigurovaný modul).</summary>
        public static readonly SearchConsoleQueryResult Empty = new();

        /// <summary>Řádky seřazené podle kliknutí (neměnit, mohou pocházet z cache).</summary>
        public IReadOnlyList<SearchConsoleRow> Rows { get; init; } = [];

        /// <summary>
        /// První den, za který Google data ještě zpracovává; jen u dotazu s <see cref="SearchConsoleDataState.All"/>,
        /// jinak <c>null</c>.
        /// </summary>
        public DateOnly? FirstIncompleteDate { get; init; }

        /// <summary>
        /// Zda API vrátilo tolik řádků, kolik dotaz povoloval (<see cref="SearchConsoleQuery.MaxRows"/>), takže
        /// další řádky mohou chybět.
        /// </summary>
        public bool IsTruncated { get; init; }
    }
}
