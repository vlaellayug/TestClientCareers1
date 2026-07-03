using Ph.Import.Core.Models;

namespace Ph.Import.Core.Services
{
    public delegate Task AsyncEventHandler<TEventArgs>(object? sender, TEventArgs e);

    /// <summary>
    /// Defines a service for running an import of types of <see cref="T"/>
    /// </summary>
    public interface IImportService<T> where T : class
    {
        /// <summary>
        /// Get the time delay between uploading new content and then querying against that new content
        /// </summary>
        /// <remarks>
        /// The delay helps ensure all data is fully written to the underlying storage / index etc.
        /// </remarks>
        TimeSpan UpdateDelay { get; }

        /// <summary>
        /// Imports from the data source
        /// </summary>
        /// <param name="baseUrl">The base URL used for generating any link</param>
        /// <param name="forceUpdate">Set to true to force an update for items that have not changed</param>
        /// <param name="user">The username / email of the user who triggers the import, when run manually</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        Task<ImportResponse> RunImportAsync(string baseUrl, bool forceUpdate = false, string? user = null, CancellationToken cancellationToken = default, bool bypassSummarySkipRequested = false, bool manualTrigger = false);

        /// <summary>
        /// Used to generate XML sitemap
        /// </summary>
        /// <param name="content">The list of all content items</param>
        /// <param name="baseUrl">The base URL</param>
        /// <param name="response">The current import response</param>
        Task GenerateSitemapAsync(IEnumerable<T> content, string baseUrl, ImportResponse response, CancellationToken cancellationToken = default);

        /// <summary>
        /// Used to generate any lookups on disk etc.
        /// </summary>
        /// <param name="content">A list of all content items</param>
        /// <param name="response">The current import response</param>
        Task GenerateLookupsAsync(IEnumerable<T> content, ImportResponse response, CancellationToken cancellationToken = default);

        /// <summary>
        /// Used to clear any caches etc.
        /// </summary>
        /// <param name="response">The current import response</param>
        /// <param name="content">The content items to verify the cache against</param>
        Task ClearCachesAsync(ImportResponse response, List<T> content, CancellationToken cancellationToken = default);

        /// <summary>
        /// Used to write the log to disk
        /// </summary>
        /// <param name="response">The current import response</param>
        /// <param name="baseUrl">The site base URL</param>
        Task WriteLogFileAsync(ImportResponse response, string baseUrl, CancellationToken cancellationToken = default);

        /// <summary>
        /// Called if there are any errors
        /// </summary>
        /// <param name="response">The current import response</param>
        /// <param name="baseUrl">The base URL of the site</param>
        /// <param name="message">Optional message to append</param>
        Task HandleErrorsAsync(ImportResponse response, string baseUrl, string? message = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Event that is run before the import starts
        /// </summary>
        event EventHandler<ImportEventArgs>? OnImportStarting;

        /// <summary>
        /// Async event that is run before import starts
        /// </summary>
        event AsyncEventHandler<ImportEventArgs>? OnImportStartingAsync;

        /// <summary>
        /// Event that is run after the import finishes
        /// </summary>
        event EventHandler<ImportEventArgs>? OnImportFinish;

        /// <summary>
        /// Async event that is run after the import finishes
        /// </summary>
        event AsyncEventHandler<ImportEventArgs>? OnImportFinishAsync;

        /// <summary>
        /// Async event that runs if there are any errors in the response
        /// </summary>
        event AsyncEventHandler<ImportEventArgs>? OnImportErrorAsync;

        /// <summary>
        /// Async event that runs before the log file is written out
        /// </summary>
        event AsyncEventHandler<ImportEventArgs>? OnBeforeWritingLogFileAsync;

        /// <summary>
        /// Async event that runs if any content has changed from the last run
        /// </summary>
        event AsyncEventHandler<ContentChangedEventArgs>? OnContentChangedAsync;
    }
}