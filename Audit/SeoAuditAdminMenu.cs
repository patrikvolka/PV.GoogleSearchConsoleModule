using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace PV.GoogleSearchConsoleModule.Audit
{
    /// <summary>
    /// Položka menu SEO auditu (Nástroje → Analytika → Google Search Console → SEO audit).
    /// </summary>
    /// <remarks>
    /// Používá lokalizaci <see cref="AdminMenu"/>, aby se nadřazené položky („Nástroje“, „Analytika“…) sloučily
    /// s položkami hlavní feature, a ne vytvořily druhé menu s anglickými názvy.
    /// </remarks>
    public sealed class SeoAuditAdminMenu : AdminNavigationProvider
    {
        /// <summary>Route hodnoty controlleru auditu.</summary>
        private static readonly RouteValueDictionary _routeValues = new()
        {
            { "area", "PV.GoogleSearchConsoleModule" },
            { "controller", "Audit" },
        };

        /// <summary>
        /// Lokalizace názvů položek menu (kontext <see cref="AdminMenu"/>).
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci poskytovatele menu.
        /// </summary>
        /// <param name="localizer">Lokalizace názvů položek menu hlavní feature.</param>
        public SeoAuditAdminMenu(IStringLocalizer<AdminMenu> localizer)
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
                            .Add(S["SEO audit"], "5", entry => entry
                                .Action("Index", "Audit", _routeValues)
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
