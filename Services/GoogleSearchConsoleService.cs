using System.Globalization;
using Google.Apis.SearchConsole.v1;
using Google.Apis.SearchConsole.v1.Data;
using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Čte data ze Search Analytics API. Chyby se nelogují ani nezahazují, ale propagují se jako
    /// <see cref="GoogleSearchConsoleException"/>; zalogovat a zobrazit je má volající.
    /// </summary>
    /// <remarks>
    /// Klient API je sdílený (<see cref="IGoogleSearchConsoleClientProvider"/>) a výsledky dotazů se cachují
    /// (<see cref="IGoogleSearchConsoleCache"/>). Vrácené seznamy mohou pocházet z cache, volající je nesmí měnit.
    /// </remarks>
    public class GoogleSearchConsoleService : IGoogleSearchConsoleService
    {
        /// <summary>Počet řádků pro rozdělení podle zařízení (API vrací nejvýše 3 typy).</summary>
        private const int DeviceRowLimit = 10;

        /// <summary>Počet řádků tabulek přehledu.</summary>
        private const int TopRowLimit = 10;

        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly IGoogleSearchConsoleClientProvider _clientProvider;
        private readonly IGoogleSearchConsoleCache _cache;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="settingsService">Služba pro načítání nastavení modulu.</param>
        /// <param name="clientProvider">Poskytovatel klienta Search Console API.</param>
        /// <param name="cache">Cache výsledků dotazů.</param>
        public GoogleSearchConsoleService(
            IGoogleSearchConsoleSettingsService settingsService,
            IGoogleSearchConsoleClientProvider clientProvider,
            IGoogleSearchConsoleCache cache)
        {
            _settingsService = settingsService;
            _clientProvider = clientProvider;
            _cache = cache;
        }

        /// <inheritdoc/>
        public async Task<SearchConsoleDashboardData> GetDashboardDataAsync(SearchConsoleReportOptions? options = null)
        {
            options ??= new SearchConsoleReportOptions();

            var settings = await GetUsableSettingsAsync();
            if (settings == null)
            {
                return new SearchConsoleDashboardData { SearchType = options.SearchType, Brand = options.Brand, IncludesFreshData = options.IncludeFreshData };
            }

            var context = new QueryContext(
                settings,
                SearchConsoleReportFilters.GetRange(options, settings),
                options.SearchType,
                SearchConsoleReportFilters.GetDataState(options),
                SearchConsoleReportFilters.Build(options, settings.BrandRegex));

            // Nastavení se načte jednou předem: dotazy pak běží paralelně a sahají jen na singletony
            // (klient, cache), ne na scoped služby s YesSql session.
            var overviewTask = QueryRowsCoreAsync(settings, context.CreateQuery(SearchConsoleDimensions.Date, context.Range.DayCount));
            var queriesTask = SearchConsoleSearchTypes.SupportsQueries(options.SearchType)
                ? QueryMappedAsync(context, SearchConsoleDimensions.Query, TopRowLimit, row => CopyMetrics(new SearchConsoleQueryData { Query = row.Keys[0] }, row))
                : Task.FromResult(new List<SearchConsoleQueryData>());
            var pagesTask = QueryMappedAsync(context, SearchConsoleDimensions.Page, TopRowLimit, row => CopyMetrics(new SearchConsolePageData { Page = row.Keys[0] }, row));
            var countriesTask = QueryMappedAsync(context, SearchConsoleDimensions.Country, TopRowLimit, row => CopyMetrics(new SearchConsoleCountryData { Country = row.Keys[0] }, row));
            var devicesTask = QueryMappedAsync(context, SearchConsoleDimensions.Device, DeviceRowLimit, row => CopyMetrics(new SearchConsoleDeviceData { Device = row.Keys[0] }, row));

            await Task.WhenAll(overviewTask, queriesTask, pagesTask, countriesTask, devicesTask);

            var overview = await overviewTask;
            var overviewData = ToDailyData(overview.Rows);
            var totals = SearchConsoleTotals.From(overviewData);

            return new SearchConsoleDashboardData
            {
                Days = context.Range.DayCount,
                StartDate = context.Range.Start,
                EndDate = context.Range.End,
                SearchType = options.SearchType,
                Brand = SearchConsoleReportFilters.IsBrandFilterActive(options, settings.BrandRegex) ? options.Brand : SearchConsoleBrandFilter.All,
                IncludesFreshData = options.IncludeFreshData,
                FirstIncompleteDate = overview.FirstIncompleteDate,
                OverviewData = overviewData,
                TopQueries = await queriesTask,
                TopPages = await pagesTask,
                TopCountries = await countriesTask,
                DeviceBreakdown = await devicesTask,
                TotalClicks = totals.Clicks,
                TotalImpressions = totals.Impressions,
                AverageCtr = totals.Ctr,
                AveragePosition = totals.Position,
            };
        }

        /// <inheritdoc/>
        public async Task<SearchConsoleQueryResult> QueryAsync(SearchConsoleQuery query)
        {
            ArgumentNullException.ThrowIfNull(query);

            var settings = await GetUsableSettingsAsync();
            return settings == null ? SearchConsoleQueryResult.Empty : await QueryRowsCoreAsync(settings, query);
        }

        /// <inheritdoc/>
        public async Task<IReadOnlyList<SearchConsoleRow>> QueryRowsAsync(SearchConsoleQuery query)
            => (await QueryAsync(query)).Rows;

        /// <inheritdoc/>
        public async Task<List<SearchConsoleData>> GetOverviewDataAsync(int days = 30)
        {
            var settings = await GetUsableSettingsAsync();
            if (settings == null)
            {
                return [];
            }

            var context = QueryContext.ForWeb(settings, days);
            var result = await QueryRowsCoreAsync(settings, context.CreateQuery(SearchConsoleDimensions.Date, context.Range.DayCount));
            return ToDailyData(result.Rows);
        }

        /// <inheritdoc/>
        public async Task<List<SearchConsoleQueryData>> GetTopQueriesAsync(int days = 30, int rowLimit = 10)
        {
            var settings = await GetUsableSettingsAsync();
            return settings == null
                ? []
                : await QueryMappedAsync(QueryContext.ForWeb(settings, days), SearchConsoleDimensions.Query, rowLimit,
                    row => CopyMetrics(new SearchConsoleQueryData { Query = row.Keys[0] }, row));
        }

        /// <inheritdoc/>
        public async Task<List<SearchConsolePageData>> GetTopPagesAsync(int days = 30, int rowLimit = 10)
        {
            var settings = await GetUsableSettingsAsync();
            return settings == null
                ? []
                : await QueryMappedAsync(QueryContext.ForWeb(settings, days), SearchConsoleDimensions.Page, rowLimit,
                    row => CopyMetrics(new SearchConsolePageData { Page = row.Keys[0] }, row));
        }

        /// <inheritdoc/>
        public async Task<List<SearchConsoleCountryData>> GetTopCountriesAsync(int days = 30, int rowLimit = 10)
        {
            var settings = await GetUsableSettingsAsync();
            return settings == null
                ? []
                : await QueryMappedAsync(QueryContext.ForWeb(settings, days), SearchConsoleDimensions.Country, rowLimit,
                    row => CopyMetrics(new SearchConsoleCountryData { Country = row.Keys[0] }, row));
        }

        /// <inheritdoc/>
        public async Task<List<SearchConsoleDeviceData>> GetDeviceBreakdownAsync(int days = 30)
        {
            var settings = await GetUsableSettingsAsync();
            return settings == null
                ? []
                : await QueryMappedAsync(QueryContext.ForWeb(settings, days), SearchConsoleDimensions.Device, DeviceRowLimit,
                    row => CopyMetrics(new SearchConsoleDeviceData { Device = row.Keys[0] }, row));
        }

        /// <inheritdoc/>
        public async Task TestConnectionAsync(GoogleSearchConsoleSettings? settings = null)
        {
            settings ??= await _settingsService.GetSettingsAsync();

            if (string.IsNullOrEmpty(settings.ServiceAccountKey) || string.IsNullOrEmpty(settings.SiteUrl))
            {
                throw new GoogleSearchConsoleException(
                    GoogleSearchConsoleErrorKind.NotConfigured, "Chybí property nebo klíč servisního účtu.");
            }

            // Vlastní klient: testovaný klíč může být neuložený a nesmí nahradit sdíleného klienta.
            using var service = _clientProvider.CreateClient(settings.ServiceAccountKey);

            // Zkusíme jednoduchou query pro test připojení (bez cache)
            var request = CreateRequest(new SearchConsoleQuery { Range = SearchConsoleDateRange.ForLastDays(7) }, startRow: 0, rowLimit: 1);
            await ExecuteQueryAsync(service, settings.SiteUrl, request);
        }

        /// <summary>
        /// Načte nastavení, pokud je modul zapnutý a má vyplněnou property i klíč.
        /// </summary>
        /// <returns>Nastavení, nebo <c>null</c>, pokud modul nelze použít.</returns>
        private async Task<GoogleSearchConsoleSettings?> GetUsableSettingsAsync()
        {
            var settings = await _settingsService.GetSettingsAsync();

            return settings.IsEnabled
                && !string.IsNullOrEmpty(settings.ServiceAccountKey)
                && !string.IsNullOrEmpty(settings.SiteUrl)
                    ? settings
                    : null;
        }

        /// <summary>
        /// Převede řádky dimenze <c>date</c> na denní data seřazená podle data.
        /// </summary>
        /// <param name="rows">Řádky s jedinou dimenzí <c>date</c>.</param>
        /// <returns>Denní data; řádky s neplatným datem se přeskočí.</returns>
        private static List<SearchConsoleData> ToDailyData(IEnumerable<SearchConsoleRow> rows)
        {
            var result = new List<SearchConsoleData>();
            foreach (var row in rows)
            {
                if (DateTime.TryParseExact(row.Keys[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                {
                    result.Add(CopyMetrics(new SearchConsoleData { Date = date }, row));
                }
            }

            return result.OrderBy(x => x.Date).ToList();
        }

        /// <summary>
        /// Provede dotaz s jednou dimenzí a řádky převede na model.
        /// </summary>
        /// <typeparam name="T">Typ řádku výsledku.</typeparam>
        /// <param name="context">Společné parametry dotazů stránky.</param>
        /// <param name="dimension">Dimenze.</param>
        /// <param name="rowLimit">Maximální počet řádků.</param>
        /// <param name="map">Převod řádku na model.</param>
        /// <returns>Nový seznam modelů ve stejném pořadí jako vrátilo API.</returns>
        private async Task<List<T>> QueryMappedAsync<T>(QueryContext context, string dimension, int rowLimit, Func<SearchConsoleRow, T> map)
        {
            var result = await QueryRowsCoreAsync(context.Settings, context.CreateQuery(dimension, rowLimit));
            return result.Rows.Select(map).ToList();
        }

        /// <summary>
        /// Provede dotaz přes sdíleného klienta (po stránkách) a výsledek uloží do cache.
        /// </summary>
        /// <remarks>
        /// API vrací řádky seřazené sestupně podle kliknutí, další řazení není potřeba. Klíč cache obsahuje
        /// konkrétní data období, takže se po půlnoci (posunu období) data načtou znovu. Další stránka se načte jen
        /// tehdy, když API vrátilo plnou stránku a požadovaný počet řádků ještě není dosažen.
        /// </remarks>
        /// <param name="settings">Použitelné nastavení (s klíčem a property).</param>
        /// <param name="query">Dotaz.</param>
        /// <returns>Výsledek (případně z cache, neměnit).</returns>
        /// <exception cref="ArgumentException">Dotaz na dimenzi <c>query</c> u typu vyhledávání bez dotazů.</exception>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        private async Task<SearchConsoleQueryResult> QueryRowsCoreAsync(GoogleSearchConsoleSettings settings, SearchConsoleQuery query)
        {
            if (!SearchConsoleSearchTypes.SupportsQueries(query.SearchType)
                && (query.Dimensions.Contains(SearchConsoleDimensions.Query) || query.Filters.Any(f => f.Dimension == SearchConsoleDimensions.Query)))
            {
                throw new ArgumentException($"Typ vyhledávání {query.SearchType} nepodporuje dimenzi query.", nameof(query));
            }

            var siteUrl = settings.SiteUrl!;
            var cacheKey = _cache.BuildKey(siteUrl, query.GetCacheKey());
            if (_cache.TryGet<SearchConsoleQueryResult>(cacheKey, out var cached))
            {
                return cached;
            }

            var maxRows = Math.Clamp(query.MaxRows, 1, SearchConsoleQuery.MaxRowsLimit);
            var service = await _clientProvider.GetClientAsync(settings.ServiceAccountKey!);
            var rows = new List<SearchConsoleRow>();
            DateOnly? firstIncompleteDate = null;
            var receivedRows = 0;

            while (receivedRows < maxRows)
            {
                var pageSize = Math.Min(SearchConsoleQuery.ApiPageSize, maxRows - receivedRows);
                var response = await ExecuteQueryAsync(service, siteUrl, CreateRequest(query, receivedRows, pageSize));
                var page = response.Rows ?? [];
                receivedRows += page.Count;
                firstIncompleteDate ??= ParseDate(response.Metadata?.FirstIncompleteDate);

                foreach (var row in page)
                {
                    if (query.Dimensions.Count == 0 || row.Keys?.Count == query.Dimensions.Count)
                    {
                        rows.Add(CopyMetrics(new SearchConsoleRow { Keys = row.Keys?.ToArray() ?? [] }, row));
                    }
                }

                if (page.Count < pageSize)
                {
                    break;
                }
            }

            var result = new SearchConsoleQueryResult
            {
                Rows = rows,
                FirstIncompleteDate = firstIncompleteDate,
                IsTruncated = receivedRows >= maxRows,
            };

            _cache.Set(cacheKey, result);
            return result;
        }

        /// <summary>
        /// Převede datum z API (<c>yyyy-MM-dd</c>).
        /// </summary>
        /// <param name="value">Text data.</param>
        /// <returns>Datum, nebo <c>null</c> pro prázdnou či neplatnou hodnotu.</returns>
        private static DateOnly? ParseDate(string? value)
            => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

        /// <summary>
        /// Sestaví dotaz na Search Analytics.
        /// </summary>
        /// <param name="query">Dotaz.</param>
        /// <param name="startRow">Index prvního řádku (stránkování).</param>
        /// <param name="rowLimit">Počet řádků stránky (1–<see cref="SearchConsoleQuery.ApiPageSize"/>).</param>
        /// <returns>Dotaz pro API.</returns>
        private static SearchAnalyticsQueryRequest CreateRequest(SearchConsoleQuery query, int startRow, int rowLimit) => new()
        {
            StartDate = query.Range.StartText,
            EndDate = query.Range.EndText,
            Dimensions = query.Dimensions.Count == 0 ? null : query.Dimensions.ToList(),
            Type = SearchConsoleSearchTypes.ToApiValue(query.SearchType),
            DataState = query.DataState == SearchConsoleDataState.All ? "all" : "final",
            DimensionFilterGroups = query.Filters.Count == 0
                ? null
                :
                [
                    new ApiDimensionFilterGroup
                    {
                        GroupType = "and",
                        Filters = query.Filters.Select(f => new ApiDimensionFilter
                        {
                            Dimension = f.Dimension,
                            // Vlastnost se v klientské knihovně jmenuje Operator__ (operator je klíčové slovo C#).
                            Operator__ = ToApiOperator(f.Operator),
                            Expression = f.Expression,
                        }).ToList(),
                    },
                ],
            StartRow = startRow == 0 ? null : startRow,
            RowLimit = rowLimit,
        };

        /// <summary>
        /// Převede operátor filtru na hodnotu API.
        /// </summary>
        /// <param name="op">Operátor.</param>
        /// <returns>Hodnota API.</returns>
        private static string ToApiOperator(SearchConsoleFilterOperator op) => op switch
        {
            SearchConsoleFilterOperator.NotEquals => "notEquals",
            SearchConsoleFilterOperator.Contains => "contains",
            SearchConsoleFilterOperator.NotContains => "notContains",
            SearchConsoleFilterOperator.IncludingRegex => "includingRegex",
            SearchConsoleFilterOperator.ExcludingRegex => "excludingRegex",
            _ => "equals",
        };

        /// <summary>
        /// Zavolá Search Analytics API a chyby převede na <see cref="GoogleSearchConsoleException"/>.
        /// </summary>
        /// <param name="service">Klient Search Console API.</param>
        /// <param name="siteUrl">Property v Search Console.</param>
        /// <param name="request">Dotaz.</param>
        /// <returns>Odpověď API.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        private static async Task<SearchAnalyticsQueryResponse> ExecuteQueryAsync(
            SearchConsoleService service, string siteUrl, SearchAnalyticsQueryRequest request)
        {
            try
            {
                return await service.Searchanalytics.Query(request, siteUrl).ExecuteAsync();
            }
            catch (Exception ex)
            {
                throw GoogleSearchConsoleException.From(ex);
            }
        }

        /// <summary>
        /// Doplní do modelu metriky z řádku API.
        /// </summary>
        /// <typeparam name="T">Typ modelu.</typeparam>
        /// <param name="item">Model řádku.</param>
        /// <param name="row">Řádek odpovědi API.</param>
        /// <returns>Tentýž model s vyplněnými metrikami.</returns>
        private static T CopyMetrics<T>(T item, ApiDataRow row) where T : SearchConsoleMetrics
        {
            item.Clicks = (int)(row.Clicks ?? 0);
            item.Impressions = (int)(row.Impressions ?? 0);
            item.Ctr = row.Ctr ?? 0;
            item.Position = row.Position ?? 0;
            return item;
        }

        /// <summary>
        /// Zkopíruje metriky z obecného řádku do modelu.
        /// </summary>
        /// <typeparam name="T">Typ modelu.</typeparam>
        /// <param name="item">Model řádku.</param>
        /// <param name="row">Obecný řádek výsledku.</param>
        /// <returns>Tentýž model s vyplněnými metrikami.</returns>
        private static T CopyMetrics<T>(T item, SearchConsoleMetrics row) where T : SearchConsoleMetrics
        {
            item.Clicks = row.Clicks;
            item.Impressions = row.Impressions;
            item.Ctr = row.Ctr;
            item.Position = row.Position;
            return item;
        }

        /// <summary>
        /// Společné parametry dotazů jedné stránky: nastavení, období, typ vyhledávání, stav dat a filtry.
        /// </summary>
        /// <param name="Settings">Použitelné nastavení.</param>
        /// <param name="Range">Období.</param>
        /// <param name="SearchType">Typ vyhledávání.</param>
        /// <param name="DataState">Stav dat.</param>
        /// <param name="Filters">Filtry.</param>
        private sealed record QueryContext(
            GoogleSearchConsoleSettings Settings,
            SearchConsoleDateRange Range,
            SearchConsoleSearchType SearchType,
            SearchConsoleDataState DataState,
            IReadOnlyList<SearchConsoleFilter> Filters)
        {
            /// <summary>
            /// Kontext webového vyhledávání s finálními daty a bez filtrů (starší metody rozhraní).
            /// </summary>
            /// <param name="settings">Použitelné nastavení.</param>
            /// <param name="days">Počet dní.</param>
            /// <returns>Kontext.</returns>
            public static QueryContext ForWeb(GoogleSearchConsoleSettings settings, int days)
                => new(settings, SearchConsoleDateRange.ForLastDays(days), SearchConsoleSearchType.Web, SearchConsoleDataState.Final, []);

            /// <summary>
            /// Vytvoří dotaz s jednou dimenzí.
            /// </summary>
            /// <param name="dimension">Dimenze.</param>
            /// <param name="maxRows">Maximální počet řádků.</param>
            /// <returns>Dotaz.</returns>
            public SearchConsoleQuery CreateQuery(string dimension, int maxRows) => new()
            {
                Range = Range,
                Dimensions = [dimension],
                SearchType = SearchType,
                DataState = DataState,
                Filters = Filters,
                MaxRows = maxRows,
            };
        }
    }
}
