using System.Net;
using System.Text.Json;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;

namespace PV.GoogleSearchConsoleModule.PageSpeed.Services
{
    /// <summary>
    /// Druh chyby měření.
    /// </summary>
    public enum PageSpeedErrorKind
    {
        /// <summary>API klíč je neplatný nebo zablokovaný.</summary>
        InvalidKey,

        /// <summary>PageSpeed Insights API není v projektu Google Cloud povolené.</summary>
        ApiNotEnabled,

        /// <summary>Vyčerpaný limit dotazů.</summary>
        QuotaExceeded,

        /// <summary>Lighthouse stránku nezměřil (stránka nejde načíst, nevykreslí obsah…), podrobnost je v kódu chyby.</summary>
        PageFailed,

        /// <summary>Výpadek, časový limit nebo chyba sítě.</summary>
        Unavailable,

        /// <summary>Jiná chyba.</summary>
        Unknown,
    }

    /// <summary>
    /// Chyba volání PageSpeed Insights API. Zpráva nikdy neobsahuje API klíč.
    /// </summary>
    public sealed class PageSpeedException : Exception
    {
        /// <summary>
        /// Vytvoří výjimku.
        /// </summary>
        /// <param name="kind">Druh chyby.</param>
        /// <param name="detail">Podrobnost od Googlu (anglicky), nebo <c>null</c>.</param>
        /// <param name="innerException">Původní výjimka.</param>
        public PageSpeedException(PageSpeedErrorKind kind, string? detail, Exception? innerException = null)
            : base($"PageSpeed Insights: {kind}{(detail != null ? " – " + detail : null)}", innerException)
        {
            Kind = kind;
            Detail = detail;
        }

        /// <summary>Druh chyby.</summary>
        public PageSpeedErrorKind Kind { get; }

        /// <summary>Podrobnost od Googlu (anglicky), nebo <c>null</c>.</summary>
        public string? Detail { get; }

        /// <summary>Zda chyba zastaví celý běh (platí pro všechny stránky: klíč, API, kvóta).</summary>
        public bool StopsRun => Kind is PageSpeedErrorKind.InvalidKey or PageSpeedErrorKind.ApiNotEnabled or PageSpeedErrorKind.QuotaExceeded;
    }

    /// <summary>
    /// Volá PageSpeed Insights API v5 (<c>runPagespeed</c>) a převádí odpověď na <see cref="PageSpeedMeasurement"/>.
    /// API klíč se posílá v hlavičce <c>X-Goog-Api-Key</c>, ne v adrese, aby se neobjevil v logu požadavků.
    /// </summary>
    public static class PageSpeedClient
    {
        /// <summary>Název HTTP klienta.</summary>
        public const string HttpClientName = "PV.GoogleSearchConsoleModule.PageSpeed";

        /// <summary>Kolik příležitostí ke zrychlení se nejvýše ukládá.</summary>
        public const int MaxOpportunities = 10;

        /// <summary>Kolik znaků podrobnosti chyby se nejvýše ukládá.</summary>
        private const int MaxDetailLength = 300;

        /// <summary>Adresa API.</summary>
        private const string Endpoint = "https://www.googleapis.com/pagespeedonline/v5/runPagespeed";

