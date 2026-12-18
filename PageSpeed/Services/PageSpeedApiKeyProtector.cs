using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;

namespace PV.GoogleSearchConsoleModule.PageSpeed.Services
{
    /// <summary>
    /// Šifruje API klíč PageSpeed Insights v nastavení webu přes ASP.NET Core Data Protection (vlastní účel,
    /// oddělený od klíče servisního účtu). Klíč se nikdy neloguje.
    /// </summary>
    public sealed class PageSpeedApiKeyProtector
    {
        /// <summary>Účel (purpose) chráněných dat.</summary>
        private const string ProtectorPurpose = "PV.GoogleSearchConsoleModule.PageSpeedApiKey";

        /// <summary>Předpona zašifrované hodnoty v úložišti.</summary>
        private const string ProtectedPrefix = "protected:";

        private readonly IDataProtector _protector;
        private readonly ILogger<PageSpeedApiKeyProtector> _logger;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="dataProtectionProvider">Data Protection tenantu.</param>
        /// <param name="logger">Logger.</param>
        public PageSpeedApiKeyProtector(IDataProtectionProvider dataProtectionProvider, ILogger<PageSpeedApiKeyProtector> logger)
        {
            _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
            _logger = logger;
        }

        /// <summary>
        /// Zašifruje klíč pro uložení.
        /// </summary>
        /// <param name="value">Klíč, nebo prázdná hodnota.</param>
        /// <returns>Zašifrovaná hodnota s předponou, nebo prázdný text.</returns>
        public string Protect(string? value)
            => string.IsNullOrEmpty(value) ? string.Empty : ProtectedPrefix + _protector.Protect(value);

        /// <summary>
        /// Dešifruje uložený klíč.
        /// </summary>
        /// <param name="value">Uložená hodnota.</param>
        /// <returns>Klíč; prázdný text, když chybí nebo nejde dešifrovat (např. po přesunu webu bez klíčů Data Protection).</returns>
        public string Unprotect(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            if (!value.StartsWith(ProtectedPrefix, StringComparison.Ordinal))
            {
                return value;
            }

            try
            {
                return _protector.Unprotect(value[ProtectedPrefix.Length..]);
            }
            catch (CryptographicException ex)
            {
                _logger.LogError(ex, "API klíč PageSpeed Insights nelze dešifrovat. Je potřeba ho v nastavení zadat znovu.");
                return string.Empty;
            }
        }
    }
}
