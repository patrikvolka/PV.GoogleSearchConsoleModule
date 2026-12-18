using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.PageSpeed.Indexes;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;
using YesSql;

namespace PV.GoogleSearchConsoleModule.PageSpeed.Services
{
    /// <summary>
    /// Poslední výsledek jedné stránky pro jedno zařízení.
    /// </summary>
    /// <param name="Latest">Poslední měření (i neúspěšné), nebo <c>null</c>.</param>
    /// <param name="LastSuccessful">Poslední úspěšné měření, nebo <c>null</c>.</param>
    public sealed record PageSpeedLatest(PageSpeedMeasurement? Latest, PageSpeedMeasurement? LastSuccessful);

    /// <summary>
    /// Měřená stránka a její poslední výsledky pro mobil a počítač (přehled, widget, panel v editoru obsahu).
    /// </summary>
    /// <param name="Page">Stránka z nastavení.</param>
    /// <param name="Mobile">Výsledky pro mobil.</param>
    /// <param name="Desktop">Výsledky pro počítač.</param>
    public sealed record PageSpeedOverviewRow(PageSpeedPage Page, PageSpeedLatest Mobile, PageSpeedLatest Desktop);

    /// <summary>
    /// Čtení výsledků měření rychlosti.
    /// </summary>
    public sealed class PageSpeedQueryService
    {
        private readonly ISession _session;
        private readonly ISiteService _siteService;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="session">YesSql session.</param>
        /// <param name="siteService">Nastavení webu (seznam měřených stránek).</param>
        public PageSpeedQueryService(ISession session, ISiteService siteService)
        {
            _session = session;
            _siteService = siteService;
        }

        /// <summary>
        /// Měřené stránky z nastavení s posledními výsledky pro mobil a počítač, v pořadí nastavení.
        /// </summary>
        /// <returns>Řádky přehledu.</returns>
        public async Task<List<PageSpeedOverviewRow>> GetOverviewAsync()
        {
            var rows = new List<PageSpeedOverviewRow>();
            foreach (var page in await GetPagesAsync())
            {
                rows.Add(await GetRowAsync(page));
            }

            return rows;
        }

        /// <summary>
        /// Najde měřenou stránku podle adresy (např. adresy položky obsahu) a vrátí její poslední výsledky. Adresy se
        /// porovnávají bez ohledu na schéma, předponu <c>www.</c>, velikost písmen a lomítko na konci cesty.
        /// </summary>
        /// <param name="url">Absolutní adresa.</param>
        /// <returns>Řádek, nebo <c>null</c>, když adresa mezi měřenými stránkami není.</returns>
        public async Task<PageSpeedOverviewRow?> FindByUrlAsync(string url)
        {
            var key = MatchKey(url);
            if (key == null)
            {
                return null;
            }

            var page = (await GetPagesAsync()).FirstOrDefault(p => MatchKey(p.Url) == key);
            return page == null ? null : await GetRowAsync(page);
        }

        /// <summary>
        /// Poslední výsledek stránky pro zařízení.
        /// </summary>
        /// <param name="url">Adresa stránky.</param>
        /// <param name="strategy">Zařízení.</param>
        /// <returns>Poslední a poslední úspěšné měření.</returns>
        public async Task<PageSpeedLatest> GetLatestAsync(string url, PageSpeedStrategy strategy)
        {
            var key = Key(url);
            var value = (int)strategy;

            var latest = await _session.Query<PageSpeedMeasurement, PageSpeedMeasurementIndex>(x => x.Url == key && x.Strategy == value)
                .OrderByDescending(x => x.MeasuredUtc)
                .FirstOrDefaultAsync();

            var successful = latest is { Error: null }
                ? latest
                : await _session.Query<PageSpeedMeasurement, PageSpeedMeasurementIndex>(x => x.Url == key && x.Strategy == value && !x.HasError)
                    .OrderByDescending(x => x.MeasuredUtc)
                    .FirstOrDefaultAsync();

            return new PageSpeedLatest(latest, successful);
        }

        /// <summary>
        /// Historie měření stránky pro zařízení od nejnovějšího.
        /// </summary>
        /// <param name="url">Adresa stránky.</param>
        /// <param name="strategy">Zařízení.</param>
        /// <param name="take">Kolik měření nejvýše.</param>
        /// <returns>Měření.</returns>
        public async Task<List<PageSpeedMeasurement>> GetHistoryAsync(string url, PageSpeedStrategy strategy, int take)
        {
            var key = Key(url);
            var value = (int)strategy;

            return (await _session.Query<PageSpeedMeasurement, PageSpeedMeasurementIndex>(x => x.Url == key && x.Strategy == value)
                .OrderByDescending(x => x.MeasuredUtc)
                .Take(take)
                .ListAsync()).ToList();
        }

        /// <summary>
        /// Měřené stránky z nastavení.
        /// </summary>
        /// <returns>Stránky.</returns>
        private async Task<List<PageSpeedPage>> GetPagesAsync()
        {
            var site = await _siteService.GetSiteSettingsAsync();
            return PageSpeedPages.Parse(site.GetOrCreate<PageSpeedSettings>().Pages, site.BaseUrl, out _);
        }

        /// <summary>
        /// Poslední výsledky stránky pro obě zařízení.
        /// </summary>
        /// <param name="page">Stránka.</param>
        /// <returns>Řádek.</returns>
        private async Task<PageSpeedOverviewRow> GetRowAsync(PageSpeedPage page)
            => new(page, await GetLatestAsync(page.Url, PageSpeedStrategy.Mobile), await GetLatestAsync(page.Url, PageSpeedStrategy.Desktop));

        /// <summary>
        /// Klíč pro porovnání adres: host bez <c>www.</c>, cesta bez procentového kódování a lomítka na konci a dotaz,
        /// malými písmeny.
        /// </summary>
        /// <param name="url">Absolutní adresa.</param>
        /// <returns>Klíč, nebo <c>null</c> pro neplatnou adresu.</returns>
        internal static string? MatchKey(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return null;
            }

            var host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
            var path = Uri.UnescapeDataString(uri.AbsolutePath).TrimEnd('/');
            return (host + path + uri.Query).ToLowerInvariant();
        }

        /// <summary>
        /// Adresa ve tvaru sloupce indexu (zkrácená na jeho délku).
        /// </summary>
        /// <param name="url">Adresa.</param>
        /// <returns>Hodnota pro porovnání v dotazu.</returns>
        private static string Key(string url)
            => url.Length > PageSpeedMeasurementIndexProvider.MaxUrlLength ? url[..PageSpeedMeasurementIndexProvider.MaxUrlLength] : url;
    }
}
