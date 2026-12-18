using System.Globalization;
using Microsoft.Extensions.Localization;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;

namespace PV.GoogleSearchConsoleModule.PageSpeed.Services
{
    /// <summary>
    /// Hodnocení metrik podle prahů Googlu (Core Web Vitals a Lighthouse), formátování hodnot a lokalizované texty
    /// měření rychlosti.
    /// </summary>
    public sealed class PageSpeedTexts
    {
        /// <summary>Hodnocení „dobré“ (stejná hodnota jako v API).</summary>
        public const string Good = "FAST";

        /// <summary>Hodnocení „potřebuje zlepšit“.</summary>
        public const string NeedsImprovement = "AVERAGE";

        /// <summary>Hodnocení „špatné“.</summary>
        public const string Poor = "SLOW";

        /// <summary>
        /// Lokalizace.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="localizer">Lokalizace.</param>
        public PageSpeedTexts(IStringLocalizer<PageSpeedTexts> localizer)
        {
            S = localizer;
        }

        /// <summary>
        /// Název zařízení.
        /// </summary>
        /// <param name="strategy">Zařízení.</param>
        /// <returns>Lokalizovaný název.</returns>
        public string GetStrategyName(PageSpeedStrategy strategy)
            => strategy == PageSpeedStrategy.Mobile ? S["Mobile"] : S["Desktop"];

        /// <summary>
        /// Název hodnocení metriky.
        /// </summary>
        /// <param name="category">Hodnocení (<see cref="Good"/>, <see cref="NeedsImprovement"/>, <see cref="Poor"/>).</param>
        /// <returns>Lokalizovaný název, nebo <c>null</c>.</returns>
        public string? GetCategoryName(string? category) => category switch
        {
            Good => S["Good"].Value,
            NeedsImprovement => S["Needs improvement"].Value,
            Poor => S["Poor"].Value,
            _ => null,
        };

        /// <summary>
        /// Hláška chyby měření.
        /// </summary>
        /// <param name="error">Název <see cref="PageSpeedErrorKind"/>.</param>
        /// <param name="detail">Podrobnost od Googlu, nebo <c>null</c>.</param>
        /// <returns>Lokalizovaná hláška.</returns>
        public string GetErrorMessage(string? error, string? detail = null)
        {
            Enum.TryParse<PageSpeedErrorKind>(error, out var kind);
            string message = kind switch
            {
                PageSpeedErrorKind.InvalidKey => S["The PageSpeed Insights API key is invalid or restricted. Check the key and its restrictions in Google Cloud Console."],
                PageSpeedErrorKind.ApiNotEnabled => S["The PageSpeed Insights API is not enabled in the Google Cloud project of the key."],
                PageSpeedErrorKind.QuotaExceeded => S["The PageSpeed Insights API limit has been reached. Without an API key the limit is very low; with a key try again later."],
                PageSpeedErrorKind.PageFailed => S["Lighthouse could not measure the page (it did not load or did not render any content)."],
                PageSpeedErrorKind.Unavailable => S["PageSpeed Insights did not respond in time or is temporarily unavailable."],
                _ => S["The measurement failed."],
            };

            return string.IsNullOrEmpty(detail) ? message : message + " (" + detail + ")";
        }

        /// <summary>
        /// Hláška chyby načtení historie Chrome UX Report.
        /// </summary>
        /// <param name="error">Název <see cref="PageSpeedErrorKind"/>.</param>
        /// <returns>Lokalizovaná hláška.</returns>
        public string GetCruxErrorMessage(string? error)
        {
            Enum.TryParse<PageSpeedErrorKind>(error, out var kind);
            return kind switch
            {
                PageSpeedErrorKind.InvalidKey => S["The API key is invalid or does not allow the Chrome UX Report API. Check the restrictions of the key in Google Cloud Console."].Value,
                PageSpeedErrorKind.ApiNotEnabled => S["The Chrome UX Report API is not enabled in the Google Cloud project of the key."].Value,
                PageSpeedErrorKind.QuotaExceeded => S["The Chrome UX Report API limit has been reached. Try again later."].Value,
                _ => GetErrorMessage(error),
            };
        }

