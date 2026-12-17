using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Sestavení filtrů a období dotazů z voleb stránky (<see cref="SearchConsoleReportOptions"/>).
    /// </summary>
    public static class SearchConsoleReportFilters
    {
        /// <summary>
        /// Zda se filtr značky u daných voleb skutečně použije: je vyplněný výraz značky, filtr není „vše“ a typ
        /// vyhledávání má dotazy.
        /// </summary>
        /// <param name="options">Volby stránky.</param>
        /// <param name="brandRegex">Regulární výraz značky z nastavení.</param>
        /// <returns><c>true</c>, pokud se dotazy filtrují podle značky.</returns>
        public static bool IsBrandFilterActive(SearchConsoleReportOptions options, string? brandRegex)
            => options.Brand != SearchConsoleBrandFilter.All
                && !string.IsNullOrEmpty(brandRegex)
                && SearchConsoleSearchTypes.SupportsQueries(options.SearchType);

        /// <summary>
        /// Vrátí filtry dotazu podle voleb (zatím jen filtr značky).
        /// </summary>
        /// <param name="options">Volby stránky.</param>
        /// <param name="brandRegex">Regulární výraz značky z nastavení.</param>
        /// <returns>Filtry; prázdný seznam, pokud se nefiltruje.</returns>
        public static IReadOnlyList<SearchConsoleFilter> Build(SearchConsoleReportOptions options, string? brandRegex)
        {
            if (!IsBrandFilterActive(options, brandRegex))
            {
                return [];
            }

            var op = options.Brand == SearchConsoleBrandFilter.Brand
                ? SearchConsoleFilterOperator.IncludingRegex
                : SearchConsoleFilterOperator.ExcludingRegex;

            return [new SearchConsoleFilter(SearchConsoleDimensions.Query, op, brandRegex!)];
        }

        /// <summary>
        /// Vrátí období podle voleb.
        /// </summary>
        /// <param name="options">Volby stránky.</param>
        /// <param name="settings">Nastavení (výchozí počet dní).</param>
        /// <returns>Období dotazu.</returns>
        public static SearchConsoleDateRange GetRange(SearchConsoleReportOptions options, GoogleSearchConsoleSettings settings)
            => SearchConsoleDateRange.ForLastDays(options.Days ?? settings.DataRetentionDays, options.IncludeFreshData);

        /// <summary>
        /// Vrátí stav dat podle voleb.
        /// </summary>
        /// <param name="options">Volby stránky.</param>
        /// <returns><see cref="SearchConsoleDataState.All"/> s čerstvými daty, jinak <see cref="SearchConsoleDataState.Final"/>.</returns>
        public static SearchConsoleDataState GetDataState(SearchConsoleReportOptions options)
            => options.IncludeFreshData ? SearchConsoleDataState.All : SearchConsoleDataState.Final;

        /// <summary>
        /// Převede filtr značky na hodnotu v URL.
        /// </summary>
        /// <param name="brand">Filtr značky.</param>
        /// <returns><c>all</c>, <c>brand</c> nebo <c>nonbrand</c>.</returns>
        public static string ToUrlValue(SearchConsoleBrandFilter brand) => brand switch
        {
            SearchConsoleBrandFilter.Brand => "brand",
            SearchConsoleBrandFilter.NonBrand => "nonbrand",
            _ => "all",
        };

        /// <summary>
        /// Převede hodnotu z URL na filtr značky.
        /// </summary>
        /// <param name="value">Hodnota z URL.</param>
        /// <returns>Filtr značky; neznámá hodnota = <see cref="SearchConsoleBrandFilter.All"/>.</returns>
        public static SearchConsoleBrandFilter ParseBrand(string? value) => value?.ToLowerInvariant() switch
        {
            "brand" => SearchConsoleBrandFilter.Brand,
            "nonbrand" => SearchConsoleBrandFilter.NonBrand,
            _ => SearchConsoleBrandFilter.All,
        };

        /// <summary>
        /// Převede režim srovnání na hodnotu v URL.
        /// </summary>
        /// <param name="mode">Režim srovnání.</param>
        /// <returns><c>previous</c> nebo <c>yoy</c>.</returns>
        public static string ToUrlValue(SearchConsoleComparisonMode mode)
            => mode == SearchConsoleComparisonMode.YearOverYear ? "yoy" : "previous";

        /// <summary>
        /// Převede hodnotu z URL na režim srovnání.
        /// </summary>
        /// <param name="value">Hodnota z URL.</param>
        /// <returns>Režim srovnání; neznámá hodnota = <see cref="SearchConsoleComparisonMode.PreviousPeriod"/>.</returns>
        public static SearchConsoleComparisonMode ParseComparison(string? value)
            => string.Equals(value, "yoy", StringComparison.OrdinalIgnoreCase)
                ? SearchConsoleComparisonMode.YearOverYear
                : SearchConsoleComparisonMode.PreviousPeriod;
    }
}
