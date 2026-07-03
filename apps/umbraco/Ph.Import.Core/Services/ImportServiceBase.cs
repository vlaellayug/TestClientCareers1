using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Ph.BasePackage.Core;
using Ph.BasePackage.Email;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Models;
using Ph.SignalR;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Base service for importing jobs from an external data source
    /// </summary>
    /// <remarks>The type T is your job type you are storing eg. AzureJob or GTS job</remarks>
    public abstract class ImportServiceBase<T, N> : IImportService<T>
        where T : class
        where N : class, INewContent
    {
        protected readonly IContentManagementService<T, N> managementService;
        protected readonly ILookupGenerationService<T> lookupGenerationService;
        protected readonly IDataRespositoryService<T> dataRepoService;
        protected readonly ILogger logger;
        protected readonly ISiteMapXmlService<T> siteMapXmlService;
        protected readonly ImportConfig importConfig;
        protected readonly IImportHubClientService hubClientService;
        protected readonly IMailService mailService;
        protected readonly AppCaches appCaches;
        protected readonly IWebHostEnvironment webHostEnvironment;
        protected readonly IOptionsMonitor<HostingSettings> hostingSettings;
        protected readonly IEmailBuilder emailBuilder;
        protected readonly ICacheManagementService<T> cacheManagementService;
        private readonly IImportLogService importLogService;
        private readonly IEventLookupGenerationService eventLookupGenerationService;
        protected readonly string contentName;

        protected static readonly SemaphoreSlim importRunning = new(1, 1); // used for locking - see https://blog.cdemi.io/async-waiting-inside-c-sharp-locks/
        private static readonly Lazy<IImportErrorThrottle<T, N>> fallbackErrorThrottle = new(() => new ImportErrorThrottle<T, N>());
        private readonly IImportErrorThrottle<T, N> errorThrottle;

        /// <summary>
        /// Gets the default time delay between uploading new content and then querying against that new content
        /// </summary>
        /// <remarks>
        /// The delay helps ensure all data is fully written to the underlying storage / index etc.
        /// </remarks>
        public virtual TimeSpan UpdateDelay => TimeSpan.FromSeconds(5);

        /// <summary>
        /// Instantiate the import service with the required helper services
        /// </summary>
        /// <param name="managementService">The management service</param>
        /// <param name="logger">The Umbraco logger</param>
        /// <param name="siteMapXmlService">The service for generating an XML sitemap</param>
        /// <param name="lookupGenerationService">The service for generating lookup lists</param>
        /// <param name="dataRespositoryService">The service for getting data from the local storage (eg. Index)</param>
        /// <param name="importConfig">The import configuration values</param>
        /// <param name="hubClientService">The "live logger" SignalR hub client</param>
        /// <param name="mailService">The mail service used to send any error messages</param>
        /// <param name="appCaches">The Umbraco cache</param>
        /// <param name="cacheManagementService">The service for managing cached content</param>
        /// <param name="emailBuilder">The service for building emails (for error messages etc)</param>
        /// <param name="hostingSettings">The current hosting settings</param>
        /// <param name="webHostEnvironment">The web host environment (for logging and error messages etc)</param>
        /// <param name="importLogService">A service for writing the import log</param>
        public ImportServiceBase(IContentManagementService<T, N> managementService, ILogger<ImportServiceBase<T, N>> logger, ISiteMapXmlService<T> siteMapXmlService, ILookupGenerationService<T> lookupGenerationService,
            IDataRespositoryService<T> dataRespositoryService, IOptions<ImportConfig> importConfig, IImportHubClientService hubClientService, IMailService mailService, AppCaches appCaches,
            IWebHostEnvironment webHostEnvironment, IOptionsMonitor<HostingSettings> hostingSettings, IEmailBuilder emailBuilder, ICacheManagementService<T> cacheManagementService, IImportLogService importLogService, IEventLookupGenerationService eventLookupGenerationService,
            IImportErrorThrottle<T, N>? errorThrottle = null)
        {
            this.managementService = managementService ?? throw new ArgumentNullException(nameof(managementService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.siteMapXmlService = siteMapXmlService ?? throw new ArgumentNullException(nameof(siteMapXmlService));
            this.lookupGenerationService = lookupGenerationService ?? throw new ArgumentNullException(nameof(lookupGenerationService));
            this.dataRepoService = dataRespositoryService ?? throw new ArgumentNullException(nameof(dataRespositoryService));
            this.importConfig = importConfig.Value ?? throw new ArgumentNullException(nameof(importConfig));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.mailService = mailService ?? throw new ArgumentNullException(nameof(mailService));
            this.appCaches = appCaches ?? throw new ArgumentNullException(nameof(appCaches));
            this.webHostEnvironment = webHostEnvironment ?? throw new ArgumentNullException(nameof(webHostEnvironment));
            this.hostingSettings = hostingSettings ?? throw new ArgumentNullException(nameof(hostingSettings));
            this.emailBuilder = emailBuilder ?? throw new ArgumentNullException(nameof(emailBuilder));
            this.cacheManagementService = cacheManagementService ?? throw new ArgumentNullException(nameof(cacheManagementService));
            this.importLogService = importLogService;
            this.eventLookupGenerationService = eventLookupGenerationService;
            this.errorThrottle = errorThrottle ?? fallbackErrorThrottle.Value;
            this.contentName = this.importConfig.ImportContentType;
        }

        /// <summary>
        /// Imports jobs from the data source, persists them in our repository, synchronises content and then performs any cleanup and logging
        /// </summary>
        /// <param name="baseUrl">The base URL (used for sitemap generation)</param>
        /// <param name="forceUpdate">Set to true to force an update of jobs with same hash (default is false)</param>
        /// <param name="user">The name of the user who triggered the import (when manually triggered)</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A list of alerts</returns>
        public async Task<ImportResponse> RunImportAsync(string baseUrl, bool forceUpdate = false, string? user = null, CancellationToken cancellationToken = default, bool bypassSummarySkipRequested = false, bool manualTrigger = false)
        {
            await importRunning.WaitAsync(cancellationToken); // locks thread

            var response = new ImportResponse();

            response.Result.Messages.Add(new(AlertType.Info, string.Format("{0} ({1} UTC)", DateTime.Now.ToString("f"), DateTime.UtcNow.ToString())));

            // Raises events

            if (this.OnImportStarting != null)
            {
                OnImportStarting(this, new ImportEventArgs()
                {
                    Response = response,
                    BaseUrl = baseUrl,
                });
            }

            if (this.OnImportStartingAsync != null)
            {
                await OnImportStartingAsync(this, new ImportEventArgs()
                {
                    Response = response,
                    BaseUrl = baseUrl,
                });
            }

            // Starts the process

            try
            {
                var timer = new Stopwatch();
                timer.Start();
                bool hasErrors = false;
                await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"{this.importConfig.DataSourceName} {contentName} import started with params: forceUpdate: {forceUpdate}, baseUrl: {baseUrl} using {this.GetType().Name}"), logger, hubClientService);

                if (!string.IsNullOrEmpty(user))
                {
                    await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"Import started manually by {user}"), hubClientService: hubClientService);
                }

                await managementService.RunImportAndUpdateContentAsync(response.Result, forceUpdate, cancellationToken, bypassSummarySkipRequested, manualTrigger);

                // Checks for any changes

                if (response.Result.HasChanges)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    await Task.Delay(this.UpdateDelay, cancellationToken); // ensure update completed

                    var newContent = await dataRepoService.GetAllContent(cancellationToken);

                    await Task.WhenAll(GenerateSitemapAsync(newContent, baseUrl, response, cancellationToken), GenerateLookupsAsync(newContent, response, cancellationToken));

                    await ClearCachesAsync(response, newContent, cancellationToken);

                    if (this.OnContentChangedAsync != null)
                    {
                        await OnContentChangedAsync(this, new ContentChangedEventArgs()
                        {
                            UpdateResult = response.Result
                        });
                    }
                }
                else
                {
                    await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, "There were no content changes so skipping regenerating lookups, sitemap etc"), logger, hubClientService);
                }

                if (response.Result.Messages.Any(x => x.AlertType == AlertType.Danger))
                {
                    hasErrors = true;
                    await SendErrorEmail(response, baseUrl, $"Errors detected in the {importConfig.DataSourceName} {contentName} import running at {baseUrl}", cancellationToken);
                }

                timer.Stop();
                string message = $"Finished the {this.importConfig.DataSourceName} {contentName} import and optimisation in {timer.Elapsed}.";
                await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, message), logger, hubClientService);
                response.Result.Messages.Add(new AlertModel(AlertType.Info, string.Format("{0} ({1} UTC)", DateTime.Now.ToString("f"), DateTime.UtcNow.ToString())));

                var completionMessage = $"Job import from {importConfig.DataSourceName} completed at {DateTime.Now} ({DateTime.UtcNow} UTC)";

                if (hasErrors)
                {
                    await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Danger, "⚠ Warning! Errors were reported during the import - please check logs for more details"), hubClientService: hubClientService);
                    await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Warning, completionMessage + " with errors reported"), hubClientService: hubClientService);
                }
                else
                {
                    await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Success, completionMessage), hubClientService: hubClientService);
                }

                response.Result.Force = forceUpdate;
                response.Result.User = user;

                await WriteLogFileAsync(response, baseUrl, cancellationToken);

                return response;
            }
            catch (OperationCanceledException ex)
            {
                // The operation was cancelled. Log this fact. We DO NOT pass the 'cancellationToken' to these calls.
                await hubClientService.SendErrorAlertAsync("Import was cancelled.", cancellationToken: CancellationToken.None);
                var alert = new AlertModel(AlertType.Warning, "Import operation was cancelled.", exception: ex);
                await response.Result.Messages.AddAndLiveLogAsync(alert, logger, hubClientService);

                // Write the log file *without* a token so it completes.
                await WriteLogFileAsync(response, baseUrl, CancellationToken.None);
                return response;
            }
            catch (Exception ex)
            {
                // A fatal, non-cancellation error occurred.
                // Log it, and we can *try* to use the token (in case it's still valid).
                await hubClientService.SendErrorAlertAsync($"Fatal error so cancelled import...", cancellationToken: cancellationToken);
                await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Danger, ex.Message, exception: ex), logger, hubClientService);

                // Send error email.
                await SendErrorEmail(response, baseUrl, $"Exception raised in the {importConfig.DataSourceName} {contentName} import...", cancellationToken);

                // Write the log file.
                await WriteLogFileAsync(response, baseUrl, cancellationToken);
                return response;
            }
            finally
            {
                if (this.OnImportFinish != null)
                {
                    OnImportFinish(this, new ImportEventArgs()
                    {
                        Response = response,
                        BaseUrl = baseUrl
                    });
                }

                if (this.OnImportFinishAsync != null)
                {
                    await OnImportFinishAsync(this, new ImportEventArgs()
                    {
                        Response = response,
                        BaseUrl = baseUrl
                    });
                }

                importRunning.Release(); // releases the lock - important!
                await hubClientService.SendImportMessageAsync("Ph.Import Completed", cancellationToken);
            }
        }

        public virtual async Task GenerateSitemapAsync(IEnumerable<T> vacancies, string baseUrl, ImportResponse response, CancellationToken cancellationToken)
        {
            await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"About to generate the XML Sitemap using {siteMapXmlService.GetType().Name} ..."), hubClientService: hubClientService);

            try
            {
                var result = await siteMapXmlService.GenerateSiteMapAsync(baseUrl, vacancies, cancellationToken);

                if (result.Success)
                {
                    await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Success, result.Message), hubClientService: hubClientService);
                }
                else
                {
                    await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Warning, result.Message), hubClientService: hubClientService);
                }
            }
            catch (Exception ex)
            {
                await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Danger, $"Error generating the XML Sitemap: {ex.Message}", exception: ex), logger, hubClientService);
            }
        }

        public virtual async Task GenerateLookupsAsync(IEnumerable<T> vacancies, ImportResponse response, CancellationToken cancellationToken)
        {
            await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"About to generate the lookups using {lookupGenerationService.GetType().Name} ..."), hubClientService: hubClientService);

            var messages = await lookupGenerationService.GenerateLookupsAsync(vacancies, cancellationToken);

            await response.Result.Messages.AddAndLiveLogAsync(messages, hubClientService: hubClientService);

            await eventLookupGenerationService.GenerateEventLookups(cancellationToken);
        }

        public virtual async Task ClearCachesAsync(ImportResponse response, List<T> jobs, CancellationToken cancellationToken = default)
        {
            appCaches.RuntimeCache.Clear();

            await DeleteCacheDirectory(response, "XmlFeed/", "XML Feed", cancellationToken);
        }

        private async Task DeleteCacheDirectory(ImportResponse response, string directory, string friendlyName, CancellationToken cancellationToken)
        {
            var cacheDirectory = webHostEnvironment.MapPathPhDataRoot(directory);

            if (Directory.Exists(cacheDirectory))
            {
                if (await BasePackage.Helpers.IOHelper.DeleteDirectoryRecursivelyWithRetriesAsync(cacheDirectory, recreate: true, cancellationToken: cancellationToken))
                {
                    await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, $"Deleted the {friendlyName} directory at {cacheDirectory}..."), hubClientService: hubClientService);
                }
                else
                {
                    await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Warning, $"An error occured attempting to delete the {friendlyName} directory at {cacheDirectory}. Check the logs."), hubClientService: hubClientService);
                }
            }
        }

        public virtual async Task WriteLogFileAsync(ImportResponse response, string baseUrl, CancellationToken cancellationToken)
        {
            if (this.OnBeforeWritingLogFileAsync != null)
            {
                await OnBeforeWritingLogFileAsync(this, new ImportEventArgs()
                {
                    Response = response,
                    BaseUrl = baseUrl,
                });
            }
            ;

            string logFileDirectory = webHostEnvironment.MapPathPhDataRoot(importConfig.LogFileDirectory);
            string logFileJson = webHostEnvironment.MapPathPhDataRoot(Path.Combine(this.importConfig.LogFileDirectory, this.importConfig.LogFileJsonName));

            try
            {
                if (!Directory.Exists(logFileDirectory))
                {
                    Directory.CreateDirectory(logFileDirectory);
                }

                response.MessagesJson = JsonConvert.SerializeObject(response.Result.Messages, Formatting.Indented);
                await File.WriteAllTextAsync(logFileJson, response.MessagesJson, cancellationToken);
            }
            catch (IOException ex)
            {
                logger.LogError(ex, "Error writing import log JSON to {logFileJson}", logFileJson);
            }

            try
            {
                var entry = importLogService.ConvertResponse(response);
                await importLogService.LogEntry(entry);
                int deleted = await importLogService.DeleteLogsOlderThan(importConfig.MaxLogRetentionDays);

                if (deleted > 0)
                {
                    logger.LogInformation("Deleted {count} historical import log entries older then {days}", deleted, importConfig.MaxLogRetentionDays);
                }
            }

            catch (Exception ex)
            {
                logger.LogError(ex, "Error persisting the import log to the {service}", nameof(importLogService));
            }
        }

        public async Task HandleErrorsAsync(ImportResponse response, string baseUrl, string? message = null, CancellationToken cancellationToken = default)
        {
            if (this.OnImportErrorAsync != null)
            {
                await OnImportErrorAsync(this, new ImportEventArgs()
                {
                    Response = response,
                    BaseUrl = baseUrl,
                });
            }
            ;

            await this.SendErrorEmail(response, baseUrl, message, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Event that is run before the import starts
        /// </summary>
        public event EventHandler<ImportEventArgs>? OnImportStarting;

        /// <summary>
        /// Async event that is run before the import starts
        /// </summary>
        public event AsyncEventHandler<ImportEventArgs>? OnImportStartingAsync;

        /// <summary>
        /// Event that is run after the import finishes
        /// </summary>
        public event EventHandler<ImportEventArgs>? OnImportFinish;

        /// <summary>
        /// Async event that is run after the import finishes
        /// </summary>
        public event AsyncEventHandler<ImportEventArgs>? OnImportFinishAsync;

        /// <summary>
        /// Async event that runs if there are any errors in the response
        /// </summary>
        public event AsyncEventHandler<ImportEventArgs>? OnImportErrorAsync;

        /// <summary>
        /// Async event that runs before the log file is written out
        /// </summary>
        public event AsyncEventHandler<ImportEventArgs>? OnBeforeWritingLogFileAsync;

        /// <summary>
        /// Async event that runs if any content has changed from the last run
        /// </summary>
        public event AsyncEventHandler<ContentChangedEventArgs>? OnContentChangedAsync;

        /// <summary>
        /// Used to send an email if any errors are detected during the import and it is more than 24 hours since the last email sent
        /// </summary>
        /// <param name="response">The job import response</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="message">Optional warning message to add to the email</param>
        private async Task SendErrorEmail(ImportResponse response, string baseUrl, string? message = null, CancellationToken cancellationToken = default)
        {
            if (hostingSettings.CurrentValue.Debug)
            {
                await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Warning, $"An error was reported in the {contentName} import but not sending error email to {importConfig.ErrorEmailAddress} as running in debug mode."), logger, hubClientService);
                return;
            }

            var now = DateTime.Now;

            if (!this.errorThrottle.ShouldSend(now, TimeSpan.FromHours(6)))
            {
                await response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Warning, $"An error was reported in the {contentName} import but not sending error email to {importConfig.ErrorEmailAddress} as within 6 hours of the last report."), logger, hubClientService);
                return;
            }

            string subject = $"Error performing {contentName} import on {baseUrl} from {this.importConfig.DataSourceName}";

            emailBuilder.Clear();
            emailBuilder.AddHeading(subject);
            emailBuilder.AddField("UTC Time", DateTime.UtcNow);
            emailBuilder.AddField("Server Time", now);
            emailBuilder.AddField("Server", Environment.MachineName);
            emailBuilder.AddField("Environment", this.webHostEnvironment.EnvironmentName);
            emailBuilder.AddUrlField("URL", $"{baseUrl}", baseUrl);
            emailBuilder.AddField("Service", this.GetType().ToString());

            if (!string.IsNullOrEmpty(message))
            {
                emailBuilder.AddText(message);
            }

            if (response != null)
            {
                foreach (var error in response.Result.Messages.Where(x => x.AlertType == AlertType.Danger))
                {
                    emailBuilder.AddText(error.Message);
                }
            }
            else
            {
                emailBuilder.AddText("No response came back from the import. Please check the import log and the Umbraco Trace Logs for more details");
            }

            var mailMessage = new EmailMessage(importConfig.ErrorEmailAddress, subject, emailBuilder);

            await mailService.SendEmailFromDefaultAddressAsync(mailMessage, cancellationToken: cancellationToken);

            this.errorThrottle.MarkSent(now);
        }
    }
}
