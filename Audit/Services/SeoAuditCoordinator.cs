namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Stav právě běžícího auditu pro administraci.
    /// </summary>
    /// <param name="RunId">Identifikátor běhu (prázdný, dokud se běh nezaložil).</param>
    /// <param name="Processed">Zpracované adresy.</param>
    /// <param name="Queued">Adresy ve frontě.</param>
    /// <param name="CurrentUrl">Naposledy zpracovaná adresa.</param>
    /// <param name="CancelRequested">Zda uživatel požádal o zrušení.</param>
    public sealed record SeoAuditLiveStatus(string RunId, int Processed, int Queued, string? CurrentUrl, bool CancelRequested);

    /// <summary>
    /// Hlídá, aby v tenantu běžel nejvýše jeden audit, drží jeho průběh a umožňuje ho zrušit (singleton tenantu).
    /// </summary>
    /// <remarks>
    /// Stav je jen v paměti procesu: na více serverech každý server ví jen o svém běhu.
    /// </remarks>
    public sealed class SeoAuditCoordinator
    {
        private readonly object _lock = new();
        private CancellationTokenSource? _cancellation;
        private SeoAuditLiveStatus? _status;

        /// <summary>Zda právě běží audit.</summary>
        public bool IsRunning
        {
            get
            {
                lock (_lock)
                {
                    return _cancellation != null;
                }
            }
        }

        /// <summary>Průběh běžícího auditu; <c>null</c>, když žádný neběží.</summary>
        public SeoAuditLiveStatus? Status
        {
            get
            {
                lock (_lock)
                {
                    return _status;
                }
            }
        }

        /// <summary>
        /// Zabere slot pro nový běh.
        /// </summary>
        /// <param name="cancellation">Zdroj zrušení běhu (volající ho po skončení předá do <see cref="Complete"/>).</param>
        /// <returns><c>false</c>, když už jiný audit běží.</returns>
        public bool TryBegin(out CancellationTokenSource cancellation)
        {
            lock (_lock)
            {
                if (_cancellation != null)
                {
                    cancellation = null!;
                    return false;
                }

                _cancellation = cancellation = new CancellationTokenSource();
                _status = new SeoAuditLiveStatus(string.Empty, 0, 0, null, false);
                return true;
            }
        }

        /// <summary>
        /// Zapíše průběh.
        /// </summary>
        /// <param name="runId">Identifikátor běhu.</param>
        /// <param name="processed">Zpracované adresy.</param>
        /// <param name="queued">Adresy ve frontě.</param>
        /// <param name="currentUrl">Naposledy zpracovaná adresa.</param>
        public void Report(string runId, int processed, int queued, string? currentUrl)
        {
            lock (_lock)
            {
                if (_status != null)
                {
                    _status = _status with { RunId = runId, Processed = processed, Queued = queued, CurrentUrl = currentUrl };
                }
            }
        }

        /// <summary>
        /// Požádá o zrušení běžícího auditu. Crawler skončí po dokončení aktuálního požadavku.
        /// </summary>
        /// <returns><c>false</c>, když žádný audit neběží.</returns>
        public bool Cancel()
        {
            lock (_lock)
            {
                if (_cancellation == null || _status == null)
                {
                    return false;
                }

                _status = _status with { CancelRequested = true };
                _cancellation.Cancel();
                return true;
            }
        }

        /// <summary>
        /// Uvolní slot po skončení běhu.
        /// </summary>
        /// <param name="cancellation">Zdroj zrušení z <see cref="TryBegin"/>.</param>
        public void Complete(CancellationTokenSource cancellation)
        {
            lock (_lock)
            {
                if (ReferenceEquals(_cancellation, cancellation))
                {
                    _cancellation = null;
                    _status = null;
                }
            }

            cancellation.Dispose();
        }
    }
}
