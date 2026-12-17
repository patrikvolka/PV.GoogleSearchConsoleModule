using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Parametry stránek s daty z URL (GET formulář <c>_Toolbar</c>, odkazy záložek a widgetu).
    /// </summary>
    public sealed class SearchConsoleReportRequest
    {
        /// <summary>Počet dní; mimo povolený rozsah se ignoruje (období z nastavení).</summary>
        public int? Days { get; set; }

        /// <summary>Typ vyhledávání (hodnota API, např. <c>image</c>); neznámá hodnota = web.</summary>
        public string? Type { get; set; }

        /// <summary>Filtr značky: <c>all</c>, <c>brand</c>, <c>nonbrand</c>.</summary>
        public string? Brand { get; set; }

        /// <summary>Zahrnout čerstvá (neúplná) data.</summary>
        public bool Fresh { get; set; }

        /// <summary>Režim srovnání: <c>previous</c> nebo <c>yoy</c>.</summary>
        public string? Compare { get; set; }

        /// <summary>URL stránky pro detail stránky.</summary>
        public string? Page { get; set; }

        /// <summary>Text dotazu pro detail dotazu (použije se, jen když není zadaná <see cref="Page"/>).</summary>
        public string? Query { get; set; }

        /// <summary>
        /// Vrátí druh a hodnotu detailu: stránka má přednost před dotazem.
        /// </summary>
        /// <param name="kind">Druh detailu.</param>
        /// <param name="key">URL stránky nebo text dotazu.</param>
        /// <returns><c>true</c>, pokud je zadaná stránka nebo dotaz s délkou nejvýše <see cref="SearchConsoleDetailData.MaxKeyLength"/>.</returns>
        public bool TryGetDetail(out SearchConsoleDetailKind kind, out string key)
        {
            if (!string.IsNullOrEmpty(Page))
            {
                kind = SearchConsoleDetailKind.Page;
                key = Page;
            }
            else
            {
                kind = SearchConsoleDetailKind.Query;
                key = Query ?? string.Empty;
            }

            return key.Length is > 0 and <= SearchConsoleDetailData.MaxKeyLength;
        }

        /// <summary>
        /// Převede parametry na volby služeb.
        /// </summary>
        /// <returns>Volby s platnými hodnotami.</returns>
        public SearchConsoleReportOptions ToOptions() => new()
        {
            Days = Days.HasValue && GoogleSearchConsoleSettingsValidator.IsValidDays(Days.Value) ? Days : null,
            SearchType = SearchConsoleSearchTypes.Parse(Type),
            Brand = SearchConsoleReportFilters.ParseBrand(Brand),
            IncludeFreshData = Fresh,
        };

        /// <summary>
        /// Vrátí režim srovnání.
        /// </summary>
        /// <returns>Režim srovnání; neznámá hodnota = předchozí období.</returns>
        public SearchConsoleComparisonMode GetComparisonMode() => SearchConsoleReportFilters.ParseComparison(Compare);
    }
}
