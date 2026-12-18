using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace PV.GoogleSearchConsoleModule.SeoTasks
{
    /// <summary>
    /// Položka menu SEO úkolů (Nástroje → Analytika → Google Search Console → SEO úkoly).
    /// </summary>
    /// <remarks>
    /// Používá lokalizaci <see cref="AdminMenu"/>, aby se nadřazené položky sloučily s položkami hlavní feature.
    /// </remarks>
    public sealed class SeoTasksAdminMenu : AdminNavigationProvider
    {
        /// <summary>Route hodnoty controlleru SEO úkolů.</summary>
        private static readonly RouteValueDictionary _routeValues = new()
        {
            { "area", "PV.GoogleSearchConsoleModule" },
            { "controller", "SeoTasks" },
        };

        /// <summary>
        /// Lokalizace názvů položek menu (kontext <see cref="AdminMenu"/>).
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci poskytovatele menu.
        /// </summary>
        /// <param name="localizer">Lokalizace názvů položek menu hlavní feature.</param>
        public SeoTasksAdminMenu(IStringLocalizer<AdminMenu> localizer)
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
                            .Add(S["SEO tasks"], "8", entry => entry
                                .Action("Index", "SeoTasks", _routeValues)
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
