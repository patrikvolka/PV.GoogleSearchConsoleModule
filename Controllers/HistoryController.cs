using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Modules;
using PV.GoogleSearchConsoleModule.History;
using PV.GoogleSearchConsoleModule.History.Models;
using PV.GoogleSearchConsoleModule.History.Services;
using PV.GoogleSearchConsoleModule.Models;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Controllers
{
    /// <summary>
    /// Administrace historie metrik: vývoj kliknutí a zobrazení po měsících a letech včetně období starších než
    /// 16 měsíců, meziroční srovnání, srovnání stránek a dotazů mezi dvěma měsíci a ruční synchronizace.
    /// </summary>
    [Admin]
    [Authorize]
    [Feature(HistoryConstants.FeatureId)]
    public sealed class HistoryController : Controller
    {
        /// <summary>Kolik stránek nebo dotazů ukazuje srovnání měsíců.</summary>
        private const int SnapshotTake = 50;

        /// <summary>Jak dlouho ruční synchronizace čeká na synchronizaci, která už běží.</summary>
        private static readonly TimeSpan SyncWait = TimeSpan.FromSeconds(30);

        private readonly SearchConsoleHistoryService _service;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly IAuthorizationService _authorizationService;
        private readonly INotifier _notifier;

        /// <summary>
        /// Lokalizace notifikací.
        /// </summary>
        internal readonly IHtmlLocalizer H;

        /// <summary>
        /// Vytvoří instanci controlleru.
        /// </summary>
        /// <param name="service">Historie metrik.</param>
        /// <param name="settingsService">Nastavení Search Console.</param>
        /// <param name="authorizationService">Ověření oprávnění.</param>
        /// <param name="notifier">Notifikace v administraci.</param>
        /// <param name="htmlLocalizer">Lokalizace notifikací.</param>
        public HistoryController(
            SearchConsoleHistoryService service,
            IGoogleSearchConsoleSettingsService settingsService,
            IAuthorizationService authorizationService,
            INotifier notifier,
            IHtmlLocalizer<HistoryController> htmlLocalizer)
        {
            _service = service;
            _settingsService = settingsService;
            _authorizationService = authorizationService;
            _notifier = notifier;
            H = htmlLocalizer;
        }

        /// <summary>
        /// Přehled historie: souhrn po letech a po měsících s meziroční změnou, grafy a srovnání stránek nebo dotazů
        /// dvou měsíců. Vyžaduje oprávnění <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="dimension">Srovnání: <c>page</c> (výchozí) nebo <c>query</c>.</param>
        /// <param name="month">Měsíc srovnání (<c>yyyy-MM</c>); výchozí nejnovější uložený.</param>
        /// <param name="compare">Srovnávaný měsíc (<c>yyyy-MM</c>); výchozí stejný měsíc o rok dříve, jinak předchozí uložený.</param>
        /// <returns>View přehledu, nebo <see cref="ForbidResult"/> bez oprávnění.</returns>
        [HttpGet]
        public async Task<IActionResult> Index(string? dimension = null, string? month = null, string? compare = null)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            var daily = await _service.GetDailyAsync();
            var dim = dimension == SearchConsoleDimensions.Query ? SearchConsoleDimensions.Query : SearchConsoleDimensions.Page;
            var months = await _service.GetSnapshotMonthsAsync(dim);
            var selected = ParseMonth(month) is { } m && months.Contains(m) ? m : months.FirstOrDefault();
            DateOnly? compared = null;
            if (months.Count > 0)
            {
                compared = ParseMonth(compare) is { } c && months.Contains(c) && c != selected
                    ? c
                    : months.Contains(selected.AddYears(-1)) ? selected.AddYears(-1) : months.FirstOrDefault(x => x < selected);
                if (compared == default(DateOnly))
                {
                    compared = null;
                }
            }

            var current = months.Count > 0 ? await _service.GetSnapshotAsync(dim, selected) : null;
            var previous = compared is { } p ? await _service.GetSnapshotAsync(dim, p) : null;

            return View(new HistoryIndexViewModel
            {
                Dimension = dim,
                SnapshotMonths = months,
                Month = current != null ? selected : null,
                CompareMonth = previous != null ? compared : null,
                SnapshotRows = CompareSnapshots(current, previous),
                SnapshotTruncated = current?.IsTruncated == true || previous?.IsTruncated == true,
                IsConfigured = await _settingsService.IsConfiguredAsync(),
                State = await _service.LoadStateAsync(),
                FirstDate = daily.Count > 0 ? DateOnly.FromDateTime(daily[0].Date) : null,
                LastDate = daily.Count > 0 ? DateOnly.FromDateTime(daily[^1].Date) : null,
                DayCount = daily.Count,
                Months = SearchConsoleHistoryService.Aggregate(daily, byYear: false),
                Years = SearchConsoleHistoryService.Aggregate(daily, byYear: true),
                CanManage = await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole),
            });
        }

        /// <summary>
        /// Spojí řádky dvou snímků podle klíče a seřadí je podle kliknutí v hlavním měsíci (pak ve srovnávaném).
        /// </summary>
        /// <param name="current">Snímek hlavního měsíce, nebo <c>null</c>.</param>
        /// <param name="previous">Snímek srovnávaného měsíce, nebo <c>null</c>.</param>
        /// <returns>Nejvýše <see cref="SnapshotTake"/> řádků.</returns>
        private static List<HistorySnapshotComparisonRow> CompareSnapshots(SearchConsoleMonthlySnapshot? current, SearchConsoleMonthlySnapshot? previous)
        {
            if (current == null)
            {
                return [];
            }

            var before = (previous?.Rows ?? []).GroupBy(r => r.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            var now = current.Rows.GroupBy(r => r.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            return now.Keys.Union(before.Keys, StringComparer.Ordinal)
                .Select(k => new HistorySnapshotComparisonRow(k, now.GetValueOrDefault(k), before.GetValueOrDefault(k)))
                .OrderByDescending(r => r.Current?.Clicks ?? -1)
                .ThenByDescending(r => r.Previous?.Clicks ?? 0)
                .Take(SnapshotTake)
                .ToList();
        }

        /// <summary>
        /// Převede měsíc z adresy (<c>yyyy-MM</c>).
        /// </summary>
        /// <param name="value">Hodnota.</param>
        /// <returns>První den měsíce, nebo <c>null</c>.</returns>
        private static DateOnly? ParseMonth(string? value)
            => DateOnly.TryParseExact(value + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var month)
                ? month
                : null;

        /// <summary>
        /// Hned načte nové dny ze Search Console. Vyžaduje oprávnění <see cref="Permissions.ManageGoogleSearchConsole"/>.
        /// </summary>
        /// <returns>Přesměrování na přehled.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sync()
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleSearchConsole))
            {
                return Forbid();
            }

            var (result, days) = await _service.SyncAsync(SyncWait);
            switch (result)
            {
                case SearchConsoleHistorySyncResult.Synced:
                    await _notifier.SuccessAsync(H["The history has been updated: {0} days loaded.", days]);
                    break;
                case SearchConsoleHistorySyncResult.NotConfigured:
                    await _notifier.WarningAsync(H["Google Search Console is not configured."]);
                    break;
                case SearchConsoleHistorySyncResult.Busy:
                    await _notifier.WarningAsync(H["The history is being updated right now. Try again in a moment."]);
                    break;
                default:
                    var state = await _service.LoadStateAsync();
                    await _notifier.ErrorAsync(H["The history could not be updated: {0}", state.LastError ?? string.Empty]);
                    break;
            }

            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Model přehledu historie metrik.
    /// </summary>
    public class HistoryIndexViewModel
    {
        /// <summary>Zda je Search Console nastavená.</summary>
        public bool IsConfigured { get; set; }

        /// <summary>Stav synchronizace.</summary>
        public SearchConsoleHistoryState State { get; set; } = new();

        /// <summary>Nejstarší uložený den, nebo <c>null</c>.</summary>
        public DateOnly? FirstDate { get; set; }

        /// <summary>Nejnovější uložený den, nebo <c>null</c>.</summary>
        public DateOnly? LastDate { get; set; }

        /// <summary>Počet uložených dní.</summary>
        public int DayCount { get; set; }

        /// <summary>Souhrn po měsících od nejstaršího.</summary>
        public IReadOnlyList<SearchConsoleHistoryPeriod> Months { get; set; } = [];

        /// <summary>Souhrn po letech od nejstaršího.</summary>
        public IReadOnlyList<SearchConsoleHistoryPeriod> Years { get; set; } = [];

        /// <summary>Zda uživatel smí spustit synchronizaci.</summary>
        public bool CanManage { get; set; }

        /// <summary>Dimenze srovnání měsíců: <c>page</c> nebo <c>query</c>.</summary>
        public string Dimension { get; set; } = SearchConsoleDimensions.Page;

        /// <summary>Měsíce s uloženým snímkem dimenze, od nejnovějšího.</summary>
        public IReadOnlyList<DateOnly> SnapshotMonths { get; set; } = [];

        /// <summary>Hlavní měsíc srovnání, nebo <c>null</c> bez snímků.</summary>
        public DateOnly? Month { get; set; }

        /// <summary>Srovnávaný měsíc, nebo <c>null</c>.</summary>
        public DateOnly? CompareMonth { get; set; }

        /// <summary>Řádky srovnání měsíců.</summary>
        public IReadOnlyList<HistorySnapshotComparisonRow> SnapshotRows { get; set; } = [];

        /// <summary>Zda některý snímek neobsahuje všechny stránky nebo dotazy (jen nejlepší).</summary>
        public bool SnapshotTruncated { get; set; }
    }

    /// <summary>
    /// Řádek srovnání stránek nebo dotazů dvou měsíců.
    /// </summary>
    /// <param name="Key">Adresa stránky nebo dotaz.</param>
    /// <param name="Current">Řádek hlavního měsíce, nebo <c>null</c> (nebyl mezi nejlepšími).</param>
    /// <param name="Previous">Řádek srovnávaného měsíce, nebo <c>null</c>.</param>
    public sealed record HistorySnapshotComparisonRow(string Key, SearchConsoleSnapshotRow? Current, SearchConsoleSnapshotRow? Previous);
}
