using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace PV.GoogleSearchConsoleModule.History
{
    /// <summary>
    /// Položka menu historie metrik (Nástroje → Analytika → Google Search Console → Historie).
    /// </summary>
    /// <remarks>
    /// Používá lokalizaci <see cref="AdminMenu"/>, aby se nadřazené položky sloučily s položkami hlavní feature.
    /// </remarks>
    public sealed class HistoryAdminMenu : AdminNavigationProvider
    {
        /// <summary>Route hodnoty controlleru historie metrik.</summary>
        private static readonly RouteValueDictionary _routeValues = new()
        {
            { "area", "PV.GoogleSearchConsoleModule" },
            { "controller", "History" },
        };

        /// <summary>
        /// Lokalizace názvů položek menu (kontext <see cref="AdminMenu"/>).
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci poskytovatele menu.
        /// </summary>
        /// <param name="localizer">Lokalizace názvů položek menu hlavní feature.</param>
        public HistoryAdminMenu(IStringLocalizer<AdminMenu> localizer)
        {
            S = localizer;
        }

        /// <inheritdoc/>
        protected override ValueTask BuildAsync(NavigationBuilder builder)
        {
            builder
                .Add(S["Tools"], tools => tools
                    .Add(S["Analytics"], analytics => analytics
                        .Add(S["Google Search Console"], "1", gsc => gsc
                            .Add(S["History"], "4.5", entry => entry
                                .Action("Index", "History", _routeValues)
                                .Permission(Permissions.ViewGoogleSearchConsole)
                                .LocalNav()
                            ),
                        priority: 5)
                    )
                );

            return ValueTask.CompletedTask;
        }
    }
}
