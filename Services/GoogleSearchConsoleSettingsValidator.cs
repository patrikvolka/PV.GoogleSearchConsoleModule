using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;
using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Kontrola formuláře nastavení a sestavení nastavení z něj. Používá ho editor na stránce Nastavení
    /// (<see cref="Drivers.GoogleSearchConsoleSettingsDisplayDriver"/>) i test připojení v administračním controlleru.
    /// </summary>
    public class GoogleSearchConsoleSettingsValidator
    {
        /// <summary>
        /// Lokalizace chybových hlášek.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="localizer">Lokalizace chybových hlášek.</param>
        public GoogleSearchConsoleSettingsValidator(IStringLocalizer<GoogleSearchConsoleSettingsValidator> localizer)
        {
            S = localizer;
        }

        /// <summary>
        /// Sestaví nastavení z formuláře a chyby zapíše do <paramref name="modelState"/>.
        /// </summary>
        /// <remarks>Výsledný klíč: nově vložený, jinak žádný (při odebrání), jinak uložený.</remarks>
        /// <param name="model">Odeslaný formulář.</param>
        /// <param name="storedKey">Uložený dešifrovaný klíč servisního účtu.</param>
        /// <param name="requireConnection">Zda jsou property a klíč povinné (zapnutý modul, test připojení).</param>
        /// <param name="modelState">Stav modelu, do kterého se zapisují chyby.</param>
        /// <param name="prefix">Prefix názvů polí formuláře (prefix driveru), prázdný bez prefixu.</param>
        /// <returns>Nastavení s nešifrovaným klíčem; platné jen při <c>modelState.IsValid</c>.</returns>
        public GoogleSearchConsoleSettings Validate(
            GoogleSearchConsoleSettingsViewModel model,
            string? storedKey,
            bool requireConnection,
            ModelStateDictionary modelState,
            string? prefix = null)
        {
            string Key(string name) => string.IsNullOrEmpty(prefix) ? name : prefix + "." + name;

            var newKey = model.ServiceAccountKey?.Trim();
            string? serviceAccountKey;
            if (!string.IsNullOrEmpty(newKey))
            {
                var keyStatus = ServiceAccountKeyParser.Parse(newKey, out _);
                if (keyStatus != ServiceAccountKeyStatus.Valid)
                {
                    modelState.AddModelError(Key(nameof(model.ServiceAccountKey)), GetKeyErrorMessage(keyStatus));
                }

                serviceAccountKey = newKey;
            }
            else
            {
                serviceAccountKey = model.RemoveServiceAccountKey ? null : storedKey;
            }

            var siteUrl = NormalizeSiteUrl(model.SiteUrl, out var siteUrlError);
            if (siteUrlError != null)
            {
                modelState.AddModelError(Key(nameof(model.SiteUrl)), siteUrlError);
            }

            if (requireConnection)
            {
                if (string.IsNullOrEmpty(siteUrl) && siteUrlError == null)
                {
                    modelState.AddModelError(Key(nameof(model.SiteUrl)), S["Enter the Search Console property to enable the module."]);
                }

                if (string.IsNullOrEmpty(serviceAccountKey))
                {
                    modelState.AddModelError(Key(nameof(model.ServiceAccountKey)), S["Enter the service account key to enable the module."]);
                }
            }

            // Chybu převodu (nečíselná hodnota) už zapsal model binder.
            var daysKey = Key(nameof(model.DataRetentionDays));
            if (modelState.GetFieldValidationState(daysKey) != ModelValidationState.Invalid && !IsValidDays(model.DataRetentionDays))
            {
                modelState.AddModelError(daysKey, GetDaysErrorMessage());
            }

            var brandRegex = string.IsNullOrWhiteSpace(model.BrandRegex) ? null : model.BrandRegex.Trim();
            var brandRegexError = GetBrandRegexError(brandRegex);
            if (brandRegexError != null)
            {
                modelState.AddModelError(Key(nameof(model.BrandRegex)), brandRegexError);
            }

            return new GoogleSearchConsoleSettings
            {
                IsEnabled = model.IsEnabled,
                SiteUrl = siteUrl,
                ServiceAccountKey = serviceAccountKey,
                DataRetentionDays = model.DataRetentionDays,
                BrandRegex = brandRegex,
            };
        }

        /// <summary>
        /// Zkontroluje regulární výraz značky. Search Console používá syntaxi RE2: kontroluje se, že výraz jde
        /// zkompilovat v .NET a nepoužívá konstrukce, které RE2 nezná (lookahead, lookbehind, zpětné odkazy).
        /// </summary>
        /// <param name="brandRegex">Výraz bez okrajových mezer; <c>null</c> = nevyplněno.</param>
        /// <returns>Chybová zpráva, nebo <c>null</c>, pokud je výraz platný nebo prázdný.</returns>
        private string? GetBrandRegexError(string? brandRegex)
        {
            if (brandRegex == null)
            {
                return null;
            }

            if (brandRegex.Length > GoogleSearchConsoleSettings.MaxBrandRegexLength)
            {
                return S["The brand regular expression can have at most {0} characters.", GoogleSearchConsoleSettings.MaxBrandRegexLength];
            }

            if (_unsupportedRe2Constructs.IsMatch(brandRegex))
            {
                return S["The brand regular expression uses lookahead, lookbehind or a backreference, which Search Console does not support."];
            }

            try
            {
                _ = new Regex(brandRegex, RegexOptions.None, TimeSpan.FromSeconds(1));
                return null;
            }
            catch (ArgumentException)
            {
                return S["The brand regular expression is not valid."];
            }
        }

        /// <summary>
        /// Konstrukce .NET regulárních výrazů, které RE2 nepodporuje: <c>(?=</c>, <c>(?!</c>, <c>(?&lt;=</c>,
        /// <c>(?&lt;!</c>, <c>\1</c>–<c>\9</c> a <c>\k&lt;…&gt;</c>.
        /// </summary>
        private static readonly Regex _unsupportedRe2Constructs = new(@"\(\?<?[=!]|\\[1-9]|\\k<", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        /// <summary>
        /// Zjistí, zda je počet dní v povoleném rozsahu.
        /// </summary>
        /// <param name="days">Počet dní.</param>
        /// <returns><c>true</c> pro <see cref="GoogleSearchConsoleSettings.MinDays"/>–<see cref="GoogleSearchConsoleSettings.MaxDays"/>.</returns>
        public static bool IsValidDays(int days)
            => days is >= GoogleSearchConsoleSettings.MinDays and <= GoogleSearchConsoleSettings.MaxDays;

        /// <summary>
        /// Vrátí lokalizovanou chybu pro počet dní mimo povolený rozsah.
        /// </summary>
        /// <returns>Chybová zpráva.</returns>
        public string GetDaysErrorMessage()
            => S["The period must be between {0} and {1} days.", GoogleSearchConsoleSettings.MinDays, GoogleSearchConsoleSettings.MaxDays];

        /// <summary>
        /// Zkontroluje a upraví zadanou property Search Console.
        /// </summary>
        /// <param name="value">Zadaná hodnota.</param>
        /// <param name="error">Chybová zpráva, pokud hodnota není platná; jinak <c>null</c>.</param>
        /// <returns>
        /// <c>sc-domain:…</c> beze změny, URL prefix s doplněným koncovým lomítkem, <c>null</c> pro prázdnou hodnotu.
        /// </returns>
        private string? NormalizeSiteUrl(string? value, out string? error)
        {
            error = null;
            var siteUrl = value?.Trim();

            if (string.IsNullOrEmpty(siteUrl))
            {
                return null;
            }

            if (siteUrl.StartsWith("sc-domain:", StringComparison.OrdinalIgnoreCase))
            {
                var domain = siteUrl["sc-domain:".Length..];
                if (domain.Length == 0 || domain.Any(c => char.IsWhiteSpace(c) || c == '/' || c == ':'))
                {
                    error = S["Enter the domain property as sc-domain:example.com."];
                    return siteUrl;
                }

                return "sc-domain:" + domain;
            }

            if (!Uri.TryCreate(siteUrl, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
                || !string.IsNullOrEmpty(uri.Query)
                || !string.IsNullOrEmpty(uri.Fragment))
            {
                error = S["Enter the property as a URL prefix (https://example.com/) or a domain (sc-domain:example.com)."];
                return siteUrl;
            }

            // Property typu URL prefix končí v Search Console vždy lomítkem.
            return siteUrl.EndsWith('/') ? siteUrl : siteUrl + "/";
        }

        /// <summary>
        /// Vrátí lokalizovanou chybu pro neplatný klíč servisního účtu.
        /// </summary>
        /// <param name="status">Výsledek kontroly klíče.</param>
        /// <returns>Chybová zpráva.</returns>
        private string GetKeyErrorMessage(ServiceAccountKeyStatus status) => status switch
        {
            ServiceAccountKeyStatus.NotServiceAccount => S["The JSON is not a service account key (type must be \"service_account\")."],
            ServiceAccountKeyStatus.MissingFields => S["The service account key is missing client_email or private_key."],
            _ => S["The service account key is not valid JSON."],
        };
    }
}