        /// <summary>
        /// Změří stránku.
        /// </summary>
        /// <param name="httpClient">HTTP klient (<see cref="HttpClientName"/>).</param>
        /// <param name="apiKey">API klíč, nebo prázdná hodnota (bez klíče má API velmi nízký limit).</param>
        /// <param name="page">Stránka.</param>
        /// <param name="strategy">Zařízení.</param>
        /// <param name="locale">Jazyk textů Lighthouse (např. <c>cs</c>).</param>
        /// <param name="utcNow">Čas měření (UTC).</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Výsledek měření.</returns>
        /// <exception cref="PageSpeedException">Měření selhalo.</exception>
        public static async Task<PageSpeedMeasurement> MeasureAsync(
            HttpClient httpClient,
            string? apiKey,
            PageSpeedPage page,
            PageSpeedStrategy strategy,
            string locale,
            DateTime utcNow,
            CancellationToken cancellationToken)
        {
            var url = $"{Endpoint}?url={Uri.EscapeDataString(page.Url)}&strategy={(strategy == PageSpeedStrategy.Mobile ? "MOBILE" : "DESKTOP")}"
                + "&category=PERFORMANCE&category=ACCESSIBILITY&category=BEST_PRACTICES&category=SEO"
                + $"&locale={Uri.EscapeDataString(locale)}";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (!string.IsNullOrEmpty(apiKey))
            {
                request.Headers.Add("X-Goog-Api-Key", apiKey);
            }

            string body;
            HttpStatusCode status;
            try
            {
                using var response = await httpClient.SendAsync(request, cancellationToken);
                status = response.StatusCode;
                body = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                throw new PageSpeedException(PageSpeedErrorKind.Unavailable, null, ex);
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(body);
            }
            catch (JsonException ex)
            {
                throw new PageSpeedException((int)status >= 500 ? PageSpeedErrorKind.Unavailable : PageSpeedErrorKind.Unknown, $"HTTP {(int)status}", ex);
            }

            using (document)
            {
                var root = document.RootElement;
                if ((int)status >= 400 || root.TryGetProperty("error", out _))
                {
                    throw Classify(status, root);
                }

                var lighthouse = root.TryGetProperty("lighthouseResult", out var lh) ? lh : default;
                if (lighthouse.ValueKind == JsonValueKind.Object
                    && lighthouse.TryGetProperty("runtimeError", out var runtimeError)
                    && GetString(runtimeError, "code") is { } code
                    && code != "NO_ERROR")
                {
                    throw new PageSpeedException(PageSpeedErrorKind.PageFailed, Truncate(code));
                }

                return Map(root, lighthouse, page, strategy, utcNow);
            }
        }

        /// <summary>
        /// Převede úspěšnou odpověď.
        /// </summary>
        /// <param name="root">Kořen odpovědi.</param>
        /// <param name="lighthouse"><c>lighthouseResult</c>, nebo výchozí hodnota.</param>
        /// <param name="page">Stránka.</param>
        /// <param name="strategy">Zařízení.</param>
        /// <param name="utcNow">Čas měření.</param>
        /// <returns>Měření.</returns>
        private static PageSpeedMeasurement Map(JsonElement root, JsonElement lighthouse, PageSpeedPage page, PageSpeedStrategy strategy, DateTime utcNow)
        {
            var measurement = new PageSpeedMeasurement
            {
                Url = page.Url,
                Label = page.Label,
                Strategy = strategy,
                MeasuredUtc = utcNow,
            };

            if (lighthouse.ValueKind == JsonValueKind.Object)
            {
                measurement.FinalUrl = GetString(lighthouse, "finalDisplayedUrl") ?? GetString(lighthouse, "finalUrl");
                measurement.LighthouseVersion = GetString(lighthouse, "lighthouseVersion");

                if (lighthouse.TryGetProperty("categories", out var categories))
                {
                    measurement.PerformanceScore = GetScore(categories, "performance");
                    measurement.AccessibilityScore = GetScore(categories, "accessibility");
                    measurement.BestPracticesScore = GetScore(categories, "best-practices");
                    measurement.SeoScore = GetScore(categories, "seo");
                }

                if (lighthouse.TryGetProperty("audits", out var audits) && audits.ValueKind == JsonValueKind.Object)
                {
                    measurement.LcpMs = GetNumeric(audits, "largest-contentful-paint");
                    measurement.Cls = GetNumeric(audits, "cumulative-layout-shift");
                    measurement.TbtMs = GetNumeric(audits, "total-blocking-time");
                    measurement.FcpMs = GetNumeric(audits, "first-contentful-paint");
                    measurement.SpeedIndexMs = GetNumeric(audits, "speed-index");
                    measurement.Opportunities = GetOpportunities(audits);
                }
            }

            // Bez dat stránky vrací Google v loadingExperience data celého webu (origin_fallback); ta patří jen do OriginField.
            if (root.TryGetProperty("loadingExperience", out var pageExperience)
                && !(pageExperience.TryGetProperty("origin_fallback", out var fallback) && fallback.ValueKind == JsonValueKind.True))
            {
                measurement.PageField = MapField(pageExperience);
            }

            if (root.TryGetProperty("originLoadingExperience", out var originExperience))
            {
                measurement.OriginField = MapField(originExperience);
            }

            return measurement;
        }

