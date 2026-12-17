using Microsoft.Extensions.Logging;
using OrchardCore.Entities;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Načítá nastavení modulu z nastavení webu. Klíč servisního účtu je uložený zašifrovaný
    /// přes <see cref="IGoogleSearchConsoleKeyProtector"/>; obsah klíče se nikdy neloguje.
    /// </summary>
    public class GoogleSearchConsoleSettingsService : IGoogleSearchConsoleSettingsService
    {
        private readonly ISiteService _siteService;
        private readonly IGoogleSearchConsoleKeyProtector _keyProtector;
        private readonly ILogger<GoogleSearchConsoleSettingsService> _logger;

        /// <summary>
        /// Nastavení (s dešifrovaným klíčem) načtené v rámci aktuálního requestu (služba je scoped).
        /// </summary>
        private GoogleSearchConsoleSettings? _current;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="siteService">Služba pro přístup k nastavení webu.</param>
        /// <param name="keyProtector">Šifrování klíče servisního účtu.</param>
        /// <param name="logger">Logger.</param>
        public GoogleSearchConsoleSettingsService(
            ISiteService siteService,
            IGoogleSearchConsoleKeyProtector keyProtector,
            ILogger<GoogleSearchConsoleSettingsService> logger)
        {
            _siteService = siteService;
            _keyProtector = keyProtector;
            _logger = logger;
        }

        /// <inheritdoc/>
        public async Task<GoogleSearchConsoleSettings> GetSettingsAsync()
        {
            if (_current == null)
            {
                try
                {
                    var site = await _siteService.GetSiteSettingsAsync();
                    // Kopie: dešifrovaný klíč se nesmí dostat do sdílené instance nastavení webu v cache.
                    var settings = Copy(site.GetOrCreate<GoogleSearchConsoleSettings>());
                    settings.ServiceAccountKey = _keyProtector.Unprotect(settings.ServiceAccountKey);
                    _current = settings;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Chyba při načítání nastavení Google Search Console");
                    return new GoogleSearchConsoleSettings();
                }
            }

            return Copy(_current);
        }

        /// <inheritdoc/>
        public async Task<bool> IsConfiguredAsync()
        {
            var settings = await GetSettingsAsync();
            return !string.IsNullOrEmpty(settings.ServiceAccountKey) &&
                   !string.IsNullOrEmpty(settings.SiteUrl) &&
                   settings.IsEnabled;
        }

        /// <summary>
        /// Vytvoří mělkou kopii nastavení.
        /// </summary>
        /// <param name="source">Zdrojové nastavení.</param>
        /// <returns>Nová instance se stejnými hodnotami.</returns>
        private static GoogleSearchConsoleSettings Copy(GoogleSearchConsoleSettings source) => new()
        {
            ServiceAccountKey = source.ServiceAccountKey,
            SiteUrl = source.SiteUrl,
            IsEnabled = source.IsEnabled,
            DataRetentionDays = source.DataRetentionDays,
            BrandRegex = source.BrandRegex,
        };
    }
}
