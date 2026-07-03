using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Helpers;
using Ph.Import.Core.Services;
using Umbraco.Cms.Infrastructure.HostedServices;

namespace Ph.Import.Core.Runner
{
    /// <summary>
    /// Common base class for import runners...
    /// </summary>
    public abstract class ImportRunnerBase<TJob> : IImportRunner where TJob : class
    {
        protected readonly ImportConfig ImportConfig;
        protected readonly IBackgroundTaskQueue BackgroundTaskQueue;
        protected readonly ILogger logger;
        private readonly IServiceScopeFactory _scopeFactory;

        private static readonly SemaphoreSlim _runGate = new(1, 1); // lock to prevent concurrent runs

        // Derived classes MUST set the ImportName property
        public abstract string ImportName { get; }

        protected ImportRunnerBase(IOptions<ImportConfig> importConfigOptions, IBackgroundTaskQueue backgroundTaskQueue, ILogger logger, IServiceScopeFactory scopeFactory)
        {
            ImportConfig = importConfigOptions?.Value ?? throw new ArgumentNullException(nameof(importConfigOptions));
            BackgroundTaskQueue = backgroundTaskQueue ?? throw new ArgumentNullException(nameof(backgroundTaskQueue));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        }

        /// <summary>
        /// Runs the import asynchronously. This implementation is now common to all runners (eg. Azure, GTS).
        /// </summary>
        /// <param name="forceUpdate">Whether to force update jobs</param>
        /// <param name="user">The user who started the import</param>
        /// <param name="baseUrl">The base URL for resoliving URLs</param>
        /// <param name="requestUrl">The request URL</param>
        /// <returns>OK 200 after kicking off</returns>
        public Task<IActionResult> RunImportAsync(bool forceUpdate, string? user, string baseUrl, string requestUrl, bool bypassSummarySkipRequested = false, bool manualTrigger = false)
        {
            var opId = Guid.NewGuid().ToString("n");

            Uri requestUri = new(requestUrl);
            var queryDict = QueryHelpers.ParseQuery(requestUri.Query);

            logger.LogInformation("Key is valid - preparing {ImportName} import [{opId}]. Request: {RequestUrl} Key: {key}", ImportName, opId, requestUri.AbsolutePath, StringHelper.RedactString(queryDict.GetValueAsString("key"), 8));

            // kick off the background task

            BackgroundTaskQueue.QueueBackgroundWorkItem(async queueToken =>
            {
                using (logger.BeginScope(new Dictionary<string, object?>
                {
                    ["opId"] = opId,
                    ["import"] = ImportName,
                    ["user"] = user,
                    ["force"] = forceUpdate,
                    ["bypassSummarySkip"] = bypassSummarySkipRequested,
                    ["manual"] = manualTrigger
                }))
                {
                    try
                    {
                        await _runGate.WaitAsync(queueToken).ConfigureAwait(false);

                        // Use scope provider to get service so not tied to this scope

                        using var scope = _scopeFactory.CreateScope();

                        var svc = scope.ServiceProvider.GetRequiredService<IImportService<TJob>>();

                        await svc.RunImportAsync(baseUrl, forceUpdate, user, cancellationToken: queueToken, bypassSummarySkipRequested: bypassSummarySkipRequested, manualTrigger: manualTrigger).ConfigureAwait(false);

                        logger.LogInformation("{ImportName} import completed. BaseUrl={BaseUrl}, ForceUpdate={Force}, BypassSummarySkip={Bypass}, Manual={Manual}", ImportName, baseUrl, forceUpdate, bypassSummarySkipRequested, manualTrigger);
                    }
                    catch (OperationCanceledException) when (queueToken.IsCancellationRequested)
                    {
                        logger.LogInformation("{ImportName} import cancelled due to application shutdown.", ImportName);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "{ImportName} import [{opId}] failed.", ImportName, opId);
                    }
                    finally
                    {
                        logger.LogInformation("Releasing run gate for {ImportName} import [{opid}].", ImportName, opId);

                        if (_runGate.CurrentCount == 0) _runGate.Release();
                    }
                }
            });

            return Task.FromResult<IActionResult>(OkMessage(ImportName, baseUrl, forceUpdate, user, bypassSummarySkipRequested));
        }

        /// <summary>
        /// Logs the OK message returned when an import is started.
        /// </summary>
        protected ContentResult OkMessage(string importName, string baseUrl, bool forceUpdate, string? user, bool bypassSummarySkipRequested = false)
         => new()
         {
             Content = $"{ImportConfig.DataSourceName} Import running using {importName} at {baseUrl} with force update set to {forceUpdate}, full-update set to {bypassSummarySkipRequested}."
                       + (!string.IsNullOrEmpty(user) ? $" Import manually triggered by {user}." : string.Empty)
                       + " It will continue to run on a background thread.",
             StatusCode = StatusCodes.Status202Accepted,
             ContentType = "text/plain"
         };
    }
}