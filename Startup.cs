using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.ResourceManagement;
using OrchardCore.Security.Permissions;
using PV.GoogleSearchConsoleModule.Drivers;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule
{
    /// <summary>
    /// Registrace služeb hlavní feature modulu (dashboard v administraci a nastavení).
    /// </summary>
    public class Startup : StartupBase
    {
        /// <inheritdoc/>
        public override void ConfigureServices(IServiceCollection services)
        {
            // Základní služby Google Search Console
            services.AddScoped<IGoogleSearchConsoleService, GoogleSearchConsoleService>();
            services.AddScoped<ISearchConsoleAnalysisService, SearchConsoleAnalysisService>();
            services.AddScoped<IGoogleSearchConsoleSettingsService, GoogleSearchConsoleSettingsService>();
            services.AddSingleton<IGoogleSearchConsoleKeyProtector, GoogleSearchConsoleKeyProtector>();
            services.AddSingleton<IGoogleSearchConsoleClientProvider, GoogleSearchConsoleClientProvider>();
            services.AddSingleton<IGoogleSearchConsoleCache, GoogleSearchConsoleCache>();
            services.AddScoped<IGoogleSearchConsoleErrorLocalizer, GoogleSearchConsoleErrorLocalizer>();
            services.AddScoped<SearchConsoleDisplayNames>();
            services.AddScoped<GoogleSearchConsoleSettingsValidator>();

            // Nastavení na stránce Nastavení OrchardCore (Nastavení → Integrace → Google Search Console)
            services.AddSiteDisplayDriver<GoogleSearchConsoleSettingsDisplayDriver>();

            // Skripty a styly (Chart.js s pevnou verzí, dashboard, nastavení) přes Resource Manager
            services.AddTransient<IConfigureOptions<ResourceManagementOptions>, ResourceManagementOptionsConfiguration>();

            // Admin Menu a Permissions
            services.AddNavigationProvider<AdminMenu>();
            services.AddPermissionProvider<Permissions>();
        }
    }
}
