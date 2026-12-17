using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using OrchardCore.Modules;
using OrchardCore.Settings;
using PV.GoogleSearchConsoleModule.Audit.Models;
using PV.GoogleSearchConsoleModule.Audit.Services;

namespace PV.GoogleSearchConsoleModule.Audit
{
    /// <summary>
    /// Plánované spouštění SEO auditu: označí přerušené běhy a podle intervalu v nastavení spustí nový běh.
    /// Samotný audit běží mimo task (<see cref="SeoAuditLauncher"/>), task proto skončí hned.
    /// </summary>
    [BackgroundTask(
        Title = "SEO audit",
        Schedule = "*/15 * * * *",
        Description = "Starts the scheduled SEO audit of the website and marks interrupted audit runs.")]
    public sealed class SeoAuditBackgroundTask : IBackgroundTask
    {
        /// <inheritdoc/>
        public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            var coordinator = serviceProvider.GetRequiredService<SeoAuditCoordinator>();
            if (coordinator.IsRunning)
            {
                return;
            }

            var queries = serviceProvider.GetRequiredService<SeoAuditQueryService>();
            await queries.MarkInterruptedRunsAsync();

            var site = await serviceProvider.GetRequiredService<ISiteService>().GetSiteSettingsAsync();
            var settings = site.GetOrCreate<SeoAuditSettings>();
            if (settings.ScheduleDays <= 0)
            {
                return;
            }

            var lastRun = (await queries.GetRunsAsync(1)).FirstOrDefault();
            var clock = serviceProvider.GetRequiredService<IClock>();
            if (lastRun == null || lastRun.StartedUtc <= clock.UtcNow.AddDays(-settings.ScheduleDays))
            {
                serviceProvider.GetRequiredService<SeoAuditLauncher>().TryStart(SeoAuditTrigger.Scheduled, null);
            }
        }
    }
}
