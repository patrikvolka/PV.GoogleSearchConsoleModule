using System.Globalization;
using System.Text;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Názvy dimenzí Search Analytics API.
    /// </summary>
    public static class SearchConsoleDimensions
    {
        /// <summary>Den.</summary>
        public const string Date = "date";

        /// <summary>Vyhledávací dotaz.</summary>
        public const string Query = "query";

        /// <summary>URL stránky.</summary>
        public const string Page = "page";

        /// <summary>Země (ISO 3166-1 alpha-3).</summary>
        public const string Country = "country";

        /// <summary>Typ zařízení.</summary>
        public const string Device = "device";

        /// <summary>Vzhled ve výsledcích vyhledávání (rich results apod.).</summary>
        public const string SearchAppearance = "searchAppearance";
    }

    /// <summary>
    /// Typ vyhledávání (parametr <c>type</c> Search Analytics API).
    /// </summary>
    public enum SearchConsoleSearchType
    {
        /// <summary>Webové vyhledávání (výchozí).</summary>
        Web,

        /// <summary>Vyhledávání obrázků.</summary>
        Image,

        /// <summary>Vyhledávání videí.</summary>
        Video,

        /// <summary>Záložka Zprávy ve vyhledávání Google.</summary>
        News,

        /// <summary>Google Discover (bez dotazů a pozice).</summary>
        Discover,

        /// <summary>Google Zprávy (news.google.com, bez dotazů a pozice).</summary>
        GoogleNews,
    }

    /// <summary>
    /// Stav dat (parametr <c>dataState</c> Search Analytics API).
    /// </summary>
    public enum SearchConsoleDataState
    {
        /// <summary>Jen úplná (finální) data.</summary>
        Final,

        /// <summary>Úplná i neúplná (čerstvá) data za poslední dny.</summary>
        All,
    }

    /// <summary>
    /// Operátor filtru dimenze.
    /// </summary>
    public enum SearchConsoleFilterOperator
    {
        /// <summary>Hodnota se přesně rovná výrazu.</summary>
        Equals,

        /// <summary>Hodnota se nerovná výrazu.</summary>
        NotEquals,

        /// <summary>Hodnota obsahuje výraz.</summary>
        Contains,

        /// <summary>Hodnota neobsahuje výraz.</summary>
        NotContains,

        /// <summary>Hodnota odpovídá regulárnímu výrazu (syntaxe RE2).</summary>
        IncludingRegex,

        /// <summary>Hodnota neodpovídá regulárnímu výrazu (syntaxe RE2).</summary>
        ExcludingRegex,
    }

    /// <summary>
    /// Filtr jedné dimenze. Více filtrů v dotazu se kombinuje přes AND.
    /// </summary>
    /// <param name="Dimension">Dimenze (<see cref="SearchConsoleDimensions"/>).</param>
    /// <param name="Operator">Operátor.</param>
    /// <param name="Expression">Výraz (text nebo regulární výraz RE2).</param>
    public readonly record struct SearchConsoleFilter(string Dimension, SearchConsoleFilterOperator Operator, string Expression);

    /// <summary>
    /// Dotaz na Search Analytics API: období, kombinace dimenzí, filtry, typ vyhledávání a počet řádků.
    /// </summary>
    /// <remarks>
    /// API vrací nejvýše <see cref="ApiPageSize"/> řádků na jedno volání; při větším <see cref="MaxRows"/> služba
    /// načítá další stránky (<c>startRow</c>), dokud API vrací plné stránky.
    /// </remarks>
    public sealed class SearchConsoleQuery
    {
        /// <summary>Největší počet řádků jednoho volání API.</summary>
        public const int ApiPageSize = 25_000;

        /// <summary>Horní mez <see cref="MaxRows"/> (ochrana kvóty a paměti).</summary>
        public const int MaxRowsLimit = 100_000;

        /// <summary>Období dotazu.</summary>
        public required SearchConsoleDateRange Range { get; init; }

        /// <summary>Dimenze v pořadí, v jakém je vrací <see cref="SearchConsoleRow.Keys"/>; prázdné = jen souhrn.</summary>
        public IReadOnlyList<string> Dimensions { get; init; } = [];

        /// <summary>Filtry dimenzí (AND).</summary>
        public IReadOnlyList<SearchConsoleFilter> Filters { get; init; } = [];

        /// <summary>Typ vyhledávání.</summary>
        public SearchConsoleSearchType SearchType { get; init; } = SearchConsoleSearchType.Web;

        /// <summary>Stav dat.</summary>
        public SearchConsoleDataState DataState { get; init; } = SearchConsoleDataState.Final;

        /// <summary>Maximální počet vrácených řádků (1–<see cref="MaxRowsLimit"/>, mimo rozsah se omezí).</summary>
        public int MaxRows { get; init; } = 1000;

        /// <summary>
        /// Sestaví část klíče cache, která jednoznačně popisuje dotaz.
        /// </summary>
        /// <returns>Textový popis dotazu.</returns>
        internal string GetCacheKey()
        {
            var builder = new StringBuilder();
            builder.Append(Range.StartText).Append(':').Append(Range.EndText)
                .Append(':').Append(SearchConsoleSearchTypes.ToApiValue(SearchType))
                .Append(':').Append(DataState)
                .Append(':').Append(Math.Clamp(MaxRows, 1, MaxRowsLimit).ToString(CultureInfo.InvariantCulture))
                .Append(':').Append(string.Join(',', Dimensions));

            foreach (var filter in Filters)
            {
                // Výraz může obsahovat cokoli, proto délka před hodnotou (klíče se nemohou překrývat).
                builder.Append(':').Append(filter.Dimension).Append('~').Append(filter.Operator)
                    .Append('~').Append(filter.Expression.Length.ToString(CultureInfo.InvariantCulture))
                    .Append('~').Append(filter.Expression);
            }

            return builder.ToString();
        }
    }

    /// <summary>
    /// Obecný řádek výsledku dotazu: hodnoty dimenzí a metriky.
    /// </summary>
    public sealed class SearchConsoleRow : SearchConsoleMetrics
    {
        /// <summary>Hodnoty dimenzí ve stejném pořadí jako <see cref="SearchConsoleQuery.Dimensions"/>.</summary>
        public IReadOnlyList<string> Keys { get; init; } = [];
    }
}
