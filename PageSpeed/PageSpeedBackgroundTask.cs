using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.BackgroundTasks;
using PV.GoogleSearchConsoleModule.PageSpeed.Services;

namespace PV.GoogleSearchConsoleModule.PageSpeed
{
    /// <summary>
    /// Automatické měření rychlosti: jednou za hodinu ověří plán z nastavení a v termínu změří všechny stránky.
    /// </summary>
    [BackgroundTask(
        Title = "Search Console page speed",
        Schedule = "25 * * * *",
        Description = "Measures the configured pages with PageSpeed Insights according to the schedule in the settings.")]
    public sealed class PageSpeedBackgroundTask : IBackgroundTask
    {
        /// <inheritdoc/>
        public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            var runner = serviceProvider.GetRequiredService<PageSpeedRunner>();
            if (!await runner.IsDueAsync())
            {
                return;
            }

            var coordinator = serviceProvider.GetRequiredService<PageSpeedCoordinator>();
            if (!coordinator.TryBegin(out var cancellation))
            {
                return;
            }

            try
            {
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token, cancellationToken);
                await runner.RunAsync(linked.Token);
            }
            catch (OperationCanceledException)
            {
                serviceProvider.GetRequiredService<ILogger<PageSpeedBackgroundTask>>().LogInformation("Automatické měření rychlosti bylo zastaveno");
            }
            finally
            {
                coordinator.Complete(cancellation);
            }
        }
    }
}
