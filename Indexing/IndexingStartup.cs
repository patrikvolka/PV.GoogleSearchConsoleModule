using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using PV.GoogleSearchConsoleModule.Indexing.Indexes;
using PV.GoogleSearchConsoleModule.Indexing.Services;

namespace PV.GoogleSearchConsoleModule.Indexing
{
    /// <summary>
    /// Registrace feature <c>PV.GoogleSearchConsoleModule.Indexing</c>: kontrola indexace stránek (URL Inspection API).
    /// </summary>
    [Feature(IndexingConstants.FeatureId)]
    public sealed class IndexingStartup : StartupBase
    {
        /// <inheritdoc/>
        public override void ConfigureServices(IServiceCollection services)
        {
            services.AddDataMigration<IndexingMigrations>();
            services.AddIndexProvider<IndexingPageIndexProvider>();

            services.AddSingleton<IndexingCoordinator>();
            services.AddScoped<IndexingPageSync>();
            services.AddScoped<IndexingInspector>();
            services.AddScoped<IndexingQueryService>();
            services.AddScoped<IndexingTexts>();
            services.AddScoped<IndexingSitemapService>();
            services.AddSingleton<IBackgroundTask, IndexingBackgroundTask>();

            services.AddSiteDisplayDriver<IndexingSettingsDisplayDriver>();
            services.AddNavigationProvider<IndexingAdminMenu>();

            // Stahování sitemap vlastního webu (porovnání se sledovanými stránkami).
            services.AddHttpClient(IndexingSitemapService.HttpClientName, client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(30);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd(IndexingSitemapService.UserAgent);
                })
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AutomaticDecompression = DecompressionMethods.All,
                    PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                });
        }
    }

    /// <summary>
    /// Konstanty feature kontroly indexace.
    /// </summary>
    public static class IndexingConstants
    {
        /// <summary>Id feature.</summary>
        public const string FeatureId = "PV.GoogleSearchConsoleModule.Indexing";
    }
}
