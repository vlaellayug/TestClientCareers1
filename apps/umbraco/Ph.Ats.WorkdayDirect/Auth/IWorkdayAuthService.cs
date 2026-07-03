namespace Ph.Ats.WorkdayDirect.Auth
{
    /// <summary>
    /// Used to authenticate with Workday using OAuth.
    /// </summary>
    public interface IWorkdayAuthService
    {
        /// <summary>
        /// Retrieves an OAuth access token from Workday.
        /// It should handle caching and renewal internally.
        /// </summary>
        /// <returns>A valid access token.</returns>
        /// <param name="languageCode">Optional language code for the token (if applicable)</param>
        /// <param name="useCache">Whether to use the cache (default is true)</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <exception cref="ApplicationException">Thrown if the token cannot be retrieved.</exception>
        Task<string> GetAccessTokenAsync(string? languageCode, bool useCache = true, CancellationToken cancellationToken = default);
    }
}
