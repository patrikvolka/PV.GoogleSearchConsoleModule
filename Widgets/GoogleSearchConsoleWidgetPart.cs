using OrchardCore.ContentManagement;

namespace PV.GoogleSearchConsoleModule.Widgets
{
    /// <summary>
    /// Druh dat zobrazovaných widgetem Google Search Console na Admin Dashboardu.
    /// </summary>
    public enum GoogleSearchConsoleWidgetKind
    {
        /// <summary>Souhrnné metriky (kliknutí, zobrazení, CTR, průměrná pozice).</summary>
        Overview = 0,

        /// <summary>Nejčastější vyhledávací dotazy.</summary>
        TopQueries = 1,

        /// <summary>Stránky s nejvíce kliknutími.</summary>
        TopPages = 2,

        /// <summary>Země s nejvíce kliknutími.</summary>
        TopCountries = 3,

        /// <summary>Rozdělení podle zařízení.</summary>
        Devices = 4,

        /// <summary>Rychlost měřených stránek (feature Rychlost stránek, nepotřebuje Search Console).</summary>
        PageSpeed = 5,

        /// <summary>SEO skóre a otevřené úkoly (feature SEO úkoly, nepotřebuje Search Console).</summary>
        SeoTasks = 6,
    }

    /// <summary>
    /// Část typu obsahu <see cref="GoogleSearchConsoleWidgetMigrations.ContentType"/> (stereotyp <c>DashboardWidget</c>):
    /// co widget zobrazuje a za jaké období.
    /// </summary>
    public class GoogleSearchConsoleWidgetPart : ContentPart
    {
        /// <summary>
        /// Druh zobrazovaných dat.
        /// </summary>
        public GoogleSearchConsoleWidgetKind Kind { get; set; } = GoogleSearchConsoleWidgetKind.Overview;

        /// <summary>
        /// Období ve dnech; <c>null</c> = období z nastavení modulu.
        /// </summary>
        public int? Days { get; set; }
    }
}
