using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using PV.GoogleSearchConsoleModule.History.Indexes;
using PV.GoogleSearchConsoleModule.History.Services;

namespace PV.GoogleSearchConsoleModule.History
{
    /// <summary>
    /// Registrace feature <c>PV.GoogleSearchConsoleModule.History</c>: denní metriky webu ukládané natrvalo
    /// (historie delší než 16 měsíců, které uchovává Search Console).
    /// </summary>
    [Feature(HistoryConstants.FeatureId)]
    public sealed class HistoryStartup : StartupBase
    {
        /// <inheritdoc/>
        public override void ConfigureServices(IServiceCollection services)
        {
            services.AddDataMigration<HistoryMigrations>();
            services.AddIndexProvider<SearchConsoleDailyMetricIndexProvider>();
            services.AddIndexProvider<SearchConsoleMonthlySnapshotIndexProvider>();

            services.AddSingleton<SearchConsoleHistoryCoordinator>();
            services.AddScoped<SearchConsoleHistoryService>();
            services.AddSingleton<IBackgroundTask, HistoryBackgroundTask>();

            services.AddNavigationProvider<HistoryAdminMenu>();
        }
    }

    /// <summary>
    /// Konstanty feature historie metrik.
    /// </summary>
    public static class HistoryConstants
    {
        /// <summary>Id feature.</summary>
        public const string FeatureId = "PV.GoogleSearchConsoleModule.History";
    }
}
