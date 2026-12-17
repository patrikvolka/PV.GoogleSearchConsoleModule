using System.Globalization;
using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Analýzy nad daty Search Analytics (příležitosti, srovnání období, detail stránky a dotazu, kanibalizace,
    /// souhrn stránky pro panel v editoru obsahu).
    /// </summary>
    /// <remarks>
    /// Stejně jako <see cref="IGoogleSearchConsoleService"/> vrací pro nenakonfigurovaný modul prázdná data a chyby API
    /// propaguje jako <see cref="GoogleSearchConsoleException"/>.
    /// </remarks>
    public interface ISearchConsoleAnalysisService
    {
        /// <summary>
        /// Načte příležitosti: dotazy „na dosah“ a stránky s nízkým CTR vůči pozici.
        /// </summary>
        /// <param name="options">
        /// Období, typ vyhledávání, filtr značky a čerstvá data. U typů bez dotazů a pozice vrátí
        /// <see cref="SearchConsoleOpportunitiesData.IsSupported"/> = <c>false</c>.
        /// </param>
        /// <returns>Data záložky Příležitosti.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<SearchConsoleOpportunitiesData> GetOpportunitiesAsync(SearchConsoleReportOptions options);

        /// <summary>
        /// Srovná aktuální období s předchozím obdobím nebo se stejným obdobím o rok dříve: souhrnné metriky, dotazy
        /// a stránky s největším poklesem a růstem, nové a ztracené dotazy.
        /// </summary>
        /// <param name="options">
        /// Období, typ vyhledávání a filtr značky. Čerstvá data se ignorují: neúplné poslední dny by srovnání zkreslily.
        /// </param>
        /// <param name="mode">Se kterým obdobím srovnávat.</param>
        /// <returns>Data záložky Srovnání.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<SearchConsoleComparisonData> GetComparisonAsync(SearchConsoleReportOptions options, SearchConsoleComparisonMode mode);

        /// <summary>
        /// Načte detail jedné stránky (souhrn, vývoj v čase, její dotazy) nebo jednoho dotazu (souhrn, vývoj v čase,
        /// stránky, které se na něj zobrazují).
        /// </summary>
        /// <param name="options">Období, typ vyhledávání, filtr značky a čerstvá data.</param>
        /// <param name="kind">Druh detailu.</param>
        /// <param name="key">Přesná URL stránky nebo přesný text dotazu (jak je vrací API).</param>
        /// <returns>
        /// Data detailu. Detail dotazu u typu vyhledávání bez dotazů vrátí <see cref="SearchConsoleDetailData.IsSupported"/>
        /// = <c>false</c>; detail stránky pak obsahuje jen souhrn a vývoj.
        /// </returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<SearchConsoleDetailData> GetDetailAsync(SearchConsoleReportOptions options, SearchConsoleDetailKind kind, string key);

        /// <summary>
        /// Najde kanibalizaci: dotazy, o jejichž zobrazení se dělí více stránek webu.
        /// </summary>
        /// <param name="options">Období, typ vyhledávání, filtr značky a čerstvá data.</param>
        /// <returns>Data záložky Kanibalizace; u typů bez dotazů <see cref="SearchConsoleCannibalizationData.IsSupported"/> = <c>false</c>.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<SearchConsoleCannibalizationData> GetCannibalizationAsync(SearchConsoleReportOptions options);

        /// <summary>
        /// Načte souhrn jedné stránky webu (všech variant její adresy) pro panel v editoru obsahu: metriky za období
        /// a za předchozí období, varianty adresy, nejčastější dotazy a tipy na zlepšení.
        /// </summary>
        /// <param name="options">Období, typ vyhledávání, filtr značky a čerstvá data.</param>
        /// <param name="pageRegex">
        /// Regulární výraz (RE2) pro dimenzi <c>page</c>, který zachytí varianty adresy stránky
        /// (viz <see cref="SearchConsolePageAddress.BuildPageRegex"/>).
        /// </param>
        /// <returns>Souhrn stránky; bez dat jsou metriky nulové a seznamy prázdné.</returns>
        /// <exception cref="GoogleSearchConsoleException">Volání API selhalo.</exception>
        Task<SearchConsolePageSummaryData> GetPageSummaryAsync(SearchConsoleReportOptions options, string pageRegex);
    }

    /// <summary>
    /// Implementace <see cref="ISearchConsoleAnalysisService"/> nad <see cref="IGoogleSearchConsoleService.QueryAsync"/>.
    /// </summary>
    /// <remarks>
    /// Každá metoda nejdřív načte nastavení: settings service si ho pamatuje na request, takže paralelní dotazy potom
    /// už nesahají na YesSql session.
    /// </remarks>
    public class SearchConsoleAnalysisService : ISearchConsoleAnalysisService
    {
        /// <summary>
        /// Kolik nejčastějších dotazů a stránek se analyzuje. API je vrací seřazené podle kliknutí, řádky s málo
        /// zobrazeními na konci seznamu by výsledek stejně neovlivnily.
        /// </summary>
        private const int AnalyzedRows = 5000;

        /// <summary>Počet řádků v tabulkách srovnání.</summary>
        private const int ComparisonTake = 20;

        /// <summary>Počet souvisejících dotazů nebo stránek v detailu.</summary>
        private const int DetailRelatedRows = 250;

        /// <summary>
        /// Počet kombinací dotaz × stránka pro kanibalizaci (dvě volání API po 25 000 řádcích). Kombinace jsou seřazené
        /// podle kliknutí, vzácné dotazy na konci výsledek stejně neovlivní.
        /// </summary>
        private const int CannibalizationRows = 50_000;

        /// <summary>Počet nejčastějších dotazů v souhrnu stránky.</summary>
        private const int SummaryQueryRows = 10;

        /// <summary>Nejvyšší počet variant adresy v souhrnu stránky.</summary>
        private const int SummaryPageRows = 20;

        private readonly IGoogleSearchConsoleService _searchConsoleService;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="searchConsoleService">Služba pro dotazy na Search Analytics API.</param>
        /// <param name="settingsService">Služba pro načtení nastavení (výchozí období, výraz značky).</param>
        public SearchConsoleAnalysisService(
            IGoogleSearchConsoleService searchConsoleService,
            IGoogleSearchConsoleSettingsService settingsService)
        {
            _searchConsoleService = searchConsoleService;
            _settingsService = settingsService;
        }

        /// <inheritdoc/>
        public async Task<SearchConsoleOpportunitiesData> GetOpportunitiesAsync(SearchConsoleReportOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);

            var settings = await _settingsService.GetSettingsAsync();
            var range = SearchConsoleReportFilters.GetRange(options, settings);

            var data = new SearchConsoleOpportunitiesData
            {
                Days = range.DayCount,
                StartDate = range.Start,
                EndDate = range.End,
                SearchType = options.SearchType,
                Brand = SearchConsoleReportFilters.IsBrandFilterActive(options, settings.BrandRegex) ? options.Brand : SearchConsoleBrandFilter.All,
                IncludesFreshData = options.IncludeFreshData,
                IsSupported = SearchConsoleSearchTypes.SupportsQueries(options.SearchType),
            };

            if (!data.IsSupported)
            {
                return data;
            }

            var filters = SearchConsoleReportFilters.Build(options, settings.BrandRegex);
            var dataState = SearchConsoleReportFilters.GetDataState(options);

            var queriesTask = _searchConsoleService.QueryRowsAsync(CreateQuery(range, SearchConsoleDimensions.Query, options.SearchType, dataState, filters, AnalyzedRows));
            var pagesTask = _searchConsoleService.QueryRowsAsync(CreateQuery(range, SearchConsoleDimensions.Page, options.SearchType, dataState, filters, AnalyzedRows));
            await Task.WhenAll(queriesTask, pagesTask);

            data.StrikingDistance = SearchConsoleOpportunityAnalyzer.FindStrikingDistance(await queriesTask);
            data.LowCtrPages = SearchConsoleOpportunityAnalyzer.FindLowCtr(await pagesTask);
            return data;
        }

        /// <inheritdoc/>
        public async Task<SearchConsoleComparisonData> GetComparisonAsync(SearchConsoleReportOptions options, SearchConsoleComparisonMode mode)
        {
            ArgumentNullException.ThrowIfNull(options);

            // Srovnání vždy s finálními daty, neúplné poslední dny by aktuální období znevýhodnily.
            options = options with { IncludeFreshData = false };

            var settings = await _settingsService.GetSettingsAsync();
            var current = SearchConsoleReportFilters.GetRange(options, settings);
            var previous = mode == SearchConsoleComparisonMode.YearOverYear ? current.YearAgo() : current.PreviousPeriod();
            var filters = SearchConsoleReportFilters.Build(options, settings.BrandRegex);
            var queriesSupported = SearchConsoleSearchTypes.SupportsQueries(options.SearchType);

            SearchConsoleQuery Query(SearchConsoleDateRange range, string dimension, int maxRows)
                => CreateQuery(range, dimension, options.SearchType, SearchConsoleDataState.Final, filters, maxRows);

            var currentDaysTask = _searchConsoleService.QueryAsync(Query(current, SearchConsoleDimensions.Date, current.DayCount));
            var previousDaysTask = _searchConsoleService.QueryAsync(Query(previous, SearchConsoleDimensions.Date, previous.DayCount));
            var currentPagesTask = _searchConsoleService.QueryAsync(Query(current, SearchConsoleDimensions.Page, AnalyzedRows));
            var previousPagesTask = _searchConsoleService.QueryAsync(Query(previous, SearchConsoleDimensions.Page, AnalyzedRows));
            var currentQueriesTask = queriesSupported
                ? _searchConsoleService.QueryAsync(Query(current, SearchConsoleDimensions.Query, AnalyzedRows))
                : Task.FromResult(SearchConsoleQueryResult.Empty);
            var previousQueriesTask = queriesSupported
                ? _searchConsoleService.QueryAsync(Query(previous, SearchConsoleDimensions.Query, AnalyzedRows))
                : Task.FromResult(SearchConsoleQueryResult.Empty);

            await Task.WhenAll(currentDaysTask, previousDaysTask, currentPagesTask, previousPagesTask, currentQueriesTask, previousQueriesTask);

            var pages = SearchConsoleComparison.Compare((await currentPagesTask).Rows, (await previousPagesTask).Rows);
            var queries = SearchConsoleComparison.Compare((await currentQueriesTask).Rows, (await previousQueriesTask).Rows);

            return new SearchConsoleComparisonData
            {
                Days = current.DayCount,
                StartDate = current.Start,
                EndDate = current.End,
                ComparisonStartDate = previous.Start,
                ComparisonEndDate = previous.End,
                Mode = mode,
                SearchType = options.SearchType,
                Brand = SearchConsoleReportFilters.IsBrandFilterActive(options, settings.BrandRegex) ? options.Brand : SearchConsoleBrandFilter.All,
                QueriesSupported = queriesSupported,
                ComparisonStartsBeforeRetention = previous.StartsBeforeRetention,
                IsTruncated = (await currentPagesTask).IsTruncated || (await previousPagesTask).IsTruncated
                    || (await currentQueriesTask).IsTruncated || (await previousQueriesTask).IsTruncated,
                Current = SearchConsoleTotals.From((await currentDaysTask).Rows),
                Previous = SearchConsoleTotals.From((await previousDaysTask).Rows),
                QueryDeclines = SearchConsoleComparison.TopDeclines(queries, ComparisonTake),
                QueryGains = SearchConsoleComparison.TopGains(queries, ComparisonTake),
                NewQueries = SearchConsoleComparison.TopNew(queries, ComparisonTake),
                LostQueries = SearchConsoleComparison.TopLost(queries, ComparisonTake),
                PageDeclines = SearchConsoleComparison.TopDeclines(pages, ComparisonTake),
                PageGains = SearchConsoleComparison.TopGains(pages, ComparisonTake),
            };
        }

        /// <inheritdoc/>
        public async Task<SearchConsoleDetailData> GetDetailAsync(SearchConsoleReportOptions options, SearchConsoleDetailKind kind, string key)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentException.ThrowIfNullOrEmpty(key);

            var settings = await _settingsService.GetSettingsAsync();
            var range = SearchConsoleReportFilters.GetRange(options, settings);
            var queriesSupported = SearchConsoleSearchTypes.SupportsQueries(options.SearchType);

            var data = new SearchConsoleDetailData
            {
                Kind = kind,
                Key = key,
                Days = range.DayCount,
                StartDate = range.Start,
                EndDate = range.End,
                SearchType = options.SearchType,
                Brand = SearchConsoleReportFilters.IsBrandFilterActive(options, settings.BrandRegex) ? options.Brand : SearchConsoleBrandFilter.All,
                IncludesFreshData = options.IncludeFreshData,
                IsSupported = queriesSupported,
            };

            // Detail dotazu bez dimenze query nejde; detail stránky ukáže aspoň souhrn a vývoj.
            if (kind == SearchConsoleDetailKind.Query && !queriesSupported)
            {
                return data;
            }

            var filters = SearchConsoleReportFilters.Build(options, settings.BrandRegex)
                .Append(new SearchConsoleFilter(
                    kind == SearchConsoleDetailKind.Page ? SearchConsoleDimensions.Page : SearchConsoleDimensions.Query,
                    SearchConsoleFilterOperator.Equals,
                    key))
                .ToList();
            var dataState = SearchConsoleReportFilters.GetDataState(options);

            var daysTask = _searchConsoleService.QueryAsync(CreateQuery(range, SearchConsoleDimensions.Date, options.SearchType, dataState, filters, range.DayCount));
            var relatedTask = queriesSupported
                ? _searchConsoleService.QueryAsync(CreateQuery(
                    range,
                    kind == SearchConsoleDetailKind.Page ? SearchConsoleDimensions.Query : SearchConsoleDimensions.Page,
                    options.SearchType,
                    dataState,
                    filters,
                    DetailRelatedRows))
                : Task.FromResult(SearchConsoleQueryResult.Empty);

            await Task.WhenAll(daysTask, relatedTask);

            var days = await daysTask;
            var related = await relatedTask;

            data.OverviewData = days.Rows
                .Select(r => DateTime.TryParseExact(r.Keys[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                    ? new SearchConsoleData { Date = date, Clicks = r.Clicks, Impressions = r.Impressions, Ctr = r.Ctr, Position = r.Position }
                    : null)
                .OfType<SearchConsoleData>()
                .OrderBy(d => d.Date)
                .ToList();
            data.Totals = SearchConsoleTotals.From(data.OverviewData);
            data.FirstIncompleteDate = days.FirstIncompleteDate;
            data.Related = related.Rows;
            data.RelatedTruncated = related.IsTruncated;
            return data;
        }

        /// <inheritdoc/>
        public async Task<SearchConsoleCannibalizationData> GetCannibalizationAsync(SearchConsoleReportOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);

            var settings = await _settingsService.GetSettingsAsync();
            var range = SearchConsoleReportFilters.GetRange(options, settings);

            var data = new SearchConsoleCannibalizationData
            {
                Days = range.DayCount,
                StartDate = range.Start,
                EndDate = range.End,
                SearchType = options.SearchType,
                Brand = SearchConsoleReportFilters.IsBrandFilterActive(options, settings.BrandRegex) ? options.Brand : SearchConsoleBrandFilter.All,
                IncludesFreshData = options.IncludeFreshData,
                IsSupported = SearchConsoleSearchTypes.SupportsQueries(options.SearchType),
            };

            if (!data.IsSupported)
            {
                return data;
            }

            var result = await _searchConsoleService.QueryAsync(new SearchConsoleQuery
            {
                Range = range,
                Dimensions = [SearchConsoleDimensions.Query, SearchConsoleDimensions.Page],
                SearchType = options.SearchType,
                DataState = SearchConsoleReportFilters.GetDataState(options),
                Filters = SearchConsoleReportFilters.Build(options, settings.BrandRegex),
                MaxRows = CannibalizationRows,
            });

            data.IsTruncated = result.IsTruncated;
            data.Items = SearchConsoleCannibalizationAnalyzer.Find(result.Rows);
            return data;
        }

        /// <inheritdoc/>
        public async Task<SearchConsolePageSummaryData> GetPageSummaryAsync(SearchConsoleReportOptions options, string pageRegex)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentException.ThrowIfNullOrEmpty(pageRegex);

            var settings = await _settingsService.GetSettingsAsync();
            var range = SearchConsoleReportFilters.GetRange(options, settings);
            var previous = range.PreviousPeriod();
            var dataState = SearchConsoleReportFilters.GetDataState(options);
            var filters = SearchConsoleReportFilters.Build(options, settings.BrandRegex)
                .Append(new SearchConsoleFilter(SearchConsoleDimensions.Page, SearchConsoleFilterOperator.IncludingRegex, pageRegex))
                .ToList();

            SearchConsoleQuery Query(SearchConsoleDateRange period, string dimension, int maxRows)
                => CreateQuery(period, dimension, options.SearchType, dataState, filters, maxRows);

            var currentTask = _searchConsoleService.QueryRowsAsync(Query(range, SearchConsoleDimensions.Date, range.DayCount));
            var previousTask = _searchConsoleService.QueryRowsAsync(Query(previous, SearchConsoleDimensions.Date, previous.DayCount));
            var pagesTask = _searchConsoleService.QueryRowsAsync(Query(range, SearchConsoleDimensions.Page, SummaryPageRows));
            var queriesTask = SearchConsoleSearchTypes.SupportsQueries(options.SearchType)
                ? _searchConsoleService.QueryRowsAsync(Query(range, SearchConsoleDimensions.Query, SummaryQueryRows))
                : Task.FromResult<IReadOnlyList<SearchConsoleRow>>([]);

            await Task.WhenAll(currentTask, previousTask, pagesTask, queriesTask);

            var current = SearchConsoleTotals.From(await currentTask);
            var expectedCtr = current.Position > 0 ? SearchConsoleCtrCurve.GetExpectedCtr(current.Position) : 0;
            var enoughImpressions = current.Impressions >= SearchConsoleOpportunityAnalyzer.DefaultMinImpressions;

            return new SearchConsolePageSummaryData
            {
                Days = range.DayCount,
                StartDate = range.Start,
                EndDate = range.End,
                Current = current,
                Previous = SearchConsoleTotals.From(await previousTask),
                Pages = (await pagesTask).OrderByDescending(r => r.Impressions).ToList(),
                TopQueries = await queriesTask,
                ExpectedCtr = expectedCtr,
                IsStrikingDistance = enoughImpressions
                    && current.Position >= SearchConsoleOpportunityAnalyzer.StrikingDistanceMinPosition
                    && current.Position < SearchConsoleOpportunityAnalyzer.StrikingDistanceMaxPosition,
                IsLowCtr = enoughImpressions
                    && current.Position > 0
                    && current.Position <= SearchConsoleOpportunityAnalyzer.LowCtrMaxPosition
                    && current.Ctr < expectedCtr * SearchConsoleOpportunityAnalyzer.LowCtrRatio,
            };
        }

        /// <summary>
        /// Sestaví dotaz s jednou dimenzí pro analýzu.
        /// </summary>
        /// <param name="range">Období.</param>
        /// <param name="dimension">Dimenze.</param>
        /// <param name="searchType">Typ vyhledávání.</param>
        /// <param name="dataState">Stav dat.</param>
        /// <param name="filters">Filtry.</param>
        /// <param name="maxRows">Maximální počet řádků.</param>
        /// <returns>Dotaz.</returns>
        private static SearchConsoleQuery CreateQuery(
            SearchConsoleDateRange range,
            string dimension,
            SearchConsoleSearchType searchType,
            SearchConsoleDataState dataState,
            IReadOnlyList<SearchConsoleFilter> filters,
            int maxRows) => new()
        {
            Range = range,
            Dimensions = [dimension],
            SearchType = searchType,
            DataState = dataState,
            Filters = filters,
            MaxRows = maxRows,
        };
    }
}
