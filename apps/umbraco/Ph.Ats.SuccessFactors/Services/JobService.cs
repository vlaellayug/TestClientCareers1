using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.HttpRest;
using Ph.Ats.SuccessFactors.Models;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Service that retrieves jobs from the SuccessFactors recruiting OData API
    /// </summary>
    /// <remarks>
    /// See https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/jobrequisition?locale=en-US
    /// </remarks>
    public sealed class JobService : SapRestServiceBase, IJobJsonService, IAtsConfigService, IRawAtsResponseService, ISuccessFactorsApplicationJobService
    {
        private readonly Dictionary<string, StringValues> query;
        private readonly bool requireActiveExternalPosting;
        private const string JobRequisitionEndpoint = "JobRequisition";
        // Posting nav property + minimal posting fields. Added to $expand/$select when posting
        // filtering is enabled so the post-filter can read postingStatus, boardId, postEndDate.
        private const string PostingsExpand = "jobReqPostings";
        private static readonly string[] PostingsSelect =
        [
            "jobReqPostings/jobPostingId",
            "jobReqPostings/boardId",
            "jobReqPostings/postingStatus",
            "jobReqPostings/postStartDate",
            "jobReqPostings/postEndDate"
        ];

        public JobService(SuccessFactorsRestClient restClient, IOptions<SuccessFactorsConfig> config, ILogger<JobService> logger, IImportHubClientService hubClientService)
        : base(restClient, config, hubClientService, logger)
        {
            requireActiveExternalPosting = config.Value.RequireActiveExternalPosting;

            query = new Dictionary<string, StringValues>
            {
                { "$expand",  AugmentExpandForPostings(config.Value.Expand) },
                { "$filter",  config.Value.Filter },
                { "$select",  AugmentSelectForPostings(config.Value.Select) },
                { "customPageSize", MaxPageSize.ToString() },
            };
        }

        /// <summary>
        /// Gets all requisitions by iterating over all pages.
        /// When <see cref="SuccessFactorsConfig.RequireActiveExternalPosting"/> is enabled
        /// (default), requisitions without a currently-active external posting are dropped.
        /// </summary>
        /// <returns>A list of requisitions (which could be empty)</returns>
        public async Task<List<JobRequisition>> GetAllJobsAsync(CancellationToken cancellationToken = default)
        {
            var jobs = await GetAllPagesAsync<JobRequisitionResponse, JobRequisition>(JobRequisitionEndpoint, this.query, cancellationToken);
            return FilterByActivePosting(jobs);
        }

        /// <summary>
        /// Gets a single page of jobs.
        /// Posting-state filtering does NOT apply here so paged callers see the raw upstream
        /// page boundary; use <see cref="GetAllJobsAsync"/> if you want the filtered set.
        /// </summary>
        /// <param name="skiptoken">Optional skip token to denote the page to fetch</param>
        /// <returns>A response containing the jobs</returns>
        public Task<ResponseWrapper<JobRequisitionResponse>> GetJobsPageAsync(string? skiptoken = null, CancellationToken cancellationToken = default)
        {
            return GetPageAsync<JobRequisitionResponse>(JobRequisitionEndpoint, this.query, skiptoken, cancellationToken);
        }

        private List<JobRequisition> FilterByActivePosting(List<JobRequisition> jobs)
        {
            if (!requireActiveExternalPosting || jobs.Count == 0) return jobs;

            var now = DateTime.UtcNow;
            var filtered = new List<JobRequisition>(jobs.Count);
            var dropped = 0;
            foreach (var job in jobs)
            {
                if (job.HasActiveExternalPosting(now))
                {
                    filtered.Add(job);
                }
                else
                {
                    dropped++;
                }
            }

            if (dropped > 0)
            {
                logger.LogInformation(
                    "SuccessFactors job list: dropped {DroppedCount} of {TotalCount} requisitions with no active external posting.",
                    dropped, jobs.Count);
            }

            return filtered;
        }

        private static StringValues AugmentExpandForPostings(string? configuredExpand)
        {
            return MergeCommaList(configuredExpand, [PostingsExpand]);
        }

        private static StringValues AugmentSelectForPostings(string? configuredSelect)
        {
            // Posting fields are only required when an explicit $select is set — without $select
            // SAP returns all properties so no augmentation is needed. With $select, omitting these
            // fields would null out the postings on the deserialised model.
            if (string.IsNullOrWhiteSpace(configuredSelect)) return configuredSelect;

            return MergeCommaList(configuredSelect, PostingsSelect);
        }

        private static string MergeCommaList(string? existing, IEnumerable<string> additions)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(existing))
            {
                foreach (var part in existing.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    set.Add(part);
                }
            }

            foreach (var addition in additions)
            {
                set.Add(addition);
            }

            return string.Join(",", set);
        }

        /// <summary>
        /// Gets the screening questions for a job
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <returns>A screening question response</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public Task<ResponseWrapper<JobScreeningResponse>> GetJobScreeningQuestions(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id), "The job ID to fetch questions for cannot be null or empty");

            var query = new Dictionary<string, StringValues>
            {
                { "$expand",  "jobReqScreeningQuestions/choices" },
                { "$filter",  "deleted eq 0" },
                { "$select",  "jobReqId,jobReqScreeningQuestions" },
            };

            var response = this.restClient.Get<JobScreeningResponse>(BuildJobRequisitionEndpoint(id), query, cancellationToken: cancellationToken);

            return response;
        }

        /// <summary>
        /// Gets a single requisition with the fields needed by the generic application source.
        /// </summary>
        public Task<ResponseWrapper<SapODataSingleResponse<JobRequisition>>> GetJobDetailAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            var query = new Dictionary<string, StringValues>
            {
                { "$expand", config.Expand },
                { "$select", MergeSelectFields(config.Select, "jobReqId", "jobCode", "country", "defaultLanguage", "appTemplateId", "templateId", "templateName", "jobReqLocale", "location_objlist", "location_objlist/value", "location_objlist/value/addressNavDEFLT") }
            };

            return restClient.Get<SapODataSingleResponse<JobRequisition>>(BuildJobRequisitionEndpoint(id), query, includeJson: true, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Gets the configuration as JSON
        /// </summary>
        /// <returns></returns>
        public string GetConfigJson()
        {
            return JsonSerializer.Serialize(config);
        }

        /// <summary>
        /// Returns true, as we do
        /// </summary>
        public bool SupportsJobJson => true;

        /// <summary>
        /// Gets the API endpoint
        /// </summary>
        public string EndpointUrl => config.ApiBaseUri.ToString();

        /// <summary>
        /// Gets the User or identifier for the API
        /// </summary>
        public string Username => config.AuthType + ": " + (config.BasicAuth.Username ?? config.OAuth.CompanyId ?? config.ServiceName);

        /// <summary>
        /// ATS supports a "raw" dowload of data
        /// </summary>
        public bool SupportsRawResponse => true;

        /// <summary>
        /// Gets the raw JSON from SuccessFactors
        /// </summary>
        public async Task<IActionResult> GetRawAtsResponse(CancellationToken cancellationToken = default)
        {
            var response = await restClient.Get<JobRequisitionResponse>(JobRequisitionEndpoint);

            if (response.Success)
            {
                var bytes = Encoding.UTF8.GetBytes(response.Json ?? string.Empty);
                var result = new FileContentResult(bytes, "application/json")
                {
                    FileDownloadName = "SuccessFactors_Jobs.json"
                };

                return result;
            }
            else
            {
                throw new InvalidOperationException(response.ErrorMessage);
            }
        }

        /// <summary>
        /// Gets a single job by ID
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <returns>JSON</returns>
        public async Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "$expand",  config.Expand },
                { "$select",  config.Select },
            };

            var response = await restClient.Get<JobRequisitionResponse>(BuildJobRequisitionEndpoint(id), qs, includeJson: true, cancellationToken: cancellationToken);

            if (response.Success)
            {
                return response.Json ?? "{}";
            }
            else
            {
                return "{}";
            }
        }

        // We can support a very basic job search
        public bool SupportsJobSearch => true;

        /// <summary>
        /// Searches for jobs in SuccessFactors. This is a very basic search and only supports ID, Reference or Keyword.
        /// </summary>
        /// <param name="id">The jobReqId</param>
        /// <param name="reference">The jobReqLocalId</param>
        /// <param name="keyword">Basic keyword search within title</param>
        /// <returns>Up to 1000 jobs</returns>
        async Task<DataResponse<AtsJob>> IJobJsonService.SearchJobsAsync(string? id, string? reference, string? keyword, CancellationToken cancellationToken)
        {
            var qs = CreateBaseODataQuery();

            // Override the global config.Filter with our specific search filters
            if (!string.IsNullOrEmpty(id))
            {
                qs["$filter"] = BuildEqualityFilter("jobReqId", id);
            }
            else if (!string.IsNullOrEmpty(reference))
            {
                qs["$filter"] = BuildEqualityFilter("jobCode", reference, treatAsString: true);
            }
            else if (!string.IsNullOrEmpty(keyword))
            {
                // Remove $filter if we are using $search, or keep it depending on SAP's specific OData rules
                qs.Remove("$filter");
                qs["$search"] = keyword;
            }
            else
            {
                return new DataResponse<AtsJob> { Alerts = { new AlertModel(AlertType.Danger, "No search criteria provided!") } };
            }

            var response = await restClient.Get<JobRequisitionResponse>(JobRequisitionEndpoint, qs, cancellationToken: cancellationToken);

            DataResponse <AtsJob> dataResponse = new();

            if (!response.Success)
            {
                dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, $"Failed to fetch jobs from SuccessFactors API: {response.ErrorMessage}"));
            }
            else
            {
                dataResponse.Data = response.Model?.Data?.Results.Select(static dataResponse => new AtsJob
                {
                    Id = dataResponse.JobReqId,
                    Title = dataResponse.JobReqLocales.Results?.FirstOrDefault()?.JobTitle ?? "[No Title]",
                    Reference = dataResponse.JobCode ?? string.Empty,
                    Created = dataResponse.CreatedDateTime,
                    Updated = dataResponse.LastModifiedDateTime,
                    Status = dataResponse.Status,
                    Visibility = dataResponse.Deleted,
                    Location = dataResponse.Locations?.Results?.FirstOrDefault()?.Value?.ToString()
                }).ToList();
            }

            return dataResponse;
        }

        /// <summary>
        /// Centralizes the creation of the standard OData query so we aren't repeating it.
        /// </summary>
        private Dictionary<string, StringValues> CreateBaseODataQuery()
        {
            var query = new Dictionary<string, StringValues>();

            if (!string.IsNullOrWhiteSpace(config.Expand)) query["$expand"] = config.Expand;
            if (!string.IsNullOrWhiteSpace(config.Select)) query["$select"] = config.Select;
            // Note: We only apply the global config filter if one exists.
            if (!string.IsNullOrWhiteSpace(config.Filter)) query["$filter"] = config.Filter;

            query["customPageSize"] = MaxPageSize.ToString();

            return query;
        }

        private static string BuildJobRequisitionEndpoint(string id)
        {
            return $"{JobRequisitionEndpoint}({FormatODataKey(id)})";
        }

        private static string BuildEqualityFilter(string fieldName, string value, bool treatAsString = false)
        {
            if (!treatAsString && long.TryParse(value, out _))
            {
                return $"{fieldName} eq {value}";
            }

            return $"{fieldName} eq '{EscapeODataString(value)}'";
        }

        private static string MergeSelectFields(string? configuredSelect, params string[] requiredFields)
        {
            var fields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(configuredSelect))
            {
                foreach (var field in configuredSelect.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    fields.Add(field);
                }
            }

            foreach (var field in requiredFields)
            {
                fields.Add(field);
            }

            return string.Join(",", fields);
        }
    }
}


