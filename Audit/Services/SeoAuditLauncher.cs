using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using PV.GoogleSearchConsoleModule.Audit.Models;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Spustí SEO audit na pozadí ve vlastním scope tenantu.
    /// </summary>
    /// <remarks>
    /// Audit trvá minuty, proto neběží v požadavku ani přímo v background tasku: OrchardCore spouští background tasky
    /// tenantů postupně a dlouhý task by zdržel všechny ostatní.
    /// </remarks>
    public sealed class SeoAuditLauncher
    {
        private readonly SeoAuditCoordinator _coordinator;
        private readonly IShellHost _shellHost;
        private readonly ShellSettings _shellSettings;
        private readonly IHostApplicationLifetime _applicationLifetime;
        private readonly ILogger<SeoAuditLauncher> _logger;

        /// <summary>
        /// Vytvoří instanci služby.
        /// </summary>
        /// <param name="coordinator">Hlídání jediného běhu v tenantu.</param>
        /// <param name="shellHost">Hostitel tenantů (nový scope pro běh).</param>
        /// <param name="shellSettings">Nastavení aktuálního tenantu.</param>
        /// <param name="applicationLifetime">Vypínání aplikace (zrušení běhu).</param>
        /// <param name="logger">Logger.</param>
        public SeoAuditLauncher(
            SeoAuditCoordinator coordinator,
            IShellHost shellHost,
            ShellSettings shellSettings,
            IHostApplicationLifetime applicationLifetime,
            ILogger<SeoAuditLauncher> logger)
        {
            _coordinator = coordinator;
            _shellHost = shellHost;
            _shellSettings = shellSettings;
            _applicationLifetime = applicationLifetime;
            _logger = logger;
        }

        /// <summary>
        /// Spustí audit, pokud žádný neběží.
        /// </summary>
        /// <param name="trigger">Co běh spouští.</param>
        /// <param name="startedBy">Uživatel (u ručního spuštění).</param>
        /// <returns><c>false</c>, když už audit běží.</returns>
        public bool TryStart(SeoAuditTrigger trigger, string? startedBy)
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
                            var runner = shellScope.ServiceProvider.GetRequiredService<SeoAuditRunner>();
                            await runner.RunAsync(trigger, startedBy, cancellation.Token, stopping);
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "SEO audit se nepodařilo provést");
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
