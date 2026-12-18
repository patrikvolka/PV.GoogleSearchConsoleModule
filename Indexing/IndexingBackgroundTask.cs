using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using PV.GoogleSearchConsoleModule.Indexing.Services;

namespace PV.GoogleSearchConsoleModule.Indexing
{
    /// <summary>
    /// Průběžná kontrola indexace: každých 10 minut synchronizuje sledované stránky (nejvýše jednou za hodinu)
    /// a zkontroluje díl denního limitu, takže se kontroly rozloží do celého dne. Jednou denně zkontroluje i sitemapy.
    /// </summary>
    [BackgroundTask(
        Title = "Search Console indexing",
        Schedule = "*/10 * * * *",
        Description = "Inspects published pages with the Google URL Inspection API within the daily quota.")]
    public sealed class IndexingBackgroundTask : IBackgroundTask
    {
        /// <inheritdoc/>
        public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            // Výsledek se jen loguje uvnitř služby a ukládá do stavu; přehled ho ukáže.
            await serviceProvider.GetRequiredService<IndexingInspector>().RunScheduledAsync(cancellationToken);
            await serviceProvider.GetRequiredService<IndexingSitemapService>().RunScheduledAsync(cancellationToken);
        }
    }
}
