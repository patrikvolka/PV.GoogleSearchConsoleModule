using PV.GoogleSearchConsoleModule.Models;

namespace PV.GoogleSearchConsoleModule.Widgets
{
    /// <summary>
    /// Závažnost hlášky zobrazené ve widgetu místo dat.
    /// </summary>
    public enum GoogleSearchConsoleWidgetMessageLevel
    {
        /// <summary>Informace.</summary>
        Info,

        /// <summary>Upozornění (např. nenakonfigurovaný modul).</summary>
        Warning,

        /// <summary>Chyba při načítání dat.</summary>
        Danger,
    }

    /// <summary>
    /// Model shape <c>GoogleSearchConsoleWidget</c> (šablona <c>Views/GoogleSearchConsoleWidget.cshtml</c>).
    /// </summary>
    public class GoogleSearchConsoleWidgetViewModel
    {
        /// <summary>Druh zobrazovaných dat.</summary>
        public GoogleSearchConsoleWidgetKind Kind { get; set; }

        /// <summary>Lokalizovaný nadpis widgetu.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Období widgetu ve dnech; <c>null</c> = z nastavení (předává se do odkazu na dashboard).</summary>
        public int? Days { get; set; }

        /// <summary>Data (sdílí cache s dashboardem modulu); <c>null</c>, pokud se zobrazuje hláška.</summary>
        public SearchConsoleDashboardData? Data { get; set; }

        /// <summary>Měřené stránky s posledními výsledky (druh <see cref="GoogleSearchConsoleWidgetKind.PageSpeed"/>).</summary>
        public IReadOnlyList<PageSpeed.Services.PageSpeedOverviewRow>? PageSpeedRows { get; set; }

        /// <summary>Hláška místo dat (chyba, nenakonfigurováno); <c>null</c> = zobrazit data.</summary>
        public string? Message { get; set; }

        /// <summary>Závažnost <see cref="Message"/>.</summary>
        public GoogleSearchConsoleWidgetMessageLevel MessageLevel { get; set; } = GoogleSearchConsoleWidgetMessageLevel.Info;

        /// <summary>Zobrazit u hlášky odkaz do nastavení modulu (uživatel smí nastavení spravovat).</summary>
        public bool ShowSettingsLink { get; set; }
    }

    /// <summary>
    /// Model editoru části <see cref="GoogleSearchConsoleWidgetPart"/> (šablona <c>Views/GoogleSearchConsoleWidgetPart.Edit.cshtml</c>).
    /// </summary>
    public class GoogleSearchConsoleWidgetPartEditViewModel
    {
        /// <summary>Období, která lze ve widgetu vybrat (dny).</summary>
        public static readonly int[] DayOptions = [7, 28, 90, 180, 365];

        /// <summary>Druh zobrazovaných dat.</summary>
        public GoogleSearchConsoleWidgetKind Kind { get; set; }

        /// <summary>Období ve dnech; <c>null</c> = z nastavení modulu.</summary>
        public int? Days { get; set; }

        /// <summary>Zda je zapnutá feature Rychlost stránek (nabídnout druh <see cref="GoogleSearchConsoleWidgetKind.PageSpeed"/>).</summary>
        public bool PageSpeedAvailable { get; set; }
    }
}
