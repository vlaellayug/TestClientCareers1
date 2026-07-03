using Google.Api.Gax.Grpc;
using Google.Cloud.Talent.V4;
using Google.LongRunning;
using Google.Protobuf.Collections;
using Google.Protobuf.WellKnownTypes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Models;
using Ph.Gts.Api;
using Ph.Gts.Api.Services;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// This service interacts with GTS to retrieve and update jobs
    /// </summary>
    public sealed class GtsDataRepositoryService : IDataRespositoryService<Job>
    {
        private readonly ILogger<GtsDataRepositoryService> logger;
        private readonly IImportHubClientService hubClientService;
        private readonly GtsJobService gtsJobService;
        private readonly IOptions<GtsConfig> gtsConfig;

        public GtsDataRepositoryService(ILogger<GtsDataRepositoryService> logger, IImportHubClientService hubClientService, GtsJobService gtsJobService, IOptions<GtsConfig> gtsConfig)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.gtsJobService = gtsJobService;
            this.gtsConfig = gtsConfig;
        }

        /// <summary>
        /// Gets all the GTS jobs from the current tenant using <see cref="JobView.Full"/>
        /// </summary>
        /// <returns></returns>
        public async Task<List<Job>> GetAllContent(CancellationToken cancellationToken = default)
        {
            await hubClientService.SendInfoAlertAsync($"About to fetch all existing jobs (using full job view) from GTS tenant ({gtsConfig.Value.TenantName})...", cancellationToken);

            var jobs = await gtsJobService.GetAllJobsAsync(JobView.Full, cancellationToken);

            await hubClientService.SendInfoAlertAsync($"Found {jobs.Count} jobs in tenant...", cancellationToken);

            return jobs;
        }

        /// <summary>
        /// Gets all the GTS jobs - unforunately as Hash is a custom field we have to use <see cref="JobView.Full"/> as you can't specify what fields you need. Grr.
        /// </summary>
        public async Task<List<Job>> GetAllContentForComparison(CancellationToken cancellationToken = default)
        {
            await hubClientService.SendInfoAlertAsync($"About to fetch all existing jobs from GTS tenant ({gtsConfig.Value.TenantName})...", cancellationToken);

            var jobs = await gtsJobService.GetAllJobsAsync(JobView.Full, cancellationToken);

            await hubClientService.SendInfoAlertAsync($"Found {jobs.Count} jobs in tenant...", cancellationToken);

            return jobs;
        }

        /// <summary>
        /// Creates new jobs in GTS in batches
        /// </summary>
        /// <param name="jobs">The jobs to add</param>
        public async Task<AlertModel> CreateContent(List<Job> jobs, CancellationToken cancellationToken = default)
        {
            string action = "Create";
            int totalJobs = jobs.Count;

            if (jobs == null || jobs.Count == 0)
            {
                string msg = $"No jobs provided to {action}.";
                logger.LogInformation(msg);
                return new AlertModel(AlertType.Info, msg);
            }

            logger.LogInformation("GTS: About to create {Count} jobs in tenant {Tenant}...", totalJobs, gtsConfig.Value.TenantName);
            await hubClientService.SendInfoAlertAsync($"About to create {totalJobs} jobs in GTS tenant {gtsConfig.Value.TenantName} in batches of {gtsConfig.Value.MaxUploadBatchSize}...", cancellationToken);

            var batchedJobs = jobs.Chunk(gtsConfig.Value.MaxUploadBatchSize).ToList();
            int totalBatches = batchedJobs.Count;

            int errorCount = 0, successCount = 0, batchNumber = 1;
            int jobsCompletedInPreviousBatches = 0;

            foreach (var jobBatch in batchedJobs)
            {
                await hubClientService.SendInfoAlertAsync($"About to process {action}: Batch {batchNumber} of {totalBatches}...", cancellationToken);

                var operation = await gtsJobService.CreateJobsForDefaultTenantAsync(jobBatch, cancellationToken);

                operation = await MonitorOperation(operation, action, batchNumber, totalBatches, totalJobs, jobsCompletedInPreviousBatches, 1000, cancellationToken);

                var metadata = await ProcessResponse(operation, action, operation.Result.JobResults, batchNumber, totalBatches, totalJobs, jobsCompletedInPreviousBatches, cancellationToken);

                errorCount += metadata.FailureCount;
                successCount += metadata.SuccessCount;

                jobsCompletedInPreviousBatches += jobBatch.Length;
                batchNumber++;
            }

            return CreateAlertFromBatchResults(action, errorCount, successCount);
        }

        /// <summary>
        /// This updates existing jobs in GTS in batches
        /// </summary>
        /// <param name="jobs">The jobs to update</param>
        public async Task<AlertModel> UpdateContent(List<Job> jobs, CancellationToken cancellationToken = default)
        {
            string action = "Update";
            int totalJobs = jobs.Count;

            if (jobs == null || jobs.Count == 0)
            {
                string msg = $"No jobs provided to {action}.";
                logger.LogInformation(msg);
                return new AlertModel(AlertType.Info, msg);
            }

            logger.LogInformation("GTS: About to update {Count} jobs in tenant {Tenant}...", totalJobs, gtsConfig.Value.TenantName);
            await hubClientService.SendInfoAlertAsync($"About to update {totalJobs} jobs in GTS tenant {gtsConfig.Value.TenantName} in batches of {gtsConfig.Value.MaxUploadBatchSize}...", cancellationToken);

            var batchedJobs = jobs.Chunk(gtsConfig.Value.MaxUploadBatchSize).ToList();
            int totalBatches = batchedJobs.Count;

            int errorCount = 0, successCount = 0, batchNumber = 1;
            int jobsCompletedInPreviousBatches = 0;

            foreach (var jobBatch in batchedJobs)
            {
                await hubClientService.SendInfoAlertAsync($"About to process {action}: Batch {batchNumber} of {totalBatches}...", cancellationToken);

                var operation = await gtsJobService.UpdateJobsForDefaultTenantAsync(jobBatch, cancellationToken);

                operation = await MonitorOperation(operation, action, batchNumber, totalBatches, totalJobs, jobsCompletedInPreviousBatches, 1000, cancellationToken);

                var metadata = await ProcessResponse(operation, action, operation.Result.JobResults, batchNumber, totalBatches, totalJobs, jobsCompletedInPreviousBatches, cancellationToken);

                errorCount += metadata.FailureCount;
                successCount += metadata.SuccessCount;

                jobsCompletedInPreviousBatches += jobBatch.Length;
                batchNumber++;
            }

            return CreateAlertFromBatchResults(action, errorCount, successCount);
        }

        /// <summary>
        /// This deletes the jobs with the given IDs in batches
        /// </summary>
        /// <param name="ids">The list of job IDs to delete</param>
        /// <returns>An alert with the status</returns>
        public async Task<AlertModel> DeleteContent(List<string> ids, CancellationToken cancellationToken = default)
        {
            string action = "Delete";
            int totalJobs = ids.Count;

            logger.LogInformation("GTS: About to delete {Count} jobs from tenant {Tenant}...", totalJobs, gtsConfig.Value.TenantName);
            await hubClientService.SendInfoAlertAsync($"About to delete {totalJobs} jobs in GTS tenant {gtsConfig.Value.TenantName} in batches of {gtsConfig.Value.MaxUploadBatchSize}...", cancellationToken);

            var jobNames = new List<JobName>();
            foreach (var id in ids)
            {
                if (JobName.TryParse(id, out var parsedName))
                {
                    jobNames.Add(parsedName);
                }
                else
                {
                    logger.LogWarning("Invalid job name format provided for deletion: {id}", id);
                    await hubClientService.SendWarningAlertAsync($"Invalid job name format provided for deletion: {id}", cancellationToken);
                }
            }

            var batchedJobs = jobNames.Chunk(gtsConfig.Value.MaxUploadBatchSize).ToList();
            int totalBatches = batchedJobs.Count;

            int errorCount = 0, successCount = 0, batchNumber = 1;
            int jobsCompletedInPreviousBatches = 0;

            foreach (var jobBatch in batchedJobs)
            {
                await hubClientService.SendInfoAlertAsync($"About to process {action}: Batch {batchNumber} of {totalBatches}...", cancellationToken);

                var operation = await gtsJobService.DeleteJobsForDefaultTenantAsync(jobBatch, cancellationToken);

                operation = await MonitorOperation(operation, action, batchNumber, totalBatches, totalJobs, jobsCompletedInPreviousBatches, 1000, cancellationToken);

                var metadata = await ProcessResponse(operation, action, operation.Result.JobResults, batchNumber, totalBatches, totalJobs, jobsCompletedInPreviousBatches, cancellationToken);

                errorCount += metadata.FailureCount;
                successCount += metadata.SuccessCount;

                jobsCompletedInPreviousBatches += jobBatch.Length;
                batchNumber++;
            }

            return CreateAlertFromBatchResults(action, errorCount, successCount);
        }

        private async Task<Operation<T, BatchOperationMetadata>> MonitorOperation<T>(Operation<T, BatchOperationMetadata> operation, string action,
            int batchNumber, int totalBatches, int totalJobs, int jobsCompletedInPreviousBatches, int period = 2000,
            CancellationToken cancellationToken = default) where T : class, Google.Protobuf.IMessage<T>, new()
        {
            Timestamp? lastUpdate = null;
            CallSettings callSettings = CallSettings.FromCancellationToken(cancellationToken);

            while (!operation.IsCompleted)
            {
                operation = await operation.PollOnceAsync(callSettings);

                if (lastUpdate == null || lastUpdate != operation.Metadata.UpdateTime)
                {
                    var alert = CreateAlertFromMetadata(action, operation.Metadata, batchNumber, totalBatches, totalJobs, jobsCompletedInPreviousBatches);
                    await hubClientService.SendAlertAsync(alert, cancellationToken);
                }

                await Task.Delay(period, cancellationToken);
                operation = await operation.PollOnceAsync(callSettings);

                if (operation.IsCompleted)
                {
                    return operation;
                }

                lastUpdate = operation.Metadata.UpdateTime;
            }

            return operation;
        }

        private async Task<BatchOperationMetadata> ProcessResponse<T>(Operation<T, BatchOperationMetadata> response, string action, RepeatedField<JobResult> jobResults,
            int batchNumber, int totalBatches, int totalJobs, int jobsCompletedInPreviousBatches,
            CancellationToken cancellationToken = default)
            where T : class, Google.Protobuf.IMessage<T>, new()
        {
            if (response.Exception != null)
            {
                logger.LogError(response.Exception, "GTS error in {action} (batch {batch}): ref {reference}", action, batchNumber, response.Name);
            }

            if (response.IsCompleted)
            {
                logger.LogInformation("GTS {action} (batch {batch}) completed at {timestamp}", action, batchNumber, response.Metadata.EndTime.ToDateTimeOffset());

                var alert = CreateAlertFromMetadata(action, response.Metadata, batchNumber, totalBatches, totalJobs, jobsCompletedInPreviousBatches);
                await hubClientService.SendAlertAsync(alert, cancellationToken);

                foreach (var result in jobResults.Where(r => r.Status != null))
                {
                    await hubClientService.SendErrorAlertAsync(result.Status.ToString(), cancellationToken: cancellationToken);
                }
            }

            return response.Metadata;
        }

        private static AlertModel CreateAlertFromMetadata(string action, BatchOperationMetadata meta, 
            int batchNumber, int totalBatches, int totalJobs, int jobsCompletedInPreviousBatches)
        {
            if (meta == null)
            {
                return new AlertModel(AlertType.Danger, $"The metadata for the {action} operation was null");
            }

            double batchProcessedCount = meta.SuccessCount + meta.FailureCount;

            double batchRatio = meta.TotalCount > 0 ? (batchProcessedCount / meta.TotalCount) : 0;
            var batchPercentage = batchRatio.ToString("P1");

            double overallProcessedCount = jobsCompletedInPreviousBatches + batchProcessedCount;

            double overallRatio = totalJobs > 0 ? (overallProcessedCount / totalJobs) : 0;
            var overallPercentage = overallRatio.ToString("P1");

            string result = $"{action} (Batch {batchNumber} of {totalBatches}): {meta.State} {meta.StateDescription} " +
                            $"[Batch: {batchPercentage} | Overall: {overallPercentage}] " +
                            $"Total: {meta.TotalCount}, Succeeded: {meta.SuccessCount}, Failed: {meta.FailureCount}";

            return meta.State switch
            {
                BatchOperationMetadata.Types.State.Succeeded => new AlertModel(AlertType.Success, result),
                BatchOperationMetadata.Types.State.Failed => new AlertModel(AlertType.Danger, result),
                BatchOperationMetadata.Types.State.Cancelled or BatchOperationMetadata.Types.State.Cancelling => new AlertModel(AlertType.Warning, result),
                _ => new AlertModel(AlertType.Info, result),
            };
        }

        private static AlertModel CreateAlertFromBatchResults(string action, int errorCount, int successCount)
        {
            string message = $"{action} jobs batch operation completed: Success = {successCount}, Failed = {errorCount}";

            if (errorCount > 0)
            {
                return new AlertModel(AlertType.Danger, message);
            }
            else
            {
                return new AlertModel(AlertType.Success, message);
            }
        }
    }
}
