using Microsoft.AspNetCore.Routing;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Záložka stránky Google Search Console v administraci.
    /// </summary>
    public enum SearchConsoleTab
    {
        /// <summary>Přehled (akce <c>Index</c>).</summary>
        Overview,

        /// <summary>Příležitosti (akce <c>Opportunities</c>).</summary>
        Opportunities,

        /// <summary>Srovnání období (akce <c>Comparison</c>).</summary>
        Comparison,

        /// <summary>Kanibalizace (akce <c>Cannibalization</c>).</summary>
        Cannibalization,

        /// <summary>Detail stránky nebo dotazu (akce <c>Detail</c>); v záložkách se nezobrazuje.</summary>
        Detail,
    }

    /// <summary>
    /// Model záložek a filtru stránek s daty (šablona <c>Views/Admin/_Toolbar.cshtml</c>).
    /// </summary>
    public sealed class SearchConsoleToolbarViewModel
    {
        /// <summary>Období, která se nabízí ve výběru (dny).</summary>
        public static readonly int[] DayOptions = [7, 28, 90, 180, 365, 480];

        /// <summary>Aktivní záložka.</summary>
        public SearchConsoleTab ActiveTab { get; init; }

        /// <summary>Skutečný počet dní zobrazovaného období (0 = neznámý, např. po chybě).</summary>
        public int Days { get; init; }

        /// <summary>Vybraný typ vyhledávání.</summary>
        public SearchConsoleSearchType SearchType { get; init; }

        /// <summary>Vybraný filtr značky.</summary>
        public SearchConsoleBrandFilter Brand { get; init; }

        /// <summary>Zda jsou zahrnutá čerstvá data.</summary>
        public bool IncludeFreshData { get; init; }

        /// <summary>Vybraný režim srovnání (jen záložka Srovnání, ostatní záložky ho přenáší dál).</summary>
        public SearchConsoleComparisonMode ComparisonMode { get; init; }

        /// <summary>Druh zobrazeného detailu (jen <see cref="SearchConsoleTab.Detail"/>).</summary>
        public SearchConsoleDetailKind DetailKind { get; init; }

        /// <summary>URL stránky nebo text dotazu zobrazeného detailu (jen <see cref="SearchConsoleTab.Detail"/>).</summary>
        public string? DetailKey { get; init; }

        /// <summary>
        /// Vrátí nabízená období včetně aktuálního (např. z nastavení), seřazená vzestupně.
        /// </summary>
        /// <returns>Seznam období ve dnech.</returns>
        public IEnumerable<int> GetDayOptions()
            => Days > 0 && !DayOptions.Contains(Days) ? DayOptions.Append(Days).Order() : DayOptions;

        /// <summary>
        /// Vrátí název akce controlleru pro záložku.
        /// </summary>
        /// <param name="tab">Záložka.</param>
        /// <returns>Název akce.</returns>
        public static string GetAction(SearchConsoleTab tab) => tab switch
        {
            SearchConsoleTab.Opportunities => "Opportunities",
            SearchConsoleTab.Comparison => "Comparison",
            SearchConsoleTab.Cannibalization => "Cannibalization",
            SearchConsoleTab.Detail => "Detail",
            _ => "Index",
        };

        /// <summary>
        /// Sestaví route hodnoty odkazů záložek se zachováním aktuálních voleb (výchozí hodnoty se vynechají).
        /// </summary>
        /// <returns>Route hodnoty včetně area.</returns>
        public RouteValueDictionary GetRouteValues()
        {
            var values = new RouteValueDictionary { ["area"] = "PV.GoogleSearchConsoleModule" };

            if (Days > 0)
            {
                values["days"] = Days;
            }

            if (SearchType != SearchConsoleSearchType.Web)
            {
                values["type"] = SearchConsoleSearchTypes.ToApiValue(SearchType);
            }

            if (Brand != SearchConsoleBrandFilter.All)
            {
                values["brand"] = SearchConsoleReportFilters.ToUrlValue(Brand);
            }

            // Čerstvá data na Srovnání nejsou, ale přenáší se dál na ostatní záložky.
            if (IncludeFreshData)
            {
                values["fresh"] = true;
            }

            if (ComparisonMode != SearchConsoleComparisonMode.PreviousPeriod)
            {
                values["compare"] = SearchConsoleReportFilters.ToUrlValue(ComparisonMode);
            }

            return values;
        }

        /// <summary>
        /// Sestaví route hodnoty odkazu na detail stránky nebo dotazu se zachováním období, typu vyhledávání,
        /// značky a čerstvých dat (režim srovnání detail nepoužívá).
        /// </summary>
        /// <param name="kind">Druh detailu.</param>
        /// <param name="key">URL stránky nebo text dotazu.</param>
        /// <returns>Route hodnoty včetně area.</returns>
        public RouteValueDictionary GetDetailRouteValues(SearchConsoleDetailKind kind, string key)
        {
            var values = GetRouteValues();
            values.Remove("compare");
            values[kind == SearchConsoleDetailKind.Page ? "page" : "query"] = key;
            return values;
        }
    }
}
