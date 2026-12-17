using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Čtení dat z Google Search Console (Search Analytics API).
    /// </summary>
    /// <remarks>
    /// Pokud modul není zapnutý nebo nemá vyplněnou property a klíč, metody vrací prázdná data.
    /// Chyby API se propagují jako <see cref="GoogleSearchConsoleException"/>.
    /// Počet dní se omezí na rozsah <see cref="GoogleSearchConsoleSettings.MinDays"/>–<see cref="GoogleSearchConsoleSettings.MaxDays"/>
    /// a období končí <see cref="SearchConsoleDateRange.DataDelayDays"/> dny před dneškem (viz <see cref="SearchConsoleDateRange"/>).
    /// </remarks>
    public interface IGoogleSearchConsoleService
    {
        /// <summary>
        /// Načte všechna data pro přehled (vývoj v čase, dotazy, stránky, země, zařízení a souhrnné metriky).
        /// </summary>
        /// <param name="options">
        /// Období, typ vyhledávání, filtr značky a čerstvá data; <c>null</c> = výchozí (období z nastavení, web, finální data).
        /// U typů bez dotazů (<see cref="SearchConsoleSearchTypes.SupportsQueries"/>) zůstane seznam dotazů prázdný a filtr značky se nepoužije.
        /// </param>
        /// <returns>Data přehledu včetně skutečného období.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<SearchConsoleDashboardData> GetDashboardDataAsync(SearchConsoleReportOptions? options = null);

        /// <summary>
        /// Obecný dotaz na Search Analytics API: kombinace dimenzí, filtry, typ vyhledávání, stav dat a stránkování
        /// (až <see cref="SearchConsoleQuery.MaxRowsLimit"/> řádků). Výsledek se cachuje.
        /// </summary>
        /// <param name="query">Dotaz.</param>
        /// <returns>Řádky seřazené podle kliknutí a metadata; mohou pocházet z cache, volající je nesmí měnit.</returns>
        /// <exception cref="ArgumentException">Dimenze nebo filtr <c>query</c> u typu vyhledávání, který dotazy nepodporuje.</exception>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<SearchConsoleQueryResult> QueryAsync(SearchConsoleQuery query);

        /// <summary>
        /// Jako <see cref="QueryAsync"/>, ale vrátí jen řádky.
        /// </summary>
        /// <param name="query">Dotaz.</param>
        /// <returns>Řádky seřazené podle kliknutí; mohou pocházet z cache, volající je nesmí měnit.</returns>
        /// <exception cref="ArgumentException">Dimenze nebo filtr <c>query</c> u typu vyhledávání, který dotazy nepodporuje.</exception>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<IReadOnlyList<SearchConsoleRow>> QueryRowsAsync(SearchConsoleQuery query);

        /// <summary>
        /// Načte nejčastější vyhledávací dotazy.
        /// </summary>
        /// <param name="days">Počet dní zpět.</param>
        /// <param name="rowLimit">Maximální počet řádků.</param>
        /// <returns>Dotazy seřazené podle kliknutí.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<List<SearchConsoleQueryData>> GetTopQueriesAsync(int days = 30, int rowLimit = 10);

        /// <summary>
        /// Načte stránky s nejvíce kliknutími.
        /// </summary>
        /// <param name="days">Počet dní zpět.</param>
        /// <param name="rowLimit">Maximální počet řádků.</param>
        /// <returns>Stránky seřazené podle kliknutí.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<List<SearchConsolePageData>> GetTopPagesAsync(int days = 30, int rowLimit = 10);

        /// <summary>
        /// Načte země s nejvíce kliknutími.
        /// </summary>
        /// <param name="days">Počet dní zpět.</param>
        /// <param name="rowLimit">Maximální počet řádků.</param>
        /// <returns>Země seřazené podle kliknutí.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<List<SearchConsoleCountryData>> GetTopCountriesAsync(int days = 30, int rowLimit = 10);

        /// <summary>
        /// Načte rozdělení podle zařízení.
        /// </summary>
        /// <param name="days">Počet dní zpět.</param>
        /// <returns>Zařízení seřazená podle kliknutí.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<List<SearchConsoleDeviceData>> GetDeviceBreakdownAsync(int days = 30);

        /// <summary>
        /// Načte denní vývoj metrik.
        /// </summary>
        /// <param name="days">Počet dní zpět.</param>
        /// <returns>Denní data seřazená podle data.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<List<SearchConsoleData>> GetOverviewDataAsync(int days = 30);

        /// <summary>
        /// Otestuje připojení zkušebním dotazem na API. Nezávisí na tom, zda je modul zapnutý.
        /// </summary>
        /// <param name="settings">Nastavení k otestování (např. z neuloženého formuláře); <c>null</c> = uložené nastavení.</param>
        /// <exception cref="GoogleSearchConsoleException">Připojení selhalo; <see cref="GoogleSearchConsoleException.Kind"/> určuje důvod.</exception>
        Task TestConnectionAsync(GoogleSearchConsoleSettings? settings = null);
    }
}
