using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Převod typů vyhledávání na hodnoty API a URL a jejich omezení.
    /// </summary>
    public static class SearchConsoleSearchTypes
    {
        /// <summary>Typy vyhledávání v pořadí, v jakém se nabízí v administraci.</summary>
        public static readonly IReadOnlyList<SearchConsoleSearchType> All =
        [
            SearchConsoleSearchType.Web,
            SearchConsoleSearchType.Image,
            SearchConsoleSearchType.Video,
            SearchConsoleSearchType.News,
            SearchConsoleSearchType.Discover,
            SearchConsoleSearchType.GoogleNews,
        ];

        /// <summary>
        /// Vrátí hodnotu parametru <c>type</c> pro API (používá se i v URL administrace).
        /// </summary>
        /// <param name="type">Typ vyhledávání.</param>
        /// <returns>Hodnota API, např. <c>web</c> nebo <c>googleNews</c>.</returns>
        public static string ToApiValue(SearchConsoleSearchType type) => type switch
        {
            SearchConsoleSearchType.Image => "image",
            SearchConsoleSearchType.Video => "video",
            SearchConsoleSearchType.News => "news",
            SearchConsoleSearchType.Discover => "discover",
            SearchConsoleSearchType.GoogleNews => "googleNews",
            _ => "web",
        };

        /// <summary>
        /// Převede hodnotu z URL na typ vyhledávání.
        /// </summary>
        /// <param name="value">Hodnota API (bez ohledu na velikost písmen).</param>
        /// <returns>Typ vyhledávání; neznámá nebo prázdná hodnota = <see cref="SearchConsoleSearchType.Web"/>.</returns>
        public static SearchConsoleSearchType Parse(string? value)
        {
            foreach (var type in All)
            {
                if (string.Equals(ToApiValue(type), value, StringComparison.OrdinalIgnoreCase))
                {
                    return type;
                }
            }

            return SearchConsoleSearchType.Web;
        }

        /// <summary>
        /// Zda typ podporuje dimenzi <c>query</c> a metriku pozice. Discover a Google Zprávy vrací jen kliknutí,
        /// zobrazení a CTR po stránkách, dnech, zemích a zařízeních.
        /// </summary>
        /// <param name="type">Typ vyhledávání.</param>
        /// <returns><c>true</c> pro typy vyhledávání s dotazy a pozicí.</returns>
        public static bool SupportsQueries(SearchConsoleSearchType type)
            => type is not (SearchConsoleSearchType.Discover or SearchConsoleSearchType.GoogleNews);
    }
}
