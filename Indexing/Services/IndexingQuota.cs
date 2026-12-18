using System.Globalization;
using PV.GoogleSearchConsoleModule.Indexing.Models;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Indexing.Services
{
    /// <summary>
    /// Výpočty denní kvóty URL Inspection API (čisté funkce). Google kvótu počítá na property a den a obnovuje ji
    /// o půlnoci pacifického času.
    /// </summary>
    public static class IndexingQuota
    {
        /// <summary>
        /// Kolikrát za den běží úloha na pozadí (každých 10 minut). Podle toho se denní limit rozkládá do celého dne.
        /// </summary>
        public const int RunsPerDay = 24 * 6;

        /// <summary>
        /// Vrátí den kvóty (pacifický čas) ve formátu <c>yyyy-MM-dd</c>.
        /// </summary>
        /// <param name="utcNow">Aktuální čas (UTC).</param>
        /// <returns>Den kvóty.</returns>
        public static string GetDay(DateTime utcNow)
            => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(AsUtc(utcNow), SearchConsoleDateRange.DataTimeZone))
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>
        /// Vrátí okamžik další obnovy kvóty (nejbližší půlnoc pacifického času) v UTC.
        /// </summary>
        /// <param name="utcNow">Aktuální čas (UTC).</param>
        /// <returns>Čas obnovy kvóty (UTC).</returns>
        public static DateTime GetNextReset(DateTime utcNow)
        {
            var zone = SearchConsoleDateRange.DataTimeZone;
            var local = TimeZoneInfo.ConvertTimeFromUtc(AsUtc(utcNow), zone);
            var midnight = DateTime.SpecifyKind(local.Date.AddDays(1), DateTimeKind.Unspecified);

            // Půlnoc v pacifickém čase nikdy nepadá do přechodu na letní čas (ten je ve 2:00), převod je jednoznačný.
            return TimeZoneInfo.ConvertTimeToUtc(midnight, zone);
        }

        /// <summary>
        /// Vynuluje čerpání, pokud stav patří k dřívějšímu dni, a zruší blokaci po obnově kvóty.
        /// </summary>
        /// <param name="state">Stav kontroly indexace.</param>
        /// <param name="utcNow">Aktuální čas (UTC).</param>
        /// <returns><c>true</c>, pokud se stav změnil.</returns>
        public static bool Refresh(IndexingState state, DateTime utcNow)
        {
            ArgumentNullException.ThrowIfNull(state);

            var changed = false;
            var day = GetDay(utcNow);
            if (state.QuotaDay != day)
            {
                state.QuotaDay = day;
                state.QuotaUsed = 0;
                changed = true;
            }

            if (state.QuotaBlockedUntilUtc is { } blockedUntil && blockedUntil <= utcNow)
            {
                state.QuotaBlockedUntilUtc = null;
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// Kolik kontrol zbývá dnes podle limitu z nastavení.
        /// </summary>
        /// <param name="state">Stav po <see cref="Refresh"/>.</param>
        /// <param name="dailyLimit">Denní limit z nastavení.</param>
        /// <param name="utcNow">Aktuální čas (UTC).</param>
        /// <returns>Počet zbývajících kontrol (0, když je kvóta vyčerpaná nebo blokovaná Googlem).</returns>
        public static int GetRemaining(IndexingState state, int dailyLimit, DateTime utcNow)
        {
            ArgumentNullException.ThrowIfNull(state);

            if (state.QuotaBlockedUntilUtc > utcNow)
            {
                return 0;
            }

            return Math.Max(0, ClampLimit(dailyLimit) - state.QuotaUsed);
        }

        /// <summary>
        /// Kolik kontrol smí provést jeden běh úlohy na pozadí, aby se denní limit rozložil do celého dne.
        /// </summary>
        /// <param name="dailyLimit">Denní limit z nastavení.</param>
        /// <param name="remaining">Zbývající kontroly dnes.</param>
        /// <returns>Počet kontrol pro jeden běh.</returns>
        public static int GetPerRunAllowance(int dailyLimit, int remaining)
        {
            var perRun = (int)Math.Ceiling(ClampLimit(dailyLimit) / (double)RunsPerDay);
            return Math.Clamp(perRun, 0, Math.Max(0, remaining));
        }

        /// <summary>
        /// Omezí denní limit na rozsah 1 až <see cref="IndexingSettings.GoogleDailyQuota"/>.
        /// </summary>
        /// <param name="dailyLimit">Limit z nastavení.</param>
        /// <returns>Platný limit.</returns>
        public static int ClampLimit(int dailyLimit) => Math.Clamp(dailyLimit, 1, IndexingSettings.GoogleDailyQuota);

        /// <summary>
        /// Označí čas jako UTC (YesSql vrací <see cref="DateTimeKind.Unspecified"/>).
        /// </summary>
        /// <param name="value">Čas v UTC.</param>
        /// <returns>Tentýž čas s <see cref="DateTimeKind.Utc"/>.</returns>
        private static DateTime AsUtc(DateTime value)
            => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}
