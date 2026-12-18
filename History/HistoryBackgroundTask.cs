using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using PV.GoogleSearchConsoleModule.History.Services;

namespace PV.GoogleSearchConsoleModule.History
{
    /// <summary>
    /// Synchronizace historie metrik na pozadí: jednou za hodinu ověří, zda od posledního pokusu uplynulo
    /// <see cref="SearchConsoleHistoryService.SyncInterval"/> (nebo se změnila property), a pokud ano, doplní nové dny.
    /// </summary>
    [BackgroundTask(
        Title = "Search Console metrics history",
        Schedule = "20 * * * *",
        Description = "Stores the daily search metrics of the website from Google Search Console permanently.")]
    public sealed class HistoryBackgroundTask : IBackgroundTask
    {
        /// <inheritdoc/>
        public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            var service = serviceProvider.GetRequiredService<SearchConsoleHistoryService>();
            if (await service.IsDueAsync())
            {
                // Když synchronizace právě běží ručně, úloha nečeká.
                await service.SyncAsync(TimeSpan.Zero);
            }
        }
    }
}
