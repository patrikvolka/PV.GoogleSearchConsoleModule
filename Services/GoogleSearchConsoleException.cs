using System.Net;
using Google;
using Google.Apis.Auth.OAuth2.Responses;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Druh chyby při komunikaci s Google Search Console; podle něj se uživateli zobrazí srozumitelná hláška.
    /// </summary>
    public enum GoogleSearchConsoleErrorKind
    {
        /// <summary>Chybí property nebo klíč servisního účtu.</summary>
        NotConfigured,

        /// <summary>Klíč servisního účtu je neplatný, smazaný nebo nejde načíst.</summary>
        InvalidCredentials,

        /// <summary>V projektu Google Cloud není povolené Search Console API.</summary>
        ApiNotEnabled,

        /// <summary>Servisní účet nemá k property oprávnění, nebo property neexistuje.</summary>
        PermissionDenied,

        /// <summary>Vyčerpaná kvóta Search Console API.</summary>
        QuotaExceeded,

        /// <summary>Služba Google je dočasně nedostupná nebo vypršel časový limit.</summary>
        Unavailable,

        /// <summary>Jiná chyba.</summary>
        Unknown,
    }

    /// <summary>
    /// Chyba při komunikaci s Google Search Console s rozlišeným druhem (<see cref="Kind"/>).
    /// </summary>
    public class GoogleSearchConsoleException : Exception
    {
        /// <summary>
        /// Důvody chyb Google API, které znamenají vyčerpanou kvótu.
        /// </summary>
        private static readonly string[] QuotaReasons = ["rateLimitExceeded", "userRateLimitExceeded", "quotaExceeded", "dailyLimitExceeded"];

        /// <summary>
        /// Druh chyby.
        /// </summary>
        public GoogleSearchConsoleErrorKind Kind { get; }

        /// <summary>
        /// Vytvoří výjimku.
        /// </summary>
        /// <param name="kind">Druh chyby.</param>
        /// <param name="message">Technický popis chyby (pro log, ne pro uživatele).</param>
        /// <param name="innerException">Původní výjimka.</param>
        public GoogleSearchConsoleException(GoogleSearchConsoleErrorKind kind, string message, Exception? innerException = null)
            : base(message, innerException)
        {
            Kind = kind;
        }

        /// <summary>
        /// Převede libovolnou výjimku z klienta Google API na <see cref="GoogleSearchConsoleException"/>.
        /// </summary>
        /// <param name="exception">Původní výjimka.</param>
        /// <returns>Výjimka s rozlišeným druhem chyby; již převedená výjimka se vrátí beze změny.</returns>
        public static GoogleSearchConsoleException From(Exception exception)
        {
            if (exception is GoogleSearchConsoleException searchConsoleException)
            {
                return searchConsoleException;
            }

            return new GoogleSearchConsoleException(Classify(exception), exception.Message, exception);
        }

        /// <summary>
        /// Určí druh chyby podle typu výjimky, stavového kódu HTTP a důvodu chyby Google API.
        /// </summary>
        /// <param name="exception">Původní výjimka.</param>
        /// <returns>Druh chyby.</returns>
        private static GoogleSearchConsoleErrorKind Classify(Exception exception)
        {
            for (Exception? current = exception; current != null; current = current.InnerException)
            {
                switch (current)
                {
                    // Selhání získání OAuth tokenu: smazaný nebo neplatný klíč.
                    case TokenResponseException:
                        return GoogleSearchConsoleErrorKind.InvalidCredentials;

                    case GoogleApiException apiException:
                        return ClassifyApiException(apiException);

                    case HttpRequestException:
                    case TaskCanceledException:
                        return GoogleSearchConsoleErrorKind.Unavailable;
                }
            }

            return GoogleSearchConsoleErrorKind.Unknown;
        }

        /// <summary>
        /// Určí druh chyby z odpovědi Google API.
        /// </summary>
        /// <param name="exception">Chyba Google API.</param>
        /// <returns>Druh chyby.</returns>
        private static GoogleSearchConsoleErrorKind ClassifyApiException(GoogleApiException exception)
        {
            var reasons = exception.Error?.Errors?
                .Select(e => e.Reason)
                .Where(r => !string.IsNullOrEmpty(r))
                .ToList() ?? [];
            var message = exception.Error?.Message ?? exception.Message;

            if (reasons.Contains("accessNotConfigured")
                || message.Contains("SERVICE_DISABLED", StringComparison.Ordinal)
                || message.Contains("has not been used in project", StringComparison.Ordinal))
            {
                return GoogleSearchConsoleErrorKind.ApiNotEnabled;
            }

            if (reasons.Any(r => QuotaReasons.Contains(r)) || exception.HttpStatusCode == HttpStatusCode.TooManyRequests)
            {
                return GoogleSearchConsoleErrorKind.QuotaExceeded;
            }

            return exception.HttpStatusCode switch
            {
                HttpStatusCode.Unauthorized => GoogleSearchConsoleErrorKind.InvalidCredentials,
                HttpStatusCode.Forbidden or HttpStatusCode.NotFound => GoogleSearchConsoleErrorKind.PermissionDenied,
                HttpStatusCode.InternalServerError or HttpStatusCode.BadGateway
                    or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout => GoogleSearchConsoleErrorKind.Unavailable,
                _ => GoogleSearchConsoleErrorKind.Unknown,
            };
        }
    }
}
