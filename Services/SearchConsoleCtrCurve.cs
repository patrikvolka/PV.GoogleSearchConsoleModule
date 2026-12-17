namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Orientační očekávané CTR organického výsledku podle průměrné pozice.
    /// </summary>
    /// <remarks>
    /// Hodnoty vychází z veřejných studií CTR (průměr počítačů a mobilů, bez rozlišení značkových dotazů).
    /// Skutečné CTR silně ovlivňují reklamy, featured snippety a další prvky stránky výsledků, proto křivka slouží jen
    /// k nalezení výrazně podprůměrných řádků, ne k přesné předpovědi. Mezi celými pozicemi se hodnota interpoluje lineárně.
    /// </remarks>
    public static class SearchConsoleCtrCurve
    {
        /// <summary>Očekávané CTR pro pozice 1–20 (index 0 = pozice 1).</summary>
        private static readonly double[] _ctrByPosition =
        [
            0.276, 0.158, 0.110, 0.084, 0.063, 0.049, 0.039, 0.033, 0.027, 0.024,
            0.012, 0.011, 0.010, 0.009, 0.008, 0.007, 0.007, 0.006, 0.006, 0.005,
        ];

        /// <summary>Očekávané CTR za 20. pozicí.</summary>
        private const double TailCtr = 0.003;

        /// <summary>
        /// Vrátí očekávané CTR pro průměrnou pozici.
        /// </summary>
        /// <param name="position">Průměrná pozice (1 = první výsledek); hodnoty pod 1 se berou jako 1.</param>
        /// <returns>Očekávané CTR (0–1).</returns>
        public static double GetExpectedCtr(double position)
        {
            if (double.IsNaN(position) || position <= 1)
            {
                return _ctrByPosition[0];
            }

            if (position >= _ctrByPosition.Length)
            {
                return position >= _ctrByPosition.Length + 1 ? TailCtr : Interpolate(_ctrByPosition[^1], TailCtr, position - _ctrByPosition.Length);
            }

            var lower = (int)Math.Floor(position);
            return Interpolate(_ctrByPosition[lower - 1], _ctrByPosition[lower], position - lower);
        }

        /// <summary>
        /// Lineární interpolace mezi dvěma hodnotami.
        /// </summary>
        /// <param name="from">Hodnota na začátku.</param>
        /// <param name="to">Hodnota na konci.</param>
        /// <param name="fraction">Poměr 0–1.</param>
        /// <returns>Interpolovaná hodnota.</returns>
        private static double Interpolate(double from, double to, double fraction) => from + ((to - from) * fraction);
    }
}
