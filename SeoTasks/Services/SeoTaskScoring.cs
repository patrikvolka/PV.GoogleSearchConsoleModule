using System.Security.Cryptography;
using System.Text;
using PV.GoogleSearchConsoleModule.PageSpeed.Models;
using PV.GoogleSearchConsoleModule.SeoTasks.Models;

namespace PV.GoogleSearchConsoleModule.SeoTasks.Services
{
    /// <summary>
    /// Kódy problémů indexace a rychlosti (problémy auditu mají Id pravidla auditu).
    /// </summary>
    public static class SeoTaskCodes
    {
        /// <summary>Stránka není v indexu Google.</summary>
        public const string IndexingNotIndexed = "indexing-not-indexed";

        /// <summary>Kontrola indexace stránky selhala.</summary>
        public const string IndexingFailed = "indexing-inspection-failed";

        /// <summary>Core Web Vitals skutečných návštěvníků jsou špatné.</summary>
        public const string SpeedFieldPoor = "speed-cwv-poor";

        /// <summary>Core Web Vitals skutečných návštěvníků potřebují zlepšit.</summary>
        public const string SpeedFieldNeedsImprovement = "speed-cwv-needs-improvement";

        /// <summary>Bez dat návštěvníků: skóre výkonu Lighthouse pod 50.</summary>
        public const string SpeedLabPoor = "speed-lab-poor";

        /// <summary>Bez dat návštěvníků: skóre výkonu Lighthouse 50–89.</summary>
        public const string SpeedLabNeedsImprovement = "speed-lab-needs-improvement";
    }

    /// <summary>
    /// Výpočty SEO úkolů: klíč problému, dopad a souhrnné SEO skóre (čisté funkce).
    /// </summary>
    public static class SeoTaskScoring
    {
        /// <summary>Váha skóre auditu v souhrnném skóre.</summary>
        public const int AuditWeight = 40;

        /// <summary>Váha indexace v souhrnném skóre.</summary>
        public const int IndexingWeight = 30;

        /// <summary>Váha rychlosti v souhrnném skóre.</summary>
        public const int SpeedWeight = 30;

        /// <summary>
        /// Stálý klíč problému: SHA-256 ze zdroje, kódu, zařízení a adresy (adresa bez ohledu na velikost písmen).
        /// </summary>
        /// <param name="source">Zdroj.</param>
        /// <param name="code">Kód problému.</param>
        /// <param name="strategy">Zařízení (rychlost), nebo <c>null</c>.</param>
        /// <param name="url">Adresa stránky.</param>
        /// <returns>Klíč (64 znaků).</returns>
        public static string MakeKey(SeoTaskSource source, string code, PageSpeedStrategy? strategy, string url)
        {
            var text = $"{(int)source}|{code}|{(strategy.HasValue ? (int)strategy.Value : -1)}|{url.ToLowerInvariant()}";
            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        }

        /// <summary>
        /// Dopad úkolu: váha závažnosti (chyba 10, varování 4, upozornění 1) × (1 + log10(1 + zobrazení)) × 10.
        /// Stránka s 1 000 zobrazeními za 28 dní má tak čtyřnásobný dopad proti stránce bez zobrazení.
        /// </summary>
        /// <param name="severity">Závažnost.</param>
        /// <param name="impressions">Zobrazení stránky ve vyhledávání za 28 dní.</param>
        /// <returns>Dopad (celé číslo pro řazení).</returns>
        public static int GetImpact(SeoTaskSeverity severity, int impressions)
        {
            var weight = severity switch
            {
                SeoTaskSeverity.Error => 10,
                SeoTaskSeverity.Warning => 4,
                _ => 1,
            };

            return (int)Math.Round(weight * (1 + Math.Log10(1 + Math.Max(0, impressions))) * 10);
        }

        /// <summary>
        /// Souhrnné SEO skóre: vážený průměr dostupných složek (audit 40, indexace 30, rychlost 30), váhy chybějících
        /// složek se rozdělí mezi ostatní.
        /// </summary>
        /// <param name="audit">Skóre auditu, nebo <c>null</c>.</param>
        /// <param name="indexedPercent">Podíl stránek v indexu, nebo <c>null</c>.</param>
        /// <param name="speed">Skóre rychlosti, nebo <c>null</c>.</param>
        /// <returns>Skóre 0–100, nebo <c>null</c> bez jediné složky.</returns>
        public static int? Combine(int? audit, int? indexedPercent, int? speed)
        {
            var parts = new[] { (audit, AuditWeight), (indexedPercent, IndexingWeight), (speed, SpeedWeight) }
                .Where(p => p.Item1.HasValue)
                .ToList();
            if (parts.Count == 0)
            {
                return null;
            }

            var total = parts.Sum(p => p.Item2);
            return (int)Math.Round(parts.Sum(p => p.Item1!.Value * (double)p.Item2) / total);
        }

        /// <summary>
        /// Skóre rychlosti jednoho měření: z hodnocení Core Web Vitals (dobré 100, potřebuje zlepšit 50, špatné 0),
        /// bez dat návštěvníků skóre výkonu Lighthouse.
        /// </summary>
        /// <param name="fieldCategory">Hodnocení CWV (<c>FAST</c>, <c>AVERAGE</c>, <c>SLOW</c>), nebo <c>null</c>.</param>
        /// <param name="performanceScore">Skóre výkonu, nebo <c>null</c>.</param>
        /// <returns>Skóre 0–100, nebo <c>null</c>.</returns>
        public static int? GetSpeedScore(string? fieldCategory, int? performanceScore) => fieldCategory switch
        {
            "FAST" => 100,
            "AVERAGE" => 50,
            "SLOW" => 0,
            _ => performanceScore,
        };

        /// <summary>
        /// Klíč pro spárování adresy úkolu s řádkem Search Console: host bez <c>www.</c>, cesta bez procentového
        /// kódování a lomítka na konci a dotaz, malými písmeny.
        /// </summary>
        /// <param name="url">Absolutní adresa.</param>
        /// <returns>Klíč, nebo <c>null</c> pro neplatnou adresu.</returns>
        public static string? TrafficKey(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return null;
            }

            var host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
            var path = Uri.UnescapeDataString(uri.AbsolutePath).TrimEnd('/');
            return (host + path + uri.Query).ToLowerInvariant();
        }
    }
}
