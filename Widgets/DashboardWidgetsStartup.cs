using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.Data.Migration;
using OrchardCore.Modules;

namespace PV.GoogleSearchConsoleModule.Widgets
{
    /// <summary>
    /// Registrace feature <c>PV.GoogleSearchConsoleModule.DashboardWidgets</c>: widget Google Search Console pro Admin Dashboard.
    /// </summary>
    [Feature("PV.GoogleSearchConsoleModule.DashboardWidgets")]
    public sealed class DashboardWidgetsStartup : StartupBase
    {
        /// <inheritdoc/>
        public override void ConfigureServices(IServiceCollection services)
        {
            services.AddContentPart<GoogleSearchConsoleWidgetPart>()
                .UseDisplayDriver<GoogleSearchConsoleWidgetPartDisplayDriver>();

            services.AddDataMigration<GoogleSearchConsoleWidgetMigrations>();
        }
    }
}
