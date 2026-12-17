using Microsoft.Extensions.Localization;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Lokalizované hlášky pro chyby Google Search Console (<see cref="GoogleSearchConsoleException"/>).
    /// </summary>
    public interface IGoogleSearchConsoleErrorLocalizer
    {
        /// <summary>
        /// Vrátí srozumitelnou hlášku pro uživatele.
        /// </summary>
        /// <param name="exception">Chyba Google Search Console.</param>
        /// <returns>Lokalizovaný text.</returns>
        string GetMessage(GoogleSearchConsoleException exception);
    }

    /// <summary>
    /// Implementace <see cref="IGoogleSearchConsoleErrorLocalizer"/>.
    /// </summary>
    public sealed class GoogleSearchConsoleErrorLocalizer : IGoogleSearchConsoleErrorLocalizer
    {
        private readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="localizer">Lokalizace textů.</param>
        public GoogleSearchConsoleErrorLocalizer(IStringLocalizer<GoogleSearchConsoleErrorLocalizer> localizer)
        {
            S = localizer;
        }

        /// <inheritdoc/>
        public string GetMessage(GoogleSearchConsoleException exception) => exception.Kind switch
        {
            GoogleSearchConsoleErrorKind.NotConfigured =>
                S["The Search Console property or the service account key is missing."],
            GoogleSearchConsoleErrorKind.InvalidCredentials =>
                S["The service account key is invalid, revoked or cannot be read. Check the key in the settings."],
            GoogleSearchConsoleErrorKind.ApiNotEnabled =>
                S["The Google Search Console API is not enabled in the Google Cloud project of the service account."],
            GoogleSearchConsoleErrorKind.PermissionDenied =>
                S["The service account does not have access to this Search Console property, or the property does not exist. Check the property and add the service account e-mail to it as a user."],
            GoogleSearchConsoleErrorKind.QuotaExceeded =>
                S["The Google Search Console API quota has been exhausted. Try again later."],
            GoogleSearchConsoleErrorKind.Unavailable =>
                S["Google Search Console is temporarily unavailable. Try again later."],
            _ =>
                S["Error loading data: {0}", exception.Message],
        };
    }
}
