using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using PV.GoogleSearchConsoleModule.SeoTasks.Services;

namespace PV.GoogleSearchConsoleModule.SeoTasks
{
    /// <summary>
    /// Přepočet SEO úkolů na pozadí: jednou za hodinu ověří, zda od posledního přepočtu uplynulo
    /// <see cref="SeoTaskService.RefreshInterval"/>, a pokud ano, úkoly přepočítá. Když je čas na týdenní e-mail,
    /// úkoly nejdřív přepočítá a pak souhrn odešle.
    /// </summary>
    [BackgroundTask(
        Title = "Search Console SEO tasks",
        Schedule = "45 * * * *",
        Description = "Recalculates the SEO tasks and the SEO score from the SEO audit, indexing and page speed and sends the weekly summary e-mail.")]
    public sealed class SeoTaskBackgroundTask : IBackgroundTask
    {
        /// <inheritdoc/>
        public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            var service = serviceProvider.GetRequiredService<SeoTaskService>();
            var report = serviceProvider.GetRequiredService<SeoTaskReportService>();
            var reportDue = await report.IsDueAsync();
            if (reportDue || await service.IsDueAsync())
            {
                // Když přepočet právě běží ručně, úloha nečeká; e-mail se pak zkusí za hodinu.
                if (await service.RefreshAsync(TimeSpan.Zero) == null)
                {
                    return;
                }
            }

            if (reportDue)
            {
                await report.SendAsync(TimeSpan.Zero);
            }
        }
    }
}
