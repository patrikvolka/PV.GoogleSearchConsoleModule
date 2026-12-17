using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using OrchardCore.Environment.Shell;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Paměťová cache dat Google Search Console s klíči oddělenými podle tenantu a property
    /// a s možností zneplatnit všechny záznamy najednou.
    /// </summary>
    public interface IGoogleSearchConsoleCache
    {
        /// <summary>
        /// Sestaví klíč cache z názvu tenantu, property a částí popisujících dotaz.
        /// </summary>
        /// <param name="siteUrl">Property v Search Console.</param>
        /// <param name="parts">Části dotazu (dimenze, období, počet řádků).</param>
        /// <returns>Klíč cache.</returns>
        string BuildKey(string siteUrl, params object[] parts);

        /// <summary>
        /// Zkusí načíst hodnotu z cache.
        /// </summary>
        /// <typeparam name="T">Typ uložené hodnoty.</typeparam>
        /// <param name="key">Klíč z <see cref="BuildKey"/>.</param>
        /// <param name="value">Nalezená hodnota.</param>
        /// <returns><c>true</c>, pokud hodnota v cache je.</returns>
        bool TryGet<T>(string key, [MaybeNullWhen(false)] out T value) where T : class;

        /// <summary>
        /// Uloží hodnotu do cache na výchozí dobu (<see cref="GoogleSearchConsoleCache.Expiration"/>).
        /// </summary>
        /// <typeparam name="T">Typ hodnoty.</typeparam>
        /// <param name="key">Klíč z <see cref="BuildKey"/>.</param>
        /// <param name="value">Hodnota.</param>
        void Set<T>(string key, T value) where T : class;

        /// <summary>
        /// Zneplatní všechny záznamy této cache v aktuálním tenantu (např. po změně nastavení).
        /// </summary>
        void Invalidate();
    }

    /// <summary>
    /// Implementace <see cref="IGoogleSearchConsoleCache"/> nad <see cref="IMemoryCache"/>, registrovaná jako singleton tenantu.
    /// </summary>
    /// <remarks>
    /// Každý záznam je navázán na <see cref="CancellationChangeToken"/> sdíleného <see cref="CancellationTokenSource"/>.
    /// <see cref="Invalidate"/> zdroj zruší (tím vyprší všechny záznamy) a nahradí ho novým. Název tenantu v klíči
    /// chrání před sdílením dat, pokud je <see cref="IMemoryCache"/> společná pro více tenantů.
    /// </remarks>
    public class GoogleSearchConsoleCache : IGoogleSearchConsoleCache
    {
        /// <summary>
        /// Doba platnosti záznamu. Search Console aktualizuje data přibližně jednou denně.
        /// </summary>
        public static readonly TimeSpan Expiration = TimeSpan.FromHours(1);

        private const string KeyPrefix = "PV.GoogleSearchConsoleModule";

        private readonly IMemoryCache _memoryCache;
        private readonly string _tenantName;
        private CancellationTokenSource _resetTokenSource = new();

        /// <summary>
        /// Vytvoří instanci cache.
        /// </summary>
        /// <param name="memoryCache">Paměťová cache.</param>
        /// <param name="shellSettings">Nastavení aktuálního tenantu (pro oddělení klíčů).</param>
        public GoogleSearchConsoleCache(IMemoryCache memoryCache, ShellSettings shellSettings)
        {
            _memoryCache = memoryCache;
            _tenantName = shellSettings.Name;
        }

        /// <inheritdoc/>
        public string BuildKey(string siteUrl, params object[] parts)
            => $"{KeyPrefix}:{_tenantName}:{siteUrl}:{string.Join(':', parts)}";

        /// <inheritdoc/>
        public bool TryGet<T>(string key, [MaybeNullWhen(false)] out T value) where T : class
            => _memoryCache.TryGetValue(key, out value) && value != null;

        /// <inheritdoc/>
        public void Set<T>(string key, T value) where T : class
        {
            var options = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = Expiration
            };
            options.AddExpirationToken(new CancellationChangeToken(Volatile.Read(ref _resetTokenSource).Token));

            _memoryCache.Set(key, value, options);
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
            // Bez Dispose: souběžné Set mohlo právě získat starý zdroj a sahat na jeho Token.
            var previous = Interlocked.Exchange(ref _resetTokenSource, new CancellationTokenSource());
            previous.Cancel();
        }
    }
}
