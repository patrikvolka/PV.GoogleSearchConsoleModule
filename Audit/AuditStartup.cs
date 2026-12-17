using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using PV.GoogleSearchConsoleModule.Audit.Indexes;
using PV.GoogleSearchConsoleModule.Audit.Services;

namespace PV.GoogleSearchConsoleModule.Audit
{
    /// <summary>
    /// Registrace feature <c>PV.GoogleSearchConsoleModule.Audit</c>: SEO audit webu (procházení vlastního webu).
    /// </summary>
    [Feature(AuditConstants.FeatureId)]
    public sealed class AuditStartup : StartupBase
    {
        /// <inheritdoc/>
        public override void ConfigureServices(IServiceCollection services)
        {
            services.AddDataMigration<SeoAuditMigrations>();
            services.AddIndexProvider<SeoAuditRunIndexProvider>();
            services.AddIndexProvider<SeoAuditPageIndexProvider>();

            services.AddSingleton<SeoAuditCoordinator>();
            services.AddScoped<SeoAuditLauncher>();
            services.AddScoped<SeoAuditRunner>();
            services.AddScoped<SeoAuditQueryService>();
            services.AddScoped<SeoAuditAnalysisService>();
            services.AddScoped<SeoAuditRuleTexts>();
            services.AddScoped<SeoAuditContentLocator>();
            services.AddScoped<SeoAuditCsvExporter>();
            services.AddSingleton<IBackgroundTask, SeoAuditBackgroundTask>();

            services.AddSiteDisplayDriver<SeoAuditSettingsDisplayDriver>();
            services.AddNavigationProvider<SeoAuditAdminMenu>();

            // Přesměrování sleduje crawler sám (řetězce přesměrování), proto bez automatického přesměrování.
            services.AddHttpClient(SeoAuditRunner.HttpClientName, client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(30);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd(SeoAuditCrawler.UserAgent);
                })
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AllowAutoRedirect = false,
                    AutomaticDecompression = DecompressionMethods.All,
                    PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                });
        }
    }

    /// <summary>
    /// Konstanty feature SEO auditu.
    /// </summary>
    public static class AuditConstants
    {
        /// <summary>Id feature.</summary>
        public const string FeatureId = "PV.GoogleSearchConsoleModule.Audit";
    }
}
