using Google.Api.Gax;
using Google.Api.Gax.Grpc;
using Google.Cloud.Talent.V4;
using Google.LongRunning;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ph.Gts.Api.Services
{
    /// <summary>
    /// Service for operations on GTS jobs
    /// </summary>
    public sealed class GtsJobService
    {
        private readonly IOptions<GtsConfig> config;
        private readonly GtsClientBuilderService clientBuilderService;
        private readonly GtsCompanyService companyService;
        private readonly ILogger<GtsEventService> logger;

        public GtsJobService(IOptions<GtsConfig> gtsConfig, GtsClientBuilderService clientBuilderService, GtsCompanyService companyService, ILogger<GtsEventService> logger)
        {
            this.config = gtsConfig;
            this.clientBuilderService = clientBuilderService;
            this.companyService = companyService;
            this.logger = logger;
        }

        /// <summary>
        /// Batch creates a series of new jobs in the specified tenant
        /// </summary>
        /// <param name="tenant">The tenant to create the jobs in</param>
        /// <param name="jobs">The jobs to be created</param>
        /// <returns>A batch response that can be polled</returns>
        public async Task<Operation<BatchCreateJobsResponse, BatchOperationMetadata>> CreateJobsAsync(TenantName tenant, IEnumerable<Job> jobs, CancellationToken cancellationToken = default)
        {
            var jobServiceClient = await clientBuilderService.GetJobServiceClientAsync(cancellationToken);

            var batchResponse = await jobServiceClient.BatchCreateJobsAsync(tenant, jobs, cancellationToken);

            logger.LogInformation("GTS: Batch create jobs called. OperationId = {operation}", batchResponse.Name);

            return batchResponse;
        }

        /// <summary>
        /// Batch creates a series of new jobs in the default tenant
        /// </summary>
        /// <param name="jobs">The jobs to be created</param>
        /// <returns>A batch response that can be polled</returns>
        public async Task<Operation<BatchCreateJobsResponse, BatchOperationMetadata>> CreateJobsForDefaultTenantAsync(IEnumerable<Job> jobs, CancellationToken cancellationToken = default)
        {
            return await CreateJobsAsync(config.Value.TenantName, jobs, cancellationToken);
        }

        /// <summary>
        /// Batch updates a series of existing jobs in the specified tenant
        /// </summary>
        /// <param name="tenant">The tenant to create the jobs in</param>
        /// <param name="jobs">The jobs to be updated</param>
        /// <returns>A batch response that can be polled</returns>
        public async Task<Operation<BatchUpdateJobsResponse, BatchOperationMetadata>> UpdateJobsAsync(TenantName tenant, IEnumerable<Job> jobs, CancellationToken cancellationToken = default)
        {
            var jobServiceClient = await clientBuilderService.GetJobServiceClientAsync(cancellationToken);

            var batchResponse = await jobServiceClient.BatchUpdateJobsAsync(tenant, jobs, cancellationToken);

            logger.LogInformation("GTS: Batch update jobs called. OperationId = {operation}", batchResponse.Name);

            return batchResponse;
        }

        /// <summary>
        /// Batch updates a series of existing jobs in the default tenant
        /// </summary>
        /// <param name="jobs">The jobs to be updated</param>
        /// <returns>A batch response that can be polled</returns>
        public async Task<Operation<BatchUpdateJobsResponse, BatchOperationMetadata>> UpdateJobsForDefaultTenantAsync(IEnumerable<Job> jobs, CancellationToken cancellationToken = default)
        {
            return await UpdateJobsAsync(config.Value.TenantName, jobs, cancellationToken);
        }

        /// <summary>
        /// Batch deletes a series of existing jobs in the specified tenant
        /// </summary>
        /// <param name="tenant">The tenant to create the jobs in</param>
        /// <param name="jobs">The jobs to be deleted</param>
        /// <returns>A batch response that can be polled</returns>
        public async Task<Operation<BatchDeleteJobsResponse, BatchOperationMetadata>> DeleteJobsAsync(TenantName tenant, IEnumerable<JobName> jobs, CancellationToken cancellationToken = default)
        {
            var jobServiceClient = await clientBuilderService.GetJobServiceClientAsync(cancellationToken);

            var batchResponse = await jobServiceClient.BatchDeleteJobsAsync(tenant, jobs, cancellationToken);

            logger.LogInformation("GTS: Batch delete jobs called. OperationId = {operation}", batchResponse.Name);

            return batchResponse;
        }

        /// <summary>
        /// Deletes a series of existing jobs in the default tenant
        /// </summary>
        /// <param name="jobs">The job names to be deleted</param>
        /// <returns>A batch response that can be polled</returns>
        public async Task<Operation<BatchDeleteJobsResponse, BatchOperationMetadata>> DeleteJobsForDefaultTenantAsync(IEnumerable<JobName> jobs, CancellationToken cancellationToken = default)
        {
            return await DeleteJobsAsync(config.Value.TenantName, jobs, cancellationToken);
        }

        /// <summary>
        /// Gets a single job by passing in a request
        /// </summary>
        /// <param name="request">The job request</param>
        /// <returns>A job or null if not found</returns>
        public async Task<Job?> GetJobAsync(GetJobRequest request, CancellationToken cancellationToken = default)
        {
            var jobServiceClient = await clientBuilderService.GetJobServiceClientAsync(cancellationToken);

            var job = await jobServiceClient.GetJobAsync(request, cancellationToken);

            return job;
        }

        /// <summary>
        /// Gets a single job by it's GTS name
        /// </summary>
        /// <param name="jobName">The job name</param>
        /// <returns>A job or null if not found</returns>
        public async Task<Job?> GetJobAsync(JobName jobName, CancellationToken cancellationToken = default)
        {
            var request = new GetJobRequest()
            {
                JobName = jobName
            };

            try
            {
                return await GetJobAsync(request, cancellationToken);
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                logger.LogWarning(ex, "GTS: Could not retrieve the job {jobName} as Not Found (404).", jobName);
                return null;
            }
            catch (RpcException ex)
            {
                logger.LogError(ex, "GTS: Could not retrieve the job {jobName} as returned {code} {status}", jobName, ex.Status.StatusCode, ex.Status.Detail);
                return null;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "GTS: Error when attempting to retrieve the job {jobName}", jobName);
                return null;
            }
        }

        /// <summary>
        /// Gets multiple jobs by name in parallel (but this isn't very efficient) so not really to be used
        /// </summary>
        /// <param name="names">The job names</param>
        /// <returns>An array of matching jobs</returns>
        public async Task<Job[]> GetMultipleJobsByNameAsync(IEnumerable<string> names, CancellationToken cancellationToken = default)
        {
            if (names == null || !names.Any())
            {
                return Array.Empty<Job>();
            }

            var tasks = names.Select(name => GetJobAsync(JobName.Parse(name), cancellationToken)).ToArray();

            var jobs = await Task.WhenAll<Job?>(tasks);

            return jobs.WhereNotNull().ToArray();
        }

        /// <summary>
        /// Performs a "raw" search. Automatically sets the parent tenant and sets the request metadata to allow missing Ids.
        /// </summary>
        /// <param name="request">The search request</param>
        /// <returns>A response</returns>
        public async Task<SearchJobsResponse> SearchJobsAsync(SearchJobsRequest request, CancellationToken cancellationToken = default)
        {
            var jobServiceClient = await clientBuilderService.GetJobServiceClientAsync(cancellationToken);

            if (string.IsNullOrEmpty(request.Parent))
            {
                request.ParentAsTenantName = config.Value.TenantName;
            }

            request.RequestMetadata ??= new RequestMetadata()
            {
                AllowMissingIds = true
            };

            var callSettings = CallSettings.FromCancellationToken(cancellationToken);

            return jobServiceClient.SearchJobs(request, callSettings);
        }

        /// <summary>
        /// Performs a "raw" list jobs request. Automatically sets the parent tenant if missing.
        /// </summary>
        /// <param name="request">The list request</param>
        /// <returns>A paged set of jobs</returns>
        public async Task<PagedAsyncEnumerable<ListJobsResponse, Job>> ListJobsAsync(ListJobsRequest request, CancellationToken cancellationToken = default)
        {
            var jobServiceClient = await clientBuilderService.GetJobServiceClientAsync(cancellationToken);

            if (string.IsNullOrEmpty(request.Parent))
            {
                request.ParentAsTenantName = config.Value.TenantName;
            }

            var callSettings = CallSettings.FromCancellationToken(cancellationToken);

            var response = jobServiceClient.ListJobsAsync(request, callSettings);

            return response;
        }

        /// <summary>
        /// Gets all jobs for the specificed company. This can be an intensive operation if the company has a lot of jobs.
        /// </summary>
        /// <param name="companyName">The company name identifier</param>
        /// <param name="jobView">The breadth of fields returned</param>
        /// <returns>A list of jobs</returns>
        public async Task<List<Job>> GetAllJobsForCompanyAsync(CompanyName companyName, JobView jobView = JobView.Unspecified, CancellationToken cancellationToken = default)
        {
            var request = new ListJobsRequest()
            {
                ParentAsTenantName = config.Value.TenantName,
                JobView = jobView,
                Filter = $"companyName=\"{companyName}\""
            };

            var response = await ListJobsAsync(request, cancellationToken);

            var jobs = await response.ToListAsync(cancellationToken: cancellationToken);

            logger.LogDebug("GTS: Get all jobs for company {company} returned {count} jobs", companyName, jobs.Count);

            return jobs;
        }

        /// <summary>
        /// Gets all jobs for the default company in this tenant. This can be an intensive operation if the company has a lot of jobs.
        /// </summary>
        /// <param name="jobView">The breadth of fields returned</param>
        /// <returns>A list of jobs</returns>
        public async Task<List<Job>> GetAllJobsForDefaultCompanyAsync(JobView jobView = JobView.Unspecified, CancellationToken cancellationToken = default)
        {
            var company = await companyService.GetDefaultCompanyAsync(cancellationToken: cancellationToken);

            return await GetAllJobsForCompanyAsync(company.CompanyName, jobView, cancellationToken);
        }

        /// <summary>
        /// Gets all jobs across ALL companies in the tenant. This is a very HEAVY call so only call when needed and consider minimising the <see cref="JobView"/>.
        /// </summary>
        /// <param name="jobView">The breadth of fields returned</param>
        /// <returns>A list of jobs</returns>
        public async Task<List<Job>> GetAllJobsAsync(JobView jobView = JobView.Unspecified, CancellationToken cancellationToken = default)
        {
            var companiesResponse = await companyService.ListCompaniesInDefaultTenantAsync(cancellationToken: cancellationToken);

            var tasks = companiesResponse.Select(r => GetAllJobsForCompanyAsync(r.CompanyName, jobView, cancellationToken)).ToList();

            await Task.WhenAll(tasks);

            return tasks.SelectMany(x => x.Result).ToList();
        }
    }
}
