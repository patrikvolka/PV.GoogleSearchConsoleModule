using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;
using PV.GoogleSearchConsoleModule.Drivers;

namespace PV.GoogleSearchConsoleModule
{
    /// <summary>
    /// Položky administračního menu: dashboard (Nástroje → Analytika) a nastavení (Nastavení → Integrace).
    /// </summary>
    public class AdminMenu : AdminNavigationProvider
    {
        /// <summary>
        /// Route hodnoty administračního controlleru modulu (dashboard).
        /// </summary>
        private static readonly RouteValueDictionary _routeValues = new()
        {
            {"area", "PV.GoogleSearchConsoleModule"},
            {"controller", "Admin"}
        };

        /// <summary>
        /// Cesta na skupinu nastavení modulu ve stránce Nastavení OrchardCore.
        /// </summary>
        private static readonly RouteValueDictionary _settingsRouteValues = new()
        {
            {"area", "OrchardCore.Settings"},
            {"groupId", GoogleSearchConsoleSettingsDisplayDriver.GroupId}
        };

        /// <summary>
        /// Lokalizace názvů položek menu.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci poskytovatele menu.
        /// </summary>
        /// <param name="localizer">Lokalizace názvů položek menu.</param>
        public AdminMenu(IStringLocalizer<AdminMenu> localizer)
        {
            S = localizer;
        }

        /// <inheritdoc/>
        protected override ValueTask BuildAsync(NavigationBuilder builder)
        {
            // SEO sekce - Dashboard
            builder
                .Add(S["Tools"], tools => tools
                    .Add(S["Analytics"], configuration => configuration
                        .Add(S["Google Search Console"], "1", settings => settings
                            .Add(S["Dashboard"], "1", entry => entry
                                .Action("Index", "Admin", _routeValues)
                                .Permission(Permissions.ViewGoogleSearchConsole)
                                .LocalNav()
                            )
                            .Add(S["Opportunities"], "2", entry => entry
                                .Action("Opportunities", "Admin", _routeValues)
                                .Permission(Permissions.ViewGoogleSearchConsole)
                                .LocalNav()
                            )
                            .Add(S["Comparison"], "3", entry => entry
                                .Action("Comparison", "Admin", _routeValues)
                                .Permission(Permissions.ViewGoogleSearchConsole)
                                .LocalNav()
                            )
                            .Add(S["Cannibalization"], "4", entry => entry
                                .Action("Cannibalization", "Admin", _routeValues)
                                .Permission(Permissions.ViewGoogleSearchConsole)
                                .LocalNav()
                            ),
                        priority: 5)
                    )
                );

            // Settings sekce
            builder
                .Add(S["Settings"], configuration => configuration
                    .Add(S["Integrations"], S["Integrations"].PrefixPosition(), settings => settings
                        .Add(S["Google Search Console"], "3", entry => entry
                            .AddClass("google-search-console-settings")
                            .Id("googleSearchConsoleSettings")
                            .Action("Index", "Admin", _settingsRouteValues)
                            .Permission(Permissions.ManageGoogleSearchConsole)
                            .LocalNav()
                        ),
                    priority: 1)
                );

            return ValueTask.CompletedTask;
        }
    }
}
