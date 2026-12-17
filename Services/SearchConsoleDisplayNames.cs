using System.Collections.Frozen;
using System.Globalization;
using Microsoft.Extensions.Localization;
using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Čitelné názvy hodnot dimenzí Search Console pro zobrazení v administraci (zařízení, země).
    /// </summary>
    /// <remarks>
    /// Search Console vrací zařízení jako <c>DESKTOP</c>/<c>MOBILE</c>/<c>TABLET</c> a země jako kód ISO 3166-1 alpha-3
    /// malými písmeny (<c>cze</c>). .NET neumí název země přeložit do libovolného jazyka, proto server vrací anglický
    /// název a dvoupísmenný kód; skript <c>region-names.js</c> ho v prohlížeči nahradí názvem v jazyce administrace
    /// (<c>Intl.DisplayNames</c>).
    /// </remarks>
    public class SearchConsoleDisplayNames
    {
        /// <summary>
        /// Převod kódu země alpha-3 na alpha-2 (sestavený jednou z kultur .NET).
        /// </summary>
        private static readonly Lazy<FrozenDictionary<string, RegionInfo>> _regions = new(BuildRegions);

        /// <summary>
        /// Lokalizace názvů zařízení.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="localizer">Lokalizace názvů zařízení.</param>
        public SearchConsoleDisplayNames(IStringLocalizer<SearchConsoleDisplayNames> localizer)
        {
            S = localizer;
        }

        /// <summary>
        /// Vrátí přeložený název typu zařízení.
        /// </summary>
        /// <param name="device">Hodnota dimenze <c>device</c> z Search Console.</param>
        /// <returns>Přeložený název, u neznámé hodnoty původní hodnota.</returns>
        public string GetDeviceName(string? device) => device?.ToUpperInvariant() switch
        {
            "DESKTOP" => S["Desktop"],
            "MOBILE" => S["Mobile"],
            "TABLET" => S["Tablet"],
            _ => device ?? string.Empty,
        };

        /// <summary>
        /// Vrátí přeložený název typu vyhledávání.
        /// </summary>
        /// <param name="type">Typ vyhledávání.</param>
        /// <returns>Přeložený název.</returns>
        public string GetSearchTypeName(SearchConsoleSearchType type) => type switch
        {
            SearchConsoleSearchType.Image => S["Image"],
            SearchConsoleSearchType.Video => S["Video"],
            SearchConsoleSearchType.News => S["News"],
            SearchConsoleSearchType.Discover => S["Discover"],
            SearchConsoleSearchType.GoogleNews => S["Google News"],
            _ => S["Web"],
        };

        /// <summary>
        /// Vrátí údaje o zemi pro zobrazení.
        /// </summary>
        /// <param name="code">Hodnota dimenze <c>country</c> z Search Console (ISO 3166-1 alpha-3).</param>
        /// <returns>
        /// Dvoupísmenný kód (pro překlad v prohlížeči; <c>null</c> u neznámé země) a anglický název,
        /// u neznámé země kód velkými písmeny.
        /// </returns>
        public static SearchConsoleCountry GetCountry(string? code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return new SearchConsoleCountry(null, string.Empty);
            }

            return _regions.Value.TryGetValue(code, out var region)
                ? new SearchConsoleCountry(region.TwoLetterISORegionName, region.EnglishName)
                : new SearchConsoleCountry(null, code.ToUpperInvariant());
        }

        /// <summary>
        /// Sestaví slovník zemí podle kódu alpha-3 ze všech specifických kultur .NET.
        /// </summary>
        /// <returns>Slovník kód alpha-3 → <see cref="RegionInfo"/> (bez ohledu na velikost písmen).</returns>
        private static FrozenDictionary<string, RegionInfo> BuildRegions()
        {
            var regions = new Dictionary<string, RegionInfo>(StringComparer.OrdinalIgnoreCase);

            foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
            {
                try
                {
                    var region = new RegionInfo(culture.Name);
                    regions.TryAdd(region.ThreeLetterISORegionName, region);
                }
                catch (ArgumentException)
                {
                    // Kultura bez platné oblasti (např. v režimu invariantní globalizace).
                }
            }

            return regions.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Země pro zobrazení v tabulkách.
    /// </summary>
    /// <param name="TwoLetterCode">Kód ISO 3166-1 alpha-2 pro překlad v prohlížeči; <c>null</c> u neznámé země.</param>
    /// <param name="Name">Anglický název, u neznámé země kód velkými písmeny.</param>
    public readonly record struct SearchConsoleCountry(string? TwoLetterCode, string Name);
}
