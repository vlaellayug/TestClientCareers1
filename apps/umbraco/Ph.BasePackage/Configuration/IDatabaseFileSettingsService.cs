namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Defines the contract for a service that manages database binary file settings.
    /// This service provides methods to retrieve and save configuration settings related to binary files stored in a database.
    /// </summary>
    public interface IDatabaseFileSettingsService
    {
        /// <summary>
        /// Asynchronously retrieves the current database file setting for a given identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the file setting to retrieve.</param>
        /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="DatabaseFileSetting"/> if found, otherwise null.</returns>
        Task<DatabaseFileSetting?> GetCurrentFileAsync(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a specific database file setting based on its identifier and environment.
        /// </summary>
        /// <param name="id">The unique identifier of the file setting.</param>
        /// <param name="env">The character representing the environment (e.g., 'P' for Production, 'D' for Development).</param>
        /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="DatabaseFileSetting"/> if found for the specified environment, otherwise null.</returns>
        Task<DatabaseFileSetting?> GetFileAsync(string id, char env, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously saves a database file setting.
        /// </summary>
        /// <param name="setting">The <see cref="DatabaseFileSettingSave"/> object containing the data to be saved.</param>
        /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="DatabaseFileSettingSaveResult"/> indicating the outcome of the save operation.</returns>
        Task<DatabaseFileSettingSaveResult> SaveFileAsync(DatabaseFileSettingSave setting, CancellationToken cancellationToken = default);
    }
}
