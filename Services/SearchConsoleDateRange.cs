using System.Globalization;
using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Období dotazu na Search Analytics API (oba dny včetně).
    /// </summary>
    /// <param name="Start">První den období.</param>
    /// <param name="End">Poslední den období.</param>
    public readonly record struct SearchConsoleDateRange(DateOnly Start, DateOnly End)
    {
        /// <summary>
        /// O kolik dní se konec období posouvá před dnešek. Data za poslední 2–3 dny jsou v Search Console
        /// neúplná, s nimi by graf na konci vždy „padal“ k nule a součty by byly podhodnocené.
        /// </summary>
        public const int DataDelayDays = 3;

        /// <summary>
        /// Časové pásmo, ve kterém Search Console vede data a obnovuje denní kvóty API (pacifický čas).
        /// </summary>
        internal static readonly TimeZoneInfo DataTimeZone = FindDataTimeZone();

        /// <summary>
        /// První den období ve formátu API (<c>yyyy-MM-dd</c>).
        /// </summary>
        public string StartText => Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>
        /// Poslední den období ve formátu API (<c>yyyy-MM-dd</c>).
        /// </summary>
        public string EndText => End.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>
        /// Vrátí období <paramref name="days"/> dní, které končí <see cref="DataDelayDays"/> dní před dneškem
        /// (podle pacifického času).
        /// </summary>
        /// <param name="days">Počet dní; omezí se na rozsah <see cref="GoogleSearchConsoleSettings.MinDays"/>–<see cref="GoogleSearchConsoleSettings.MaxDays"/>.</param>
        /// <returns>Období dotazu.</returns>
        public static SearchConsoleDateRange ForLastDays(int days) => ForLastDays(days, includeFreshData: false);

        /// <summary>
        /// Vrátí období <paramref name="days"/> dní, které končí <see cref="DataDelayDays"/> dní před dneškem, nebo
        /// s čerstvými daty <see cref="FreshDataDelayDays"/> den před dneškem (podle pacifického času).
        /// </summary>
        /// <param name="days">Počet dní; omezí se na rozsah <see cref="GoogleSearchConsoleSettings.MinDays"/>–<see cref="GoogleSearchConsoleSettings.MaxDays"/>.</param>
        /// <param name="includeFreshData">Zda období končí včera (s neúplnými daty, <c>dataState = all</c>).</param>
        /// <returns>Období dotazu.</returns>
        public static SearchConsoleDateRange ForLastDays(int days, bool includeFreshData)
        {
            days = ClampDays(days);
            var end = Today().AddDays(-(includeFreshData ? FreshDataDelayDays : DataDelayDays));
            return new SearchConsoleDateRange(end.AddDays(-(days - 1)), end);
        }

        /// <summary>
        /// O kolik dní se konec období posouvá před dnešek s čerstvými daty. Dnešní den by měl jen zlomek dat.
        /// </summary>
        public const int FreshDataDelayDays = 1;

        /// <summary>
        /// Jak dlouho Search Console uchovává data (měsíce).
        /// </summary>
        public const int RetentionMonths = 16;

        /// <summary>
        /// Zda období začíná dřív, než sahají data v Search Console (<see cref="RetentionMonths"/>), takže jeho
        /// začátek bude bez dat.
        /// </summary>
        public bool StartsBeforeRetention => Start < Today().AddMonths(-RetentionMonths);

        /// <summary>
        /// Vrátí dnešní datum podle pacifického času (časové pásmo dat Search Console).
        /// </summary>
        /// <returns>Dnešní datum.</returns>
        private static DateOnly Today() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, DataTimeZone));

        /// <summary>
        /// Počet dní období (oba krajní dny včetně).
        /// </summary>
        public int DayCount => End.DayNumber - Start.DayNumber + 1;

        /// <summary>
        /// Vrátí stejně dlouhé období, které bezprostředně předchází tomuto.
        /// </summary>
        /// <returns>Předchozí období.</returns>
        public SearchConsoleDateRange PreviousPeriod()
        {
            var end = Start.AddDays(-1);
            return new SearchConsoleDateRange(end.AddDays(-(DayCount - 1)), end);
        }

        /// <summary>
        /// Vrátí stejné období o rok dříve (29. únor se posune na 28. únor).
        /// </summary>
        /// <returns>Období o rok dříve.</returns>
        public SearchConsoleDateRange YearAgo() => new(Start.AddYears(-1), End.AddYears(-1));

        /// <summary>
        /// Omezí počet dní na povolený rozsah.
        /// </summary>
        /// <param name="days">Požadovaný počet dní.</param>
        /// <returns>Počet dní v rozsahu <see cref="GoogleSearchConsoleSettings.MinDays"/>–<see cref="GoogleSearchConsoleSettings.MaxDays"/>.</returns>
        public static int ClampDays(int days)
            => Math.Clamp(days, GoogleSearchConsoleSettings.MinDays, GoogleSearchConsoleSettings.MaxDays);

        /// <summary>
        /// Najde pacifické časové pásmo (IANA i Windows ID); když chybí, použije UTC.
        /// </summary>
        /// <returns>Časové pásmo dat Search Console.</returns>
        private static TimeZoneInfo FindDataTimeZone()
        {
            foreach (var id in new[] { "America/Los_Angeles", "Pacific Standard Time" })
            {
                if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var timeZone))
                {
                    return timeZone;
                }
            }

            return TimeZoneInfo.Utc;
        }
    }
}
