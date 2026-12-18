using PV.GoogleSearchConsoleModule.Indexing.Indexes;
using PV.GoogleSearchConsoleModule.Indexing.Models;
using YesSql;
using YesSql.Services;

namespace PV.GoogleSearchConsoleModule.Indexing.Services
{
    /// <summary>
    /// Filtr přehledu sledovaných stránek.
    /// </summary>
    public enum IndexingPageFilter
    {
        /// <summary>Všechny stránky.</summary>
        All,

        /// <summary>Stránky v indexu Google (verdikt <c>PASS</c> nebo <c>PARTIAL</c>).</summary>
        Indexed,

        /// <summary>Stránky mimo index (verdikt <c>FAIL</c> nebo <c>NEUTRAL</c>).</summary>
        NotIndexed,

        /// <summary>Stránky, které se ještě nekontrolovaly.</summary>
        NotInspected,

        /// <summary>Stránky, jejichž poslední kontrola selhala.</summary>
        Failed,
    }

    /// <summary>
    /// Počty sledovaných stránek pro přehled.
    /// </summary>
    /// <param name="Total">Všechny sledované stránky.</param>
    /// <param name="Indexed">V indexu.</param>
    /// <param name="NotIndexed">Mimo index.</param>
    /// <param name="NotInspected">Ještě nekontrolované.</param>
    /// <param name="Failed">S chybou poslední kontroly.</param>
    /// <param name="Queued">Čekající mimo běžný interval (nové a změněné).</param>
    public sealed record IndexingSummary(int Total, int Indexed, int NotIndexed, int NotInspected, int Failed, int Queued);

    /// <summary>
    /// Skupina stránek se stejným stavem pokrytí podle Googlu.
    /// </summary>
    /// <param name="CoverageState">Stav pokrytí anglicky, jak je v indexu (hodnota filtru).</param>
    /// <param name="IsIndexed">Zda jsou stránky skupiny v indexu.</param>
    /// <param name="Count">Počet stránek.</param>
    public sealed record IndexingReason(string CoverageState, bool IsIndexed, int Count);

    /// <summary>
    /// Čtení sledovaných stránek a jejich počtů pro administraci.
    /// </summary>
    public sealed class IndexingQueryService
    {
        /// <summary>Verdikty stránek v indexu.</summary>
        private static readonly string[] IndexedVerdicts = ["PASS", "PARTIAL"];

        /// <summary>Verdikty stránek mimo index.</summary>
        private static readonly string[] NotIndexedVerdicts = ["FAIL", "NEUTRAL"];

        private readonly ISession _session;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="session">YesSql session.</param>
        public IndexingQueryService(ISession session)
        {
            _session = session;
        }

        /// <summary>
        /// Spočítá sledované stránky podle stavu.
        /// </summary>
        /// <returns>Počty.</returns>
        public async Task<IndexingSummary> GetSummaryAsync()
        {
            var never = IndexingPageIndexProvider.NeverInspected;
            var regular = (int)IndexingPriority.Regular;

            return new IndexingSummary(
                await _session.QueryIndex<IndexingPageIndex>().CountAsync(),
                await _session.QueryIndex<IndexingPageIndex>(x => x.Verdict.IsIn(IndexedVerdicts)).CountAsync(),
                await _session.QueryIndex<IndexingPageIndex>(x => x.Verdict.IsIn(NotIndexedVerdicts)).CountAsync(),
                await _session.QueryIndex<IndexingPageIndex>(x => x.LastInspectedUtc == never).CountAsync(),
                await _session.QueryIndex<IndexingPageIndex>(x => x.HasError).CountAsync(),
                await _session.QueryIndex<IndexingPageIndex>(x => x.Priority < regular).CountAsync());
        }

        /// <summary>
        /// Vrátí stránku přehledu sledovaných stránek.
        /// </summary>
        /// <param name="filter">Filtr stavu.</param>
        /// <param name="search">Hledaný text v adrese nebo názvu (nepovinný).</param>
        /// <param name="reason">Stav pokrytí podle Googlu (nepovinný, hodnota z <see cref="GetReasonsAsync"/>).</param>
        /// <param name="skip">Kolik záznamů přeskočit.</param>
        /// <param name="take">Kolik záznamů vrátit.</param>
        /// <returns>Stránky a celkový počet odpovídajících záznamů.</returns>
        public async Task<(List<IndexingPage> Items, int Total)> GetPagesAsync(IndexingPageFilter filter, string? search, string? reason, int skip, int take)
        {
            var query = _session.Query<IndexingPage, IndexingPageIndex>();
            var never = IndexingPageIndexProvider.NeverInspected;

            query = filter switch
            {
                IndexingPageFilter.Indexed => query.Where(x => x.Verdict.IsIn(IndexedVerdicts)),
                IndexingPageFilter.NotIndexed => query.Where(x => x.Verdict.IsIn(NotIndexedVerdicts)),
                IndexingPageFilter.NotInspected => query.Where(x => x.LastInspectedUtc == never),
                IndexingPageFilter.Failed => query.Where(x => x.HasError),
                _ => query,
            };

            if (!string.IsNullOrWhiteSpace(search))
            {
                var text = search.Trim();
                query = query.Where(x => x.Url.Contains(text) || x.DisplayText!.Contains(text));
            }

            if (!string.IsNullOrEmpty(reason))
            {
                query = query.Where(x => x.CoverageState == reason);
            }

            var total = await query.CountAsync();
            var items = (await query.OrderBy(x => x.Url).Skip(skip).Take(take).ListAsync()).ToList();
            return (items, total);
        }

        /// <summary>
        /// Seskupí zkontrolované stránky podle stavu pokrytí od Googlu: nejdřív stránky mimo index, v rámci skupiny
        /// podle počtu sestupně. Čte jen index (bez dokumentů).
        /// </summary>
        /// <returns>Skupiny.</returns>
        public async Task<List<IndexingReason>> GetReasonsAsync()
        {
            var rows = await _session.QueryIndex<IndexingPageIndex>(x => x.CoverageState != null && x.Verdict != null).ListAsync();

            return rows
                .GroupBy(row => row.CoverageState!, StringComparer.Ordinal)
                .Select(group => new IndexingReason(
                    group.Key,
                    group.Any(row => IndexedVerdicts.Contains(row.Verdict)),
                    group.Count()))
                .OrderBy(reason => reason.IsIndexed)
                .ThenByDescending(reason => reason.Count)
                .ThenBy(reason => reason.CoverageState, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// Najde sledovanou stránku podle položky obsahu.
        /// </summary>
        /// <param name="contentItemId">Id položky obsahu.</param>
        /// <returns>Stránka, nebo <c>null</c>.</returns>
        public async Task<IndexingPage?> GetPageAsync(string contentItemId)
            => await _session.Query<IndexingPage, IndexingPageIndex>(x => x.ContentItemId == contentItemId).FirstOrDefaultAsync();
    }
}
