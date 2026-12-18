using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;

namespace PV.GoogleSearchConsoleModule.PageSpeed.Services
{
    /// <summary>
    /// Spustí ruční měření na pozadí ve vlastním scope tenantu (jedno volání API trvá desítky sekund, request
    /// administrace na něj nečeká).
    /// </summary>
    public sealed class PageSpeedLauncher
    {
        private readonly PageSpeedCoordinator _coordinator;
        private readonly IShellHost _shellHost;
        private readonly ShellSettings _shellSettings;
        private readonly IHostApplicationLifetime _applicationLifetime;
        private readonly ILogger<PageSpeedLauncher> _logger;

        /// <summary>
        /// Vytvoří instanci.
        /// </summary>
        /// <param name="coordinator">Zámek a průběh měření.</param>
        /// <param name="shellHost">Hostitel tenantů (nový scope).</param>
        /// <param name="shellSettings">Aktuální tenant.</param>
        /// <param name="applicationLifetime">Ukončení aplikace.</param>
        /// <param name="logger">Logger.</param>
        public PageSpeedLauncher(
            PageSpeedCoordinator coordinator,
            IShellHost shellHost,
            ShellSettings shellSettings,
            IHostApplicationLifetime applicationLifetime,
            ILogger<PageSpeedLauncher> logger)
        {
            _coordinator = coordinator;
            _shellHost = shellHost;
            _shellSettings = shellSettings;
            _applicationLifetime = applicationLifetime;
            _logger = logger;
        }

        /// <summary>
        /// Spustí měření, pokud žádné neběží.
        /// </summary>
        /// <returns><c>false</c>, když už měření běží.</returns>
        public bool TryStart()
        {
            if (!_coordinator.TryBegin(out var cancellation))
            {
                return false;
            }

            var stopping = _applicationLifetime.ApplicationStopping;

            // Bez toku kontextu: běh nesmí převzít scope ani HttpContext požadavku, který ho spustil.
            using (ExecutionContext.SuppressFlow())
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var scope = await _shellHost.GetScopeAsync(_shellSettings);
                        await scope.UsingAsync(async shellScope =>
                        {
                            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token, stopping);
                            await shellScope.ServiceProvider.GetRequiredService<PageSpeedRunner>().RunAsync(linked.Token);
                        });
                    }
                    catch (OperationCanceledException)
                    {
                        _logger.LogInformation("Měření rychlosti stránek bylo zastaveno");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Měření rychlosti stránek se nepodařilo provést");
                    }
                    finally
                    {
                        _coordinator.Complete(cancellation);
                    }
                });
            }

            return true;
        }
    }
}
