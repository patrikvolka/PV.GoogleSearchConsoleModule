using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Čtení nastavení modulu uloženého v nastavení webu. Ukládá ho stránka Nastavení OrchardCore
    /// (<see cref="Drivers.GoogleSearchConsoleSettingsDisplayDriver"/>).
    /// </summary>
    public interface IGoogleSearchConsoleSettingsService
    {
        /// <summary>
        /// Načte nastavení s dešifrovaným klíčem servisního účtu.
        /// </summary>
        /// <returns>Kopie nastavení; při chybě výchozí nastavení. Klíč je prázdný, pokud není uložen nebo nejde dešifrovat.</returns>
        Task<GoogleSearchConsoleSettings> GetSettingsAsync();

        /// <summary>
        /// Zjistí, zda je modul zapnutý a má vyplněnou property i klíč.
        /// </summary>
        /// <returns><c>true</c>, pokud lze volat Search Console API.</returns>
        Task<bool> IsConfiguredAsync();
    }
}
