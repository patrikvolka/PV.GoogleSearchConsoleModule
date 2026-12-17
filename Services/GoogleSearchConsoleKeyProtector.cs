using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Šifruje a dešifruje klíč servisního účtu uložený v nastavení webu.
    /// </summary>
    public interface IGoogleSearchConsoleKeyProtector
    {
        /// <summary>
        /// Zašifruje klíč servisního účtu pro uložení.
        /// </summary>
        /// <param name="value">Nešifrovaný obsah JSON klíče.</param>
        /// <returns>Zašifrovaná hodnota s prefixem, nebo prázdný řetězec, pokud klíč není zadán.</returns>
        string Protect(string? value);

        /// <summary>
        /// Dešifruje uložený klíč servisního účtu.
        /// </summary>
        /// <param name="value">Hodnota z úložiště (zašifrovaná s prefixem, nebo starší nešifrovaná).</param>
        /// <returns>Nešifrovaný obsah JSON klíče; prázdný řetězec, pokud klíč není uložen nebo ho nelze dešifrovat.</returns>
        string Unprotect(string? value);
    }

    /// <summary>
    /// Implementace <see cref="IGoogleSearchConsoleKeyProtector"/> nad ASP.NET Core Data Protection (klíče tenantu OrchardCore).
    /// </summary>
    /// <remarks>
    /// Zašifrovaná hodnota má prefix <see cref="ProtectedPrefix"/>. Starší nešifrovaná hodnota se při čtení použije
    /// beze změny a zašifruje se při dalším uložení nastavení.
    /// </remarks>
    public sealed class GoogleSearchConsoleKeyProtector : IGoogleSearchConsoleKeyProtector
    {
        /// <summary>
        /// Účel (purpose) pro <see cref="IDataProtector"/>; změna by znemožnila dešifrovat uložené klíče.
        /// </summary>
        private const string ProtectorPurpose = "PV.GoogleSearchConsoleModule.ServiceAccountKey";

        /// <summary>
        /// Prefix, kterým se v úložišti označuje zašifrovaná hodnota.
        /// </summary>
        private const string ProtectedPrefix = "protected:";

        private readonly IDataProtector _protector;
        private readonly ILogger<GoogleSearchConsoleKeyProtector> _logger;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="dataProtectionProvider">Poskytovatel Data Protection.</param>
        /// <param name="logger">Logger.</param>
        public GoogleSearchConsoleKeyProtector(
            IDataProtectionProvider dataProtectionProvider,
            ILogger<GoogleSearchConsoleKeyProtector> logger)
        {
            _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
            _logger = logger;
        }

        /// <inheritdoc/>
        public string Protect(string? value)
            => string.IsNullOrEmpty(value) ? string.Empty : ProtectedPrefix + _protector.Protect(value);

        /// <inheritdoc/>
        public string Unprotect(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            if (!value.StartsWith(ProtectedPrefix, StringComparison.Ordinal))
            {
                // Starší nešifrovaná hodnota – zašifruje se při dalším uložení nastavení.
                return value;
            }

            try
            {
                return _protector.Unprotect(value[ProtectedPrefix.Length..]);
            }
            catch (CryptographicException ex)
            {
                // Typicky po ztrátě nebo výměně klíčů Data Protection (přesun aplikace, smazání App_Data).
                _logger.LogError(ex, "Klíč servisního účtu Google Search Console nelze dešifrovat. Je potřeba ho v nastavení zadat znovu.");
                return string.Empty;
            }
        }
    }
}
