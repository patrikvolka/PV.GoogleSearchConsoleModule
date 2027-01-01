using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;

namespace PV.GoogleSearchConsoleModule
{
    /// <summary>
    /// Registrace statických prostředků modulu (wwwroot) pro Resource Manager.
    /// Soubory z wwwroot modulu jsou dostupné pod <c>~/PV.GoogleSearchConsoleModule/...</c>.
    /// </summary>
    /// <remarks>
    /// Chart.js má pevnou verzi a lokální kopii (<c>wwwroot/lib/chart.js</c>, stejná jako v PV.GoogleAnalyticsModule).
    /// CDN s kontrolou integrity (SRI) se použije jen při zapnutém „Use CDN“ v nastavení OrchardCore. Při přechodu
    /// na novou verzi Chart.js je potřeba vyměnit lokální soubor, URL i hash.
    /// </remarks>
    public sealed class ResourceManagementOptionsConfiguration : IConfigureOptions<ResourceManagementOptions>
    {
        /// <summary>Název prostředku knihovny Chart.js.</summary>
        public const string ChartJsResourceName = "PV.GoogleSearchConsoleModule.ChartJs";

        /// <summary>Název prostředku skriptu dashboardu (graf, závisí na Chart.js).</summary>
        public const string DashboardResourceName = "PV.GoogleSearchConsoleModule.Dashboard";

        /// <summary>Název prostředku skriptu stránky nastavení (test připojení).</summary>
        public const string SettingsResourceName = "PV.GoogleSearchConsoleModule.Settings";

        /// <summary>Název prostředku skriptu, který překládá názvy zemí do jazyka administrace.</summary>
        public const string RegionNamesResourceName = "PV.GoogleSearchConsoleModule.RegionNames";

        /// <summary>Název prostředku skriptu panelu v editoru obsahu (načtení dat, až je panel vidět).</summary>
        public const string ContentPanelResourceName = "PV.GoogleSearchConsoleModule.ContentPanel";

        /// <summary>Název prostředku skriptu přehledu SEO auditu (průběh běžícího auditu).</summary>
        public const string AuditResourceName = "PV.GoogleSearchConsoleModule.Audit";

        /// <summary>Název prostředku skriptu přehledu rychlosti stránek (průběh běžícího měření).</summary>
        public const string PageSpeedResourceName = "PV.GoogleSearchConsoleModule.PageSpeed";

        /// <summary>Název skriptu grafů rychlosti stránek (detail a srovnání stránek).</summary>
        public const string PageSpeedChartsResourceName = "PV.GoogleSearchConsoleModule.PageSpeedCharts";

        /// <summary>Název prostředku stylů modulu.</summary>
        public const string StylesResourceName = "PV.GoogleSearchConsoleModule.Styles";

        /// <summary>Verze Chart.js (lokální kopie i CDN).</summary>
        private const string ChartJsVersion = "4.4.7";

        /// <summary>Verze vlastních prostředků modulu (= verze OrchardCore).</summary>
        private const string ModuleVersion = "3.0.2";

        private static readonly ResourceManifest _manifest;

        /// <summary>
        /// Sestaví manifest prostředků modulu.
        /// </summary>
        static ResourceManagementOptionsConfiguration()
        {
            _manifest = new ResourceManifest();

            _manifest
                .DefineScript(ChartJsResourceName)
                .SetUrl("~/PV.GoogleSearchConsoleModule/lib/chart.js/chart.umd.min.js")
                .SetCdn($"https://cdn.jsdelivr.net/npm/chart.js@{ChartJsVersion}/dist/chart.umd.min.js")
                .SetCdnIntegrity("sha384-vsrfeLOOY6KuIYKDlmVH5UiBmgIdB1oEf7p01YgWHuqmOHfZr374+odEv96n9tNC")
                .SetVersion(ChartJsVersion);

            _manifest
                .DefineScript(DashboardResourceName)
                .SetUrl("~/PV.GoogleSearchConsoleModule/js/dashboard.js")
                .SetDependencies(ChartJsResourceName)
                .SetVersion(ModuleVersion);

            _manifest
                .DefineScript(SettingsResourceName)
                .SetUrl("~/PV.GoogleSearchConsoleModule/js/settings.js")
                .SetVersion(ModuleVersion);

            _manifest
                .DefineScript(RegionNamesResourceName)
                .SetUrl("~/PV.GoogleSearchConsoleModule/js/region-names.js")
                .SetVersion(ModuleVersion);

            _manifest
                .DefineScript(ContentPanelResourceName)
                .SetUrl("~/PV.GoogleSearchConsoleModule/js/content-panel.js")
                .SetVersion(ModuleVersion);

            _manifest
                .DefineScript(AuditResourceName)
                .SetUrl("~/PV.GoogleSearchConsoleModule/js/audit.js")
                .SetVersion(ModuleVersion);

            _manifest
                .DefineScript(PageSpeedResourceName)
                .SetUrl("~/PV.GoogleSearchConsoleModule/js/pagespeed.js")
                .SetVersion(ModuleVersion);

            _manifest
                .DefineScript(PageSpeedChartsResourceName)
                .SetUrl("~/PV.GoogleSearchConsoleModule/js/pagespeed-charts.js")
                .SetDependencies(ChartJsResourceName)
                .SetVersion(ModuleVersion);

            _manifest
                .DefineStyle(StylesResourceName)
                .SetUrl("~/PV.GoogleSearchConsoleModule/css/search-console.css")
                .SetVersion(ModuleVersion);
        }

        /// <inheritdoc/>
        public void Configure(ResourceManagementOptions options)
        {
            options.ResourceManifests.Add(_manifest);
        }
    }
}
