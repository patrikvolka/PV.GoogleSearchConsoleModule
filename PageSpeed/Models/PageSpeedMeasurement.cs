namespace PV.GoogleSearchConsoleModule.PageSpeed.Models
{
    /// <summary>
    /// Zařízení, pro které PageSpeed Insights měří (parametr <c>strategy</c>).
    /// </summary>
    public enum PageSpeedStrategy
    {
        /// <summary>Mobil (emulovaný telefon, zpomalená síť a procesor).</summary>
        Mobile,

        /// <summary>Počítač.</summary>
        Desktop,
    }

    /// <summary>
    /// Jedno měření jedné stránky pro jedno zařízení (dokument YesSql).
    /// </summary>
    public class PageSpeedMeasurement
    {
        /// <summary>Id dokumentu (nutné, aby YesSql dokument po uložení znovu nevložil).</summary>
        public long Id { get; set; }

        /// <summary>Měřená adresa (absolutní).</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Název stránky z nastavení, nebo <c>null</c>.</summary>
        public string? Label { get; set; }

        /// <summary>Zařízení.</summary>
        public PageSpeedStrategy Strategy { get; set; }

        /// <summary>Kdy měření proběhlo (UTC).</summary>
        public DateTime MeasuredUtc { get; set; }

        /// <summary>Druh chyby (název <see cref="Services.PageSpeedErrorKind"/>), nebo <c>null</c> u úspěšného měření.</summary>
        public string? Error { get; set; }

        /// <summary>Podrobnost chyby od Googlu (anglicky, např. kód chyby Lighthouse), nebo <c>null</c>.</summary>
        public string? ErrorDetail { get; set; }

        /// <summary>Adresa, na které měření skončilo (po přesměrování).</summary>
        public string? FinalUrl { get; set; }

        /// <summary>Verze Lighthouse.</summary>
        public string? LighthouseVersion { get; set; }

        /// <summary>Skóre výkonu 0–100.</summary>
        public int? PerformanceScore { get; set; }

        /// <summary>Skóre přístupnosti 0–100.</summary>
        public int? AccessibilityScore { get; set; }

        /// <summary>Skóre osvědčených postupů 0–100.</summary>
        public int? BestPracticesScore { get; set; }

        /// <summary>Skóre SEO 0–100.</summary>
        public int? SeoScore { get; set; }

        /// <summary>Largest Contentful Paint v laboratoři (ms).</summary>
        public double? LcpMs { get; set; }

        /// <summary>Cumulative Layout Shift v laboratoři.</summary>
        public double? Cls { get; set; }

        /// <summary>Total Blocking Time v laboratoři (ms), laboratorní náhrada INP.</summary>
        public double? TbtMs { get; set; }

        /// <summary>First Contentful Paint v laboratoři (ms).</summary>
        public double? FcpMs { get; set; }

        /// <summary>Speed Index v laboratoři (ms).</summary>
        public double? SpeedIndexMs { get; set; }

        /// <summary>Data skutečných návštěvníků stránky za 28 dní (CrUX), nebo <c>null</c>, když jich Google nemá dost.</summary>
        public PageSpeedFieldData? PageField { get; set; }

        /// <summary>Data skutečných návštěvníků celého webu (origin) za 28 dní, nebo <c>null</c>.</summary>
        public PageSpeedFieldData? OriginField { get; set; }

        /// <summary>Příležitosti ke zrychlení seřazené podle úspory (nejvýše <see cref="Services.PageSpeedClient.MaxOpportunities"/>).</summary>
        public List<PageSpeedOpportunity> Opportunities { get; set; } = [];
    }

    /// <summary>
    /// Data skutečných návštěvníků (Chrome UX Report) za posledních 28 dní: 75. percentil a hodnocení metrik.
    /// </summary>
    public class PageSpeedFieldData
    {
        /// <summary>Celkové hodnocení Core Web Vitals: <c>FAST</c>, <c>AVERAGE</c>, <c>SLOW</c>.</summary>
        public string? OverallCategory { get; set; }

        /// <summary>Largest Contentful Paint.</summary>
        public PageSpeedFieldMetric? Lcp { get; set; }

        /// <summary>Interaction to Next Paint.</summary>
        public PageSpeedFieldMetric? Inp { get; set; }

        /// <summary>Cumulative Layout Shift (hodnota je skutečné CLS, ne ×100 jako v API).</summary>
        public PageSpeedFieldMetric? Cls { get; set; }

        /// <summary>First Contentful Paint.</summary>
        public PageSpeedFieldMetric? Fcp { get; set; }

        /// <summary>Time to First Byte.</summary>
        public PageSpeedFieldMetric? Ttfb { get; set; }
    }

    /// <summary>
    /// Jedna metrika skutečných návštěvníků.
    /// </summary>
    public class PageSpeedFieldMetric
    {
        /// <summary>75. percentil (ms, u CLS bez jednotky).</summary>
        public double Percentile { get; set; }

        /// <summary>Hodnocení podle Googlu: <c>FAST</c> (dobré), <c>AVERAGE</c> (potřebuje zlepšit), <c>SLOW</c> (špatné).</summary>
        public string? Category { get; set; }
    }

    /// <summary>
    /// Příležitost ke zrychlení z auditu Lighthouse (např. „Zmenšete nevyužitý JavaScript“).
    /// </summary>
    public class PageSpeedOpportunity
    {
        /// <summary>Id auditu Lighthouse.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Název auditu v jazyce měření.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Zobrazená hodnota (např. „Potenciální úspora 120 KiB“), nebo <c>null</c>.</summary>
        public string? DisplayValue { get; set; }

        /// <summary>Odhadovaná úspora času načtení (ms).</summary>
        public double SavingsMs { get; set; }
    }
}