        /// <summary>
        /// Převede data skutečných návštěvníků.
        /// </summary>
        /// <param name="experience"><c>loadingExperience</c> nebo <c>originLoadingExperience</c>.</param>
        /// <returns>Data, nebo <c>null</c>, když Google žádné metriky nemá.</returns>
        private static PageSpeedFieldData? MapField(JsonElement experience)
        {
            if (!experience.TryGetProperty("metrics", out var metrics) || metrics.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var data = new PageSpeedFieldData
            {
                OverallCategory = GetString(experience, "overall_category"),
                Lcp = GetFieldMetric(metrics, "LARGEST_CONTENTFUL_PAINT_MS", 1),
                Inp = GetFieldMetric(metrics, "INTERACTION_TO_NEXT_PAINT", 1),

                // API vrací CLS vynásobené stem.
                Cls = GetFieldMetric(metrics, "CUMULATIVE_LAYOUT_SHIFT_SCORE", 100),
                Fcp = GetFieldMetric(metrics, "FIRST_CONTENTFUL_PAINT_MS", 1),
                Ttfb = GetFieldMetric(metrics, "EXPERIMENTAL_TIME_TO_FIRST_BYTE", 1),
            };

            return data.Lcp == null && data.Inp == null && data.Cls == null && data.Fcp == null && data.Ttfb == null ? null : data;
        }

        /// <summary>
        /// Přečte jednu metriku skutečných návštěvníků.
        /// </summary>
        /// <param name="metrics">Objekt <c>metrics</c>.</param>
        /// <param name="name">Název metriky v API.</param>
        /// <param name="divisor">Dělitel percentilu (CLS = 100).</param>
        /// <returns>Metrika, nebo <c>null</c>.</returns>
        private static PageSpeedFieldMetric? GetFieldMetric(JsonElement metrics, string name, double divisor)
        {
            if (!metrics.TryGetProperty(name, out var metric)
                || !metric.TryGetProperty("percentile", out var percentile)
                || !percentile.TryGetDouble(out var value))
            {
                return null;
            }

            return new PageSpeedFieldMetric { Percentile = value / divisor, Category = GetString(metric, "category") };
        }

        /// <summary>
        /// Vybere audity typu příležitost s odhadovanou úsporou času, seřazené podle úspory.
        /// </summary>
        /// <param name="audits">Objekt <c>audits</c>.</param>
        /// <returns>Příležitosti (nejvýše <see cref="MaxOpportunities"/>).</returns>
        private static List<PageSpeedOpportunity> GetOpportunities(JsonElement audits)
        {
            var result = new List<PageSpeedOpportunity>();
            foreach (var audit in audits.EnumerateObject())
            {
                if (!audit.Value.TryGetProperty("details", out var details)
                    || GetString(details, "type") != "opportunity"
                    || !details.TryGetProperty("overallSavingsMs", out var savings)
                    || !savings.TryGetDouble(out var savingsMs)
                    || savingsMs <= 0)
                {
                    continue;
                }

                result.Add(new PageSpeedOpportunity
                {
                    Id = audit.Name,
                    Title = GetString(audit.Value, "title") ?? audit.Name,
                    DisplayValue = GetString(audit.Value, "displayValue"),
                    SavingsMs = savingsMs,
                });
            }

            return result.OrderByDescending(o => o.SavingsMs).Take(MaxOpportunities).ToList();
        }

        /// <summary>
        /// Určí druh chyby z chybové odpovědi API.
        /// </summary>
        /// <param name="status">HTTP stav.</param>
        /// <param name="root">Kořen odpovědi.</param>
        /// <returns>Výjimka.</returns>
        internal static PageSpeedException Classify(HttpStatusCode status, JsonElement root)
        {
            var error = root.TryGetProperty("error", out var e) ? e : default;
            var message = error.ValueKind == JsonValueKind.Object ? GetString(error, "message") ?? string.Empty : string.Empty;
            var raw = error.ValueKind == JsonValueKind.Object ? error.GetRawText() : string.Empty;

            if (status == HttpStatusCode.TooManyRequests
                || raw.Contains("rateLimitExceeded", StringComparison.Ordinal)
                || raw.Contains("quotaExceeded", StringComparison.Ordinal)
                || raw.Contains("RATE_LIMIT_EXCEEDED", StringComparison.Ordinal))
            {
                return new PageSpeedException(PageSpeedErrorKind.QuotaExceeded, null);
            }

            if (raw.Contains("API_KEY_INVALID", StringComparison.Ordinal)
                || raw.Contains("API key not valid", StringComparison.OrdinalIgnoreCase)
                || raw.Contains("API_KEY_SERVICE_BLOCKED", StringComparison.Ordinal)
                || raw.Contains("API_KEY_HTTP_REFERRER_BLOCKED", StringComparison.Ordinal)
                || raw.Contains("API_KEY_IP_ADDRESS_BLOCKED", StringComparison.Ordinal))
            {
                return new PageSpeedException(PageSpeedErrorKind.InvalidKey, null);
            }

            if (raw.Contains("accessNotConfigured", StringComparison.Ordinal)
                || raw.Contains("SERVICE_DISABLED", StringComparison.Ordinal)
                || raw.Contains("has not been used in project", StringComparison.Ordinal))
            {
                return new PageSpeedException(PageSpeedErrorKind.ApiNotEnabled, null);
            }

            if (message.StartsWith("Lighthouse returned error", StringComparison.OrdinalIgnoreCase))
            {
                return new PageSpeedException(PageSpeedErrorKind.PageFailed, Truncate(message));
            }

            return new PageSpeedException(
                (int)status >= 500 ? PageSpeedErrorKind.Unavailable : PageSpeedErrorKind.Unknown,
                Truncate(message.Length > 0 ? message : $"HTTP {(int)status}"));
        }

        /// <summary>
        /// Přečte skóre kategorie (0–1) a převede ho na 0–100.
        /// </summary>
        /// <param name="categories">Objekt <c>categories</c>.</param>
        /// <param name="name">Název kategorie.</param>
        /// <returns>Skóre, nebo <c>null</c>.</returns>
        private static int? GetScore(JsonElement categories, string name)
            => categories.TryGetProperty(name, out var category)
                && category.TryGetProperty("score", out var score)
                && score.TryGetDouble(out var value)
                ? (int)Math.Round(value * 100)
                : null;

        /// <summary>
        /// Přečte číselnou hodnotu auditu.
        /// </summary>
        /// <param name="audits">Objekt <c>audits</c>.</param>
        /// <param name="name">Id auditu.</param>
        /// <returns>Hodnota, nebo <c>null</c>.</returns>
        private static double? GetNumeric(JsonElement audits, string name)
            => audits.TryGetProperty(name, out var audit)
                && audit.TryGetProperty("numericValue", out var value)
                && value.TryGetDouble(out var number)
                ? number
                : null;

        /// <summary>
        /// Přečte textovou vlastnost.
        /// </summary>
        /// <param name="element">Objekt.</param>
        /// <param name="name">Název vlastnosti.</param>
        /// <returns>Text, nebo <c>null</c>.</returns>
        private static string? GetString(JsonElement element, string name)
            => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;

        /// <summary>
        /// Zkrátí podrobnost chyby.
        /// </summary>
        /// <param name="value">Text.</param>
        /// <returns>Zkrácený text.</returns>
        private static string Truncate(string value) => value.Length > MaxDetailLength ? value[..MaxDetailLength] + "…" : value;
    }
}