        /// <summary>
        /// Třídy odznaku skóre Lighthouse (90–100 dobré, 50–89 potřebuje zlepšit, pod 50 špatné).
        /// </summary>
        /// <param name="score">Skóre 0–100.</param>
        /// <returns>Třídy Bootstrapu.</returns>
        public static string GetScoreCss(int? score) => score switch
        {
            null => "text-bg-light",
            >= 90 => "text-bg-success",
            >= 50 => "text-bg-warning",
            _ => "text-bg-danger",
        };

        /// <summary>
        /// Třída textu podle hodnocení metriky.
        /// </summary>
        /// <param name="category">Hodnocení.</param>
        /// <returns>Třída Bootstrapu, nebo <c>null</c>.</returns>
        public static string? GetCategoryCss(string? category) => category switch
        {
            Good => "text-success",
            NeedsImprovement => "text-warning-emphasis",
            Poor => "text-danger",
            _ => null,
        };

        /// <summary>Hodnocení LCP (dobré do 2,5 s, špatné nad 4 s).</summary>
        /// <param name="ms">Hodnota v ms.</param>
        /// <returns>Hodnocení, nebo <c>null</c>.</returns>
        public static string? RateLcp(double? ms) => Rate(ms, 2500, 4000);

        /// <summary>Hodnocení INP (dobré do 200 ms, špatné nad 500 ms).</summary>
        /// <param name="ms">Hodnota v ms.</param>
        /// <returns>Hodnocení, nebo <c>null</c>.</returns>
        public static string? RateInp(double? ms) => Rate(ms, 200, 500);

        /// <summary>Hodnocení CLS (dobré do 0,1, špatné nad 0,25).</summary>
        /// <param name="value">Hodnota.</param>
        /// <returns>Hodnocení, nebo <c>null</c>.</returns>
        public static string? RateCls(double? value) => Rate(value, 0.1, 0.25);

        /// <summary>Hodnocení FCP (dobré do 1,8 s, špatné nad 3 s).</summary>
        /// <param name="ms">Hodnota v ms.</param>
        /// <returns>Hodnocení, nebo <c>null</c>.</returns>
        public static string? RateFcp(double? ms) => Rate(ms, 1800, 3000);

        /// <summary>Hodnocení TBT v laboratoři (dobré do 200 ms, špatné nad 600 ms, prahy Lighthouse).</summary>
        /// <param name="ms">Hodnota v ms.</param>
        /// <returns>Hodnocení, nebo <c>null</c>.</returns>
        public static string? RateTbt(double? ms) => Rate(ms, 200, 600);

        /// <summary>Hodnocení TTFB (dobré do 800 ms, špatné nad 1,8 s).</summary>
        /// <param name="ms">Hodnota v ms.</param>
        /// <returns>Hodnocení, nebo <c>null</c>.</returns>
        public static string? RateTtfb(double? ms) => Rate(ms, 800, 1800);

        /// <summary>
        /// Naformátuje čas: pod 1 s v ms, jinak v sekundách s jedním desetinným místem.
        /// </summary>
        /// <param name="ms">Hodnota v ms.</param>
        /// <returns>Text, nebo pomlčka.</returns>
        public static string FormatMs(double? ms) => ms switch
        {
            null => "—",
            < 1000 => Math.Round(ms.Value).ToString("N0", CultureInfo.CurrentCulture) + " ms",
            _ => (ms.Value / 1000).ToString("N1", CultureInfo.CurrentCulture) + " s",
        };

        /// <summary>
        /// Naformátuje CLS na dvě desetinná místa.
        /// </summary>
        /// <param name="value">Hodnota.</param>
        /// <returns>Text, nebo pomlčka.</returns>
        public static string FormatCls(double? value)
            => value?.ToString("N2", CultureInfo.CurrentCulture) ?? "—";

        /// <summary>
        /// Ohodnotí hodnotu podle prahů.
        /// </summary>
        /// <param name="value">Hodnota.</param>
        /// <param name="good">Horní mez dobré hodnoty (včetně).</param>
        /// <param name="poor">Hodnota, nad kterou je výsledek špatný.</param>
        /// <returns>Hodnocení, nebo <c>null</c>.</returns>
        private static string? Rate(double? value, double good, double poor) => value switch
        {
            null => null,
            var v when v <= good => Good,
            var v when v <= poor => NeedsImprovement,
            _ => Poor,
        };
    }
}
