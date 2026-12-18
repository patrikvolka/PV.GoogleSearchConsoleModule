using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using PV.GoogleSearchConsoleModule.PageSpeed.Indexes;
using PV.GoogleSearchConsoleModule.PageSpeed.Services;

namespace PV.GoogleSearchConsoleModule.PageSpeed
{
    /// <summary>
    /// Registrace feature <c>PV.GoogleSearchConsoleModule.PageSpeed</c>: měření rychlosti stránek a Core Web Vitals
    /// (PageSpeed Insights API).
    /// </summary>
    [Feature(PageSpeedConstants.FeatureId)]
    public sealed class PageSpeedStartup : StartupBase
    {
        /// <inheritdoc/>
        public override void ConfigureServices(IServiceCollection services)
        {
            services.AddDataMigration<PageSpeedMigrations>();
            services.AddIndexProvider<PageSpeedMeasurementIndexProvider>();

            services.AddSingleton<PageSpeedCoordinator>();
            services.AddSingleton<PageSpeedApiKeyProtector>();
            services.AddScoped<PageSpeedLauncher>();
            services.AddScoped<PageSpeedRunner>();
            services.AddScoped<PageSpeedQueryService>();
            services.AddScoped<PageSpeedTexts>();
            services.AddSingleton<IBackgroundTask, PageSpeedBackgroundTask>();

            services.AddSiteDisplayDriver<PageSpeedSettingsDisplayDriver>();
            services.AddNavigationProvider<PageSpeedAdminMenu>();

            // Jedno měření trvá u Googlu obvykle 10–60 s.
            services.AddHttpClient(PageSpeedClient.HttpClientName, client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(120);
                })
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AutomaticDecompression = DecompressionMethods.All,
                    PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                });
        }
    }

    /// <summary>
    /// Konstanty feature měření rychlosti.
    /// </summary>
    public static class PageSpeedConstants
    {
        /// <summary>Id feature.</summary>
        public const string FeatureId = "PV.GoogleSearchConsoleModule.PageSpeed";
    }
}
