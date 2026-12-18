using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;

namespace PV.GoogleSearchConsoleModule.PageSpeed.Services
{
    /// <summary>
    /// Volá Chrome UX Report History API (<c>records:queryHistoryRecord</c>) a převádí odpověď na
    /// <see cref="PageSpeedCruxHistory"/>. API vyžaduje API klíč; posílá se v hlavičce <c>X-Goog-Api-Key</c>.
    /// </summary>
    public static class PageSpeedCruxClient
    {
        /// <summary>Adresa API.</summary>
        private const string Endpoint = "https://chromeuxreport.googleapis.com/v1/records:queryHistoryRecord";

        /// <summary>Načítané metriky (názvy v API).</summary>
        private static readonly string[] Metrics =
        [
            "largest_contentful_paint",
            "interaction_to_next_paint",
            "cumulative_layout_shift",
            "first_contentful_paint",
            "experimental_time_to_first_byte",
        ];

        /// <summary>
        /// Origin (schéma, host a port) adresy stránky.
        /// </summary>
        /// <param name="url">Absolutní adresa.</param>
        /// <returns>Origin bez lomítka na konci, nebo <c>null</c> pro neplatnou adresu.</returns>
        public static string? GetOrigin(string url)
            => Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.GetLeftPart(UriPartial.Authority) : null;

        /// <summary>
        /// Načte historii stránky nebo webu.
        /// </summary>
        /// <param name="httpClient">HTTP klient (<see cref="PageSpeedClient.HttpClientName"/>).</param>
        /// <param name="apiKey">API klíč.</param>
        /// <param name="target">Adresa stránky, nebo origin.</param>
        /// <param name="isOrigin">Zda jde o origin.</param>
        /// <param name="strategy">Zařízení.</param>
        /// <param name="utcNow">Čas načtení (UTC).</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns>Historie; bez dat Googlu s <see cref="PageSpeedCruxHistory.NoData"/>.</returns>
        /// <exception cref="PageSpeedException">Volání selhalo.</exception>
        public static async Task<PageSpeedCruxHistory> QueryAsync(
            HttpClient httpClient,
            string apiKey,
            string target,
            bool isOrigin,
            PageSpeedStrategy strategy,
            DateTime utcNow,
            CancellationToken cancellationToken)
        {
            var body = new Dictionary<string, object>
            {
                [isOrigin ? "origin" : "url"] = target,
                ["formFactor"] = strategy == PageSpeedStrategy.Mobile ? "PHONE" : "DESKTOP",
                ["metrics"] = Metrics,
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = JsonContent.Create(body) };
            request.Headers.Add("X-Goog-Api-Key", apiKey);

            string text;
            HttpStatusCode status;
            try
            {
                using var response = await httpClient.SendAsync(request, cancellationToken);
                status = response.StatusCode;
                text = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                throw new PageSpeedException(PageSpeedErrorKind.Unavailable, null, ex);
            }

            var history = new PageSpeedCruxHistory
            {
                Target = target,
                IsOrigin = isOrigin,
                Strategy = strategy,
                FetchedUtc = utcNow,
            };

            // Bez dat vrací API 404 (NOT_FOUND „chrome ux report data not found“).
            if (status == HttpStatusCode.NotFound)
            {
                history.NoData = true;
                return history;
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(text);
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
                    throw PageSpeedClient.Classify(status, root);
                }

                if (!root.TryGetProperty("record", out var record) || record.ValueKind != JsonValueKind.Object)
                {
                    history.NoData = true;
                    return history;
                }

                Map(record, history);
                return history;
            }
        }

        /// <summary>
        /// Převede objekt <c>record</c> odpovědi.
        /// </summary>
        /// <param name="record">Objekt <c>record</c>.</param>
        /// <param name="history">Cílová historie.</param>
        private static void Map(JsonElement record, PageSpeedCruxHistory history)
        {
            if (record.TryGetProperty("collectionPeriods", out var periods) && periods.ValueKind == JsonValueKind.Array)
            {
                foreach (var period in periods.EnumerateArray())
                {
                    history.PeriodEnds.Add(period.TryGetProperty("lastDate", out var lastDate) ? ReadDate(lastDate) : DateTime.MinValue);
                }
            }

            var count = history.PeriodEnds.Count;
            var metrics = record.TryGetProperty("metrics", out var m) && m.ValueKind == JsonValueKind.Object ? m : default;
            history.Lcp = ReadP75s(metrics, "largest_contentful_paint", count);
            history.Inp = ReadP75s(metrics, "interaction_to_next_paint", count);
            history.Cls = ReadP75s(metrics, "cumulative_layout_shift", count);
            history.Fcp = ReadP75s(metrics, "first_contentful_paint", count);
            history.Ttfb = ReadP75s(metrics, "experimental_time_to_first_byte", count);
            history.NoData = count == 0;
        }

        /// <summary>
        /// Přečte řadu 75. percentilů metriky. Hodnoty jsou čísla nebo texty (CLS), chybějící období <c>null</c> nebo „NaN“.
        /// </summary>
        /// <param name="metrics">Objekt <c>metrics</c>, nebo výchozí hodnota.</param>
        /// <param name="name">Název metriky.</param>
        /// <param name="count">Počet období (délka výsledné řady).</param>
        /// <returns>Řada o délce <paramref name="count"/>.</returns>
        private static List<double?> ReadP75s(JsonElement metrics, string name, int count)
        {
            var result = new List<double?>(count);
            if (metrics.ValueKind == JsonValueKind.Object
                && metrics.TryGetProperty(name, out var metric)
                && metric.TryGetProperty("percentilesTimeseries", out var percentiles)
                && percentiles.TryGetProperty("p75s", out var p75s)
                && p75s.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in p75s.EnumerateArray())
                {
                    result.Add(item.ValueKind switch
                    {
                        JsonValueKind.Number when item.TryGetDouble(out var number) => number,
                        JsonValueKind.String when double.TryParse(item.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                            && double.IsFinite(parsed) => parsed,
                        _ => null,
                    });
                }
            }

            while (result.Count < count)
            {
                result.Add(null);
            }

            return result.Count > count ? result.GetRange(0, count) : result;
        }

        /// <summary>
        /// Přečte datum ve tvaru <c>{ year, month, day }</c>.
        /// </summary>
        /// <param name="date">Objekt data.</param>
        /// <returns>Datum (UTC), nebo <see cref="DateTime.MinValue"/>.</returns>
        private static DateTime ReadDate(JsonElement date)
        {
            static int Part(JsonElement element, string name)
                => element.TryGetProperty(name, out var value) && value.TryGetInt32(out var number) ? number : 0;

            try
            {
                return new DateTime(Part(date, "year"), Part(date, "month"), Part(date, "day"), 0, 0, 0, DateTimeKind.Utc);
            }
            catch (ArgumentOutOfRangeException)
            {
                return DateTime.MinValue;
            }
        }
    }
}
