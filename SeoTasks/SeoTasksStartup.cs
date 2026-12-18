using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.DisplayManagement.Handlers;
using PV.GoogleSearchConsoleModule.SeoTasks.Indexes;
using PV.GoogleSearchConsoleModule.SeoTasks.Services;

namespace PV.GoogleSearchConsoleModule.SeoTasks
{
    /// <summary>
    /// Registrace feature <c>PV.GoogleSearchConsoleModule.SeoTasks</c>: SEO úkoly a souhrnné SEO skóre ze SEO auditu,
    /// indexace a měření rychlosti, týdenní e-mail se souhrnem a export do CSV.
    /// </summary>
    [Feature(SeoTasksConstants.FeatureId)]
    public sealed class SeoTasksStartup : StartupBase
    {
        /// <inheritdoc/>
        public override void ConfigureServices(IServiceCollection services)
        {
            services.AddDataMigration<SeoTaskMigrations>();
            services.AddIndexProvider<SeoTaskIndexProvider>();

            services.AddSingleton<SeoTaskCoordinator>();
            services.AddScoped<SeoTaskCollector>();
            services.AddScoped<SeoTaskService>();
            services.AddScoped<SeoTaskTexts>();
            services.AddScoped<SeoTaskReportService>();
            services.AddScoped<SeoTaskCsvExporter>();
            services.AddSiteDisplayDriver<SeoTaskSettingsDisplayDriver>();
            services.AddSingleton<IBackgroundTask, SeoTaskBackgroundTask>();

            services.AddNavigationProvider<SeoTasksAdminMenu>();
        }
    }

    /// <summary>
    /// Konstanty feature SEO úkolů.
    /// </summary>
    public static class SeoTasksConstants
    {
        /// <summary>Id feature.</summary>
        public const string FeatureId = "PV.GoogleSearchConsoleModule.SeoTasks";
    }
}
