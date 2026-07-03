namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Acquires a SQL Server session-scoped application lock (<c>sp_getapplock</c>) to coordinate work across web instances.
    /// </summary>
    public interface ISqlAppLock
    {
        /// <summary>
        /// Try to acquire an exclusive session-scoped lock on the named resource.
        /// </summary>
        /// <param name="resource">A short unique name for the lock (e.g. <c>Ph.JobAlerts.Cycle</c>).</param>
        /// <param name="timeout">How long to wait for the lock before returning <c>null</c>.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A disposable handle that releases the lock on dispose, or <c>null</c> if the lock could not be acquired within <paramref name="timeout"/>.</returns>
        Task<IAsyncDisposable?> TryAcquireAsync(string resource, TimeSpan timeout, CancellationToken cancellationToken);
    }
}
