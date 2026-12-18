namespace PV.GoogleSearchConsoleModule.PageSpeed.Services
{
    /// <summary>
    /// Průběh běžícího měření.
    /// </summary>
    /// <param name="Done">Hotová měření.</param>
    /// <param name="Total">Všechna měření běhu (stránky × zařízení).</param>
    /// <param name="CurrentUrl">Právě měřená adresa, nebo <c>null</c>.</param>
    /// <param name="CancelRequested">Zda uživatel požádal o zastavení.</param>
    public sealed record PageSpeedLiveStatus(int Done, int Total, string? CurrentUrl, bool CancelRequested);

    /// <summary>
    /// Zámek „běží jen jedno měření“ a živý průběh (singleton tenantu, jen v paměti procesu).
    /// </summary>
    public sealed class PageSpeedCoordinator
    {
        private readonly object _lock = new();
        private CancellationTokenSource? _cancellation;
        private PageSpeedLiveStatus? _status;

        /// <summary>Zda právě běží měření.</summary>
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

        /// <summary>Průběh běžícího měření, nebo <c>null</c>.</summary>
        public PageSpeedLiveStatus? Status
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
        /// Zabere zámek pro nové měření.
        /// </summary>
        /// <param name="cancellation">Zrušení měření (uvolní <see cref="Complete"/>).</param>
        /// <returns><c>false</c>, když už měření běží.</returns>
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
                _status = new PageSpeedLiveStatus(0, 0, null, false);
                return true;
            }
        }

        /// <summary>
        /// Zapíše průběh.
        /// </summary>
        /// <param name="done">Hotová měření.</param>
        /// <param name="total">Všechna měření.</param>
        /// <param name="currentUrl">Právě měřená adresa.</param>
        public void Report(int done, int total, string? currentUrl)
        {
            lock (_lock)
            {
                if (_status != null)
                {
                    _status = _status with { Done = done, Total = total, CurrentUrl = currentUrl };
                }
            }
        }

        /// <summary>
        /// Požádá běžící měření o zastavení.
        /// </summary>
        /// <returns><c>false</c>, když žádné neběží.</returns>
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
        /// Uvolní zámek po skončení měření.
        /// </summary>
        /// <param name="cancellation">Zrušení z <see cref="TryBegin"/>.</param>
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
