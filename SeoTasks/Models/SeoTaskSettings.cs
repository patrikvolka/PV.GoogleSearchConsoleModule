using System.Net.Mail;

namespace PV.GoogleSearchConsoleModule.SeoTasks.Models
{
    /// <summary>
    /// Nastavení SEO úkolů (týdenní e-mail se souhrnem), uložené v nastavení webu (site settings).
    /// </summary>
    public class SeoTaskSettings
    {
        /// <summary>Kolik příjemců jde nejvýše zadat.</summary>
        public const int MaxRecipients = 20;

        /// <summary>Od kolika hodin (místní čas webu) se týdenní e-mail odesílá.</summary>
        public const int SendHour = 7;

        /// <summary>Zda posílat týdenní e-mail se souhrnem.</summary>
        public bool WeeklyEmailEnabled { get; set; }

        /// <summary>Příjemci týdenního e-mailu oddělení čárkou, středníkem nebo novým řádkem.</summary>
        public string? Recipients { get; set; }

        /// <summary>Den v týdnu, kdy se e-mail odesílá (místní čas webu).</summary>
        public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

        /// <summary>
        /// Rozdělí text s příjemci na e-mailové adresy.
        /// </summary>
        /// <param name="text">Příjemci oddělení čárkou, středníkem nebo novým řádkem.</param>
        /// <param name="invalid">Části, které nejsou platnou e-mailovou adresou.</param>
        /// <returns>Platné adresy bez duplicit (porovnání bez ohledu na velikost písmen).</returns>
        public static List<string> ParseRecipients(string? text, out List<string> invalid)
        {
            invalid = [];
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return result;
            }

            foreach (var part in text.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                // Jen samotná adresa: "Jméno <adresa>" by se v textu e-mailu zobrazovalo zbytečně.
                if (MailAddress.TryCreate(part, out var address) && address.Address == part && address.Host.Contains('.'))
                {
                    if (!result.Contains(address.Address, StringComparer.OrdinalIgnoreCase))
                    {
                        result.Add(address.Address);
                    }
                }
                else
                {
                    invalid.Add(part);
                }
            }

            return result;
        }
    }

    /// <summary>
    /// Formulář nastavení SEO úkolů.
    /// </summary>
    public class SeoTaskSettingsViewModel
    {
        /// <inheritdoc cref="SeoTaskSettings.WeeklyEmailEnabled"/>
        public bool WeeklyEmailEnabled { get; set; }

        /// <inheritdoc cref="SeoTaskSettings.Recipients"/>
        public string? Recipients { get; set; }

        /// <inheritdoc cref="SeoTaskSettings.DayOfWeek"/>
        public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

        /// <summary>Zda je zapnutý modul OrchardCore Email (služba pro odesílání e-mailů).</summary>
        public bool EmailAvailable { get; set; }

        /// <summary>Kdy se týdenní e-mail naposledy odeslal (UTC), nebo <c>null</c>.</summary>
        public DateTime? LastEmailUtc { get; set; }

        /// <summary>Chyba posledního odeslání, nebo <c>null</c>.</summary>
        public string? LastEmailError { get; set; }
    }
}
