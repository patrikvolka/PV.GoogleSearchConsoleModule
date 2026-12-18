namespace PV.GoogleSearchConsoleModule.Indexing.Services
{
    /// <summary>
    /// Zámek kontroly indexace v tenantu (singleton): úloha na pozadí a ruční akce z administrace se střídají, aby
    /// se nepřekrývalo čerpání kvóty ani zápis stavu.
    /// </summary>
    /// <remarks>Zámek je jen v paměti procesu; na více serverech se kontroly mohou překrývat.</remarks>
    public sealed class IndexingCoordinator : IDisposable
    {
        private readonly SemaphoreSlim _lock = new(1, 1);

        /// <summary>Zda právě probíhá synchronizace nebo kontrola.</summary>
        public bool IsBusy => _lock.CurrentCount == 0;

        /// <summary>
        /// Pokusí se získat zámek.
        /// </summary>
        /// <param name="timeout">Jak dlouho nejvýše čekat (<see cref="TimeSpan.Zero"/> = nečekat).</param>
        /// <param name="cancellationToken">Zrušení.</param>
        /// <returns><c>true</c>, pokud byl zámek získán; pak je nutné zavolat <see cref="Exit"/>.</returns>
        public Task<bool> TryEnterAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
            => _lock.WaitAsync(timeout, cancellationToken);

        /// <summary>
        /// Uvolní zámek získaný přes <see cref="TryEnterAsync"/>.
        /// </summary>
        public void Exit() => _lock.Release();

        /// <inheritdoc/>
        public void Dispose() => _lock.Dispose();
    }
}
