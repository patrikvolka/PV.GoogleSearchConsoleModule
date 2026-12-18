using OrchardCore.Autoroute.Core.Indexes;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Modules;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Indexing.Indexes;
using PV.GoogleSearchConsoleModule.Indexing.Models;
using PV.GoogleSearchConsoleModule.Services;
using YesSql;
using YesSql.Services;

namespace PV.GoogleSearchConsoleModule.Indexing.Services
{
    /// <summary>
    /// Výsledek synchronizace sledovaných stránek.
    /// </summary>
    /// <param name="Succeeded">Zda se synchronizace provedla (adresy šlo sestavit).</param>
    /// <param name="Added">Počet nově sledovaných stránek.</param>
    /// <param name="Updated">Počet stránek se změněnou adresou, obsahem nebo názvem.</param>
    /// <param name="Removed">Počet stránek, které už nejsou publikované.</param>
    public sealed record IndexingSyncResult(bool Succeeded, int Added, int Updated, int Removed);

    /// <summary>
    /// Udržuje seznam sledovaných stránek (<see cref="IndexingPage"/>) v souladu s publikovaným obsahem: přidá nové
    /// položky s Autoroute, u změněných položek je posune ve frontě dopředu a nepublikované odebere.
    /// </summary>
    public sealed class IndexingPageSync
    {
        /// <summary>Velikost dávky při čtení indexů a dokumentů.</summary>
        private const int BatchSize = 500;

        private readonly ISession _session;
        private readonly ISiteService _siteService;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly IClock _clock;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="session">YesSql session.</param>
        /// <param name="siteService">Nastavení webu (základní URL, domovská stránka).</param>
        /// <param name="settingsService">Nastavení modulu (property).</param>
        /// <param name="clock">Hodiny.</param>
        public IndexingPageSync(
            ISession session,
            ISiteService siteService,
            IGoogleSearchConsoleSettingsService settingsService,
            IClock clock)
        {
            _session = session;
            _siteService = siteService;
            _settingsService = settingsService;
            _clock = clock;
        }

        /// <summary>
        /// Porovná sledované stránky s publikovaným obsahem a uloží změny. Do <paramref name="state"/> zapíše čas
        /// synchronizace, případně chybu <see cref="IndexingState.BaseUrlMissingError"/>; stav neukládá.
        /// </summary>
        /// <param name="state">Stav kontroly indexace.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Souhrn změn.</returns>
        public async Task<IndexingSyncResult> SyncAsync(IndexingState state, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(state);

            var now = _clock.UtcNow;
            var settings = await _settingsService.GetSettingsAsync();
            var site = await _siteService.GetSiteSettingsAsync();
            var builder = IndexingAddressBuilder.Create(settings.SiteUrl, site.BaseUrl);
            if (builder == null)
            {
                state.LastError = IndexingState.BaseUrlMissingError;
                state.LastErrorUtc = now;
                return new IndexingSyncResult(false, 0, 0, 0);
            }

            var homeId = site.HomeRoute?.TryGetValue("contentItemId", out var value) == true ? value?.ToString() : null;
            var targets = await LoadTargetsAsync(builder, homeId, cancellationToken);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            int updated = 0, removed = 0, added = 0;

            // Po přidání sloupce indexu se dokumenty uloží všechny znovu, aby se sloupec doplnil.
            var reindex = state.IndexVersion < IndexingState.CurrentIndexVersion;

            // Dva průchody: nejdřív Id dokumentů (bez změn), pak dokumenty podle Id. Stránkování přes Skip by se
            // po smazání dokumentů posunulo (YesSql před dotazem odešle čekající změny).
            foreach (var chunk in (await LoadDocumentIdsAsync(cancellationToken)).Chunk(BatchSize))
            {
                cancellationToken.ThrowIfCancellationRequested();

                foreach (var page in await _session.GetAsync<IndexingPage>(chunk))
                {
                    if (!seen.Add(page.ContentItemId) || !targets.TryGetValue(page.ContentItemId, out var target))
                    {
                        // Položka už není publikovaná (nebo duplicitní dokument téže položky).
                        _session.Delete(page);
                        removed++;
                        continue;
                    }

                    var changed = Apply(page, target);
                    if (changed || reindex)
                    {
                        await _session.SaveAsync(page);
                    }

                    if (changed)
                    {
                        updated++;
                    }
                }

                await _session.SaveChangesAsync();
            }

            foreach (var (contentItemId, target) in targets)
            {
                if (seen.Contains(contentItemId))
                {
                    continue;
                }

                await _session.SaveAsync(new IndexingPage
                {
                    ContentItemId = contentItemId,
                    ContentType = target.ContentType,
                    DisplayText = target.DisplayText,
                    Url = target.Url,
                    ContentChangedUtc = target.ChangedUtc,
                    DiscoveredUtc = now,
                    Priority = IndexingPriority.New,
                });

                if (++added % BatchSize == 0)
                {
                    await _session.SaveChangesAsync();
                }
            }

            await _session.SaveChangesAsync();

            state.LastSyncUtc = now;
            state.IndexVersion = IndexingState.CurrentIndexVersion;
            if (state.LastError == IndexingState.BaseUrlMissingError)
            {
                state.LastError = null;
                state.LastErrorUtc = null;
            }

            return new IndexingSyncResult(true, added, updated, removed);
        }

        /// <summary>
        /// Načte publikované položky s cestou Autoroute (a domovskou stránku) a sestaví jejich adresy.
        /// </summary>
        /// <param name="builder">Sestavení adres.</param>
        /// <param name="homeId">Id položky domovské stránky, nebo <c>null</c>.</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Cílový stav podle Id položky.</returns>
        private async Task<Dictionary<string, SyncTarget>> LoadTargetsAsync(
            IndexingAddressBuilder builder, string? homeId, CancellationToken cancellationToken)
        {
            // Cesty publikovaných položek; vnořené položky (ContainedContentItemId) nemají vlastní stránku.
            var paths = new Dictionary<string, string?>(StringComparer.Ordinal);
            for (var skip = 0; ; skip += BatchSize)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var rows = (await _session.QueryIndex<AutoroutePartIndex>(x => x.Published && x.ContainedContentItemId == null)
                    .OrderBy(x => x.Id)
                    .Skip(skip)
                    .Take(BatchSize)
                    .ListAsync()).ToList();

                foreach (var row in rows.Where(row => !string.IsNullOrWhiteSpace(row.ContentItemId) && !string.IsNullOrWhiteSpace(row.Path)))
                {
                    paths[row.ContentItemId] = row.Path;
                }

                if (rows.Count < BatchSize)
                {
                    break;
                }
            }

            if (!string.IsNullOrEmpty(homeId))
            {
                paths.TryAdd(homeId, null);
            }

            var targets = new Dictionary<string, SyncTarget>(StringComparer.Ordinal);
            foreach (var chunk in paths.Keys.Chunk(BatchSize))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var items = await _session.QueryIndex<ContentItemIndex>(x => x.Published && x.ContentItemId.IsIn(chunk)).ListAsync();
                foreach (var item in items)
                {
                    var isHome = string.Equals(item.ContentItemId, homeId, StringComparison.Ordinal);
                    var url = builder.Build(paths[item.ContentItemId], isHome);
                    if (url == null)
                    {
                        continue;
                    }

                    var changed = item.PublishedUtc > item.ModifiedUtc ? item.PublishedUtc : item.ModifiedUtc;
                    targets[item.ContentItemId] = new SyncTarget(url, item.ContentType, item.DisplayText, changed);
                }
            }

            return targets;
        }

        /// <summary>
        /// Přenese cílový stav do sledované stránky a podle změn ji posune ve frontě.
        /// </summary>
        /// <param name="page">Sledovaná stránka.</param>
        /// <param name="target">Cílový stav podle publikovaného obsahu.</param>
        /// <returns><c>true</c>, pokud se stránka změnila.</returns>
        private static bool Apply(IndexingPage page, SyncTarget target)
        {
            var changed = false;

            if (!string.Equals(page.Url, target.Url, StringComparison.Ordinal))
            {
                // Nová adresa je pro Google nová stránka.
                page.Url = target.Url;
                page.Priority = IndexingPriority.New;
                changed = true;
            }

            if (target.ChangedUtc is { } changedUtc && (page.ContentChangedUtc == null || changedUtc > page.ContentChangedUtc))
            {
                page.ContentChangedUtc = changedUtc;
                if (page.Priority == IndexingPriority.Regular && page.LastInspectedUtc < changedUtc)
                {
                    page.Priority = IndexingPriority.Changed;
                }

                changed = true;
            }

            if (!string.Equals(page.DisplayText, target.DisplayText, StringComparison.Ordinal)
                || !string.Equals(page.ContentType, target.ContentType, StringComparison.Ordinal))
            {
                page.DisplayText = target.DisplayText;
                page.ContentType = target.ContentType;
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// Načte Id všech dokumentů sledovaných stránek (po dávkách, dokumenty se hned uvolní z paměti session).
        /// </summary>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Id dokumentů.</returns>
        private async Task<List<long>> LoadDocumentIdsAsync(CancellationToken cancellationToken)
        {
            var ids = new List<long>();
            for (var skip = 0; ; skip += BatchSize)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var batch = (await _session.Query<IndexingPage, IndexingPageIndex>()
                    .OrderBy(x => x.Id)
                    .Skip(skip)
                    .Take(BatchSize)
                    .ListAsync()).ToList();

                foreach (var page in batch)
                {
                    ids.Add(page.Id);
                    _session.Detach(page);
                }

                if (batch.Count < BatchSize)
                {
                    return ids;
                }
            }
        }

        /// <summary>
        /// Cílový stav sledované stránky podle publikovaného obsahu.
        /// </summary>
        /// <param name="Url">Veřejná adresa.</param>
        /// <param name="ContentType">Typ obsahu.</param>
        /// <param name="DisplayText">Název položky.</param>
        /// <param name="ChangedUtc">Poslední změna nebo publikace (UTC).</param>
        private sealed record SyncTarget(string Url, string? ContentType, string? DisplayText, DateTime? ChangedUtc);
    }
}
