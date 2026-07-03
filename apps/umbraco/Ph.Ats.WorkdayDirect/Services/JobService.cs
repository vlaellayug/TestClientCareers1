using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Rest.Models.Report.JobPostingSupplementary;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Gets the consolidated job data from Workday, combining requisitions and postings and other related data.
    /// </summary>
    public sealed class JobService : IJobService, IJobJsonService
    {
        private readonly IWorkdayIntegrationsService integrationsService;
        private readonly IWorkdayRecruitingService recruitingService;
        private readonly IWorkdayHumanResourcesService humanResourcesService;
        private readonly IQuestionnaireService questionnaireService;
        private readonly IJobPostingSupplementaryService jobPostingSupplementaryService;
        private readonly WorkdayConfig config;
        private readonly ILogger<JobService> logger;
        private readonly IImportHubClientService hubClientService;

        private static readonly JsonSerializerOptions IndentedJsonSerializationOptions = new() { WriteIndented = true };

        public JobService(IWorkdayIntegrationsService integrationsService, IWorkdayRecruitingService recruitingService, IWorkdayHumanResourcesService humanResourcesService, IQuestionnaireService questionnaireService,
            IJobPostingSupplementaryService jobPostingSupplementaryService, IOptions<WorkdayConfig> config, ILogger<JobService> logger, IImportHubClientService hubClientService)
        {
            this.integrationsService = integrationsService;
            this.recruitingService = recruitingService;
            this.humanResourcesService = humanResourcesService;
            this.questionnaireService = questionnaireService;
            this.jobPostingSupplementaryService = jobPostingSupplementaryService;
            this.config = config.Value;
            this.logger = logger;
            this.hubClientService = hubClientService;
        }

        /// <summary>
        /// Fetches all jobs for ALL configured languages in parallel and groups them by Job Reference.
        /// </summary>
        /// <summary>
        /// Fetches all jobs for ALL configured languages in parallel and groups them by Job Reference.
        /// Implements "Graceful Degradation": if a secondary language fails, we log it and continue. 
        /// If the default language fails, we abort.
        /// </summary>
        public async Task<DataResponse<WorkdayJobGroup>> GetAllJobsGroupedByLanguageAsync(CancellationToken cancellationToken = default)
        {
            DataResponse<WorkdayJobGroup> response = new();
            var groupedJobs = new Dictionary<string, WorkdayJobGroup>(StringComparer.OrdinalIgnoreCase);

            try
            {
                // 1. Identify all languages to fetch
                var languagesToFetch = config.GetLanguages();
                if (languagesToFetch.Count == 0)
                {
                    languagesToFetch.Add(config.DefaultLanguageCode);
                }

                await logger.LiveLogInfoAsync(hubClientService, $"Starting parallel fetch for: {string.Join(", ", languagesToFetch)}");

                // 2. Execute requests in parallel
                var tasks = languagesToFetch.Select(async langCode =>
                {
                    // GetAllJobsAsync swallows exceptions and returns them as Alerts in the response object
                    var result = await GetAllJobsAsync(langCode, cancellationToken);
                    return new { Language = langCode, Result = result };
                });

                var results = await Task.WhenAll(tasks);

                // 3. Process results
                foreach (var item in results)
                {
                    bool isDefaultLang = item.Language.Equals(config.DefaultLanguageCode, StringComparison.OrdinalIgnoreCase);
                    bool hasData = item.Result.Data != null && item.Result.Data.Count > 0;

                    // --- ERROR HANDLING STRATEGY ---

                    if (!hasData)
                    {
                        // Extract the specific error message from the inner alerts if available
                        string errorDetails = item.Result.Alerts.FirstOrDefault(a => a.AlertType == AlertType.Danger)?.Message
                                              ?? "Unknown error (No data returned)";

                        if (isDefaultLang)
                        {
                            // CRITICAL: The default language failed. We cannot build a valid content tree.
                            logger.LogError("CRITICAL FAILURE: Default language '{Lang}' failed to return jobs. Aborting sync. Error: {Error}", item.Language, errorDetails);
                            throw new InvalidOperationException($"Critical Sync Failure: Default language '{item.Language}' returned no jobs. Reason: {errorDetails}");
                        }
                        else
                        {
                            // NON-CRITICAL: A secondary language failed. Log warning and skip.
                            logger.LogWarning("PARTIAL FAILURE: Language '{Lang}' failed. Continuing without this translation. Error: {Error}", item.Language, errorDetails);

                            // Add a warning alert to the final response so the admin knows translation is missing
                            response.Alerts.Add(new AlertModel(AlertType.Warning, $"Partial Failure: Could not fetch data for '{item.Language}'. Jobs will be missing this translation. Reason: {errorDetails}"));
                            continue;
                        }
                    }

                    // --- SUCCESS PROCESSING ---

                    // Propagate non-critical info/warnings to the main log
                    if (item.Result.Alerts.Count != 0)
                    {
                        response.Alerts.AddRange(item.Result.Alerts.Where(a => a.AlertType != AlertType.Danger));
                    }

                    foreach (var job in item.Result.Data!)
                    {
                        // Create group if missing
                        if (!groupedJobs.TryGetValue(job.Reference, out var group))
                        {
                            // We only create new groups based on data we have. 
                            // Ideally, the default language runs first or we fill holes later.
                            group = new WorkdayJobGroup
                            {
                                Id = job.Id,
                                Reference = job.Reference,
                                Title = job.Title,
                            };
                            groupedJobs[job.Reference] = group;
                        }

                        // Add the specific language version
                        group.Jobs[item.Language] = job;

                        // Priority Logic: Ensure top-level metadata matches the Default Language
                        if (isDefaultLang)
                        {
                            group.Title = job.Title;
                            group.Id = job.Id;
                        }
                    }
                }

                // Final Sanity Check: If we somehow processed results but have 0 groups (e.g. empty arrays returned), warn the user.
                if (groupedJobs.Count == 0)
                {
                    response.Alerts.Add(new AlertModel(AlertType.Warning, "Workday returned success codes, but 0 jobs were found across all languages."));
                }

                response.Data = groupedJobs.Values.ToList();

                await logger.LiveLogSuccessAsync(hubClientService, $"Grouped fetch complete. Total Jobs: {response.Data.Count}");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Fatal error grouping jobs by language.");
                // This catches the 'throw' from the Critical Failure block above
                response.Alerts.Add(new AlertModel(AlertType.Danger, $"Sync Aborted: {ex.Message}"));
            }

            return response;
        }

        /// <summary>
        /// This retrieves all open, external jobs from Workday, combining job requisitions and job postings and other related data.
        /// </summary>
        /// <returns></returns>
        public async Task<DataResponse<WorkdayJob>> GetAllJobsAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            DataResponse<WorkdayJob> result = new();
            string langLog = languageCode ?? "Default";

            try
            {
                var timeTypesTask = integrationsService.GetAllReferencesAsync("Position_Time_Type_ID", countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);
                var employeeTypesTask = integrationsService.GetAllReferencesAsync("Employee_Type_ID", countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);
                var workerTypesTask = integrationsService.GetAllReferencesAsync("Worker_Type_ID", countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);
                var contractTypesTask = integrationsService.GetAllReferencesAsync("Employee_Contract_Type_ID", countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);
                var remoteTypesTask = integrationsService.GetAllReferencesAsync("Job_Requisition_Remote_Type_ID", countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);
                var organizationsTask = integrationsService.GetAllReferencesAsync("Organization_Reference_ID", countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);
                var companiesTask = integrationsService.GetAllReferencesAsync("Company_Reference_ID", countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);
                var companesationPlansTask = integrationsService.GetAllReferencesAsync("Compensation_Plan_ID", countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);

                var jobFamilyGroupsTask = humanResourcesService.GetAllJobFamilyGroupsAsync(languageCode: languageCode, cancellationToken: cancellationToken);
                var locationsTask = humanResourcesService.GetAllLocationsAsync(languageCode: languageCode, cancellationToken: cancellationToken);

                var jobRequisitionsTask = recruitingService.GetAllRequisitionsAsync(countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);
                var evergeenRequisitionsTask = recruitingService.GetEvergreenRequisitionsAsync(countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);
                var jobPostingsTask = recruitingService.GetAllJobPostingsAsync(countPerPage: SoapServiceBase.DefaultPageSize, languageCode: languageCode, cancellationToken: cancellationToken);

                var questionnairesTask = questionnaireService.GetQuestionnairesReportAsync(languageCode: languageCode, cancellationToken: cancellationToken);

                // Supplementary RaaS report - we don't cache this since it is only consumed once per import run.
                var supplementaryTask = jobPostingSupplementaryService.GetReportAsync(languageCode: languageCode, useCache: false, cancellationToken: cancellationToken);

                await logger.LiveLogInfoAsync(hubClientService, $"About to fetch and combine all job data from Workday ({langLog})...");

                await Task.WhenAll(
                    timeTypesTask,
                    employeeTypesTask,
                    workerTypesTask,
                    contractTypesTask,
                    remoteTypesTask,
                    organizationsTask,
                    companiesTask,
                    companesationPlansTask,
                    jobFamilyGroupsTask,
                    locationsTask,
                    jobRequisitionsTask,
                    evergeenRequisitionsTask,
                    jobPostingsTask,
                    questionnairesTask,
                    supplementaryTask
                );

                List<WorkdayJobFamilyGroup> jobFamilyGroups = await jobFamilyGroupsTask;
                var timeTypes = await timeTypesTask;
                var employeeTypes = await employeeTypesTask;
                var workerTypes = await workerTypesTask;
                var contractTypes = await contractTypesTask;
                var remoteTypes = await remoteTypesTask;
                var organizations = await organizationsTask;
                var companies = await companiesTask;
                var locations = await locationsTask;
                var compensationPlans = await companesationPlansTask;
                List<WorkdayJob> jobRequisitions = await jobRequisitionsTask;
                List<WorkdayJob> evergreenRequisitions = await evergeenRequisitionsTask;
                List<WorkdayPosting> jobPostings = await jobPostingsTask;
                var questionnaires = await questionnairesTask;
                JobPostingSupplementaryReport? supplementaryReport = null;
                try
                {
                    supplementaryReport = await supplementaryTask;
                }
                catch (Exception ex)
                {
                    // Supplementary data is non-critical - log and continue without it. The job import must
                    // not fail because of an optional RaaS report.
                    logger.LogWarning(ex, "Workday: Failed to fetch supplementary RaaS report ({Lang}). Continuing without supplementary enrichment.", langLog);
                    var alert = new AlertModel(AlertType.Warning, $"Failed to fetch supplementary RaaS data for '{langLog}'. Brand, Travel, Licensing, DrugTesting and PayRange will be missing. Reason: {ex.Message}");
                    result.Alerts.Add(alert);
                }

                jobRequisitions.AddRange(evergreenRequisitions); // combine evergreen and normal requisitions

                // Avoid collisions when creating the lookup (just in case refs overlap)
                jobRequisitions = jobRequisitions.GroupBy(j => j.Reference, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();

                // Create dictionarys for fast lookups...
                var jobRequisitionsLookup = jobRequisitions.ToDictionary(jr => jr.Reference);
                var timeTypesLookup = timeTypes.ToDictionary(tt => tt.Reference.Id);
                var employeeTypesLookup = employeeTypes.ToDictionary(et => et.Reference.Id);
                var workerTypesLookup = workerTypes.ToDictionary(wt => wt.Reference.Id);
                var contractTypesLookup = contractTypes.ToDictionary(ct => ct.Reference.Id);
                var locationsLookup = locations.ToDictionary(l => l.Id);
                var jobFamilyGroupsLookup = jobFamilyGroups.ToDictionary(jfg => jfg.GroupId);
                var jobFamilyLookup = jobFamilyGroups.SelectMany(jfg => jfg.JobFamilies).ToDictionary(jf => jf.Id);
                var remoteTypesLookup = remoteTypes.ToDictionary(rt => rt.Reference.Id);
                var organizationsLookup = organizations.ToDictionary(o => o.Reference.Id);
                var companiesLookup = companies.ToDictionary(c => c.Reference.Id);
                var compensationPlansLookup = compensationPlans.ToDictionary(cp => cp.Reference.Id);

                // Build a lookup keyed by Job_Req_ID (matches WorkdayJob.Reference) for O(1) join with the
                // supplementary RaaS data. Case-insensitive to be defensive about ATS formatting.
                Dictionary<string, JobPostingSupplementaryEntry> supplementaryLookup;
                if (supplementaryReport?.Entries.Count > 0)
                {
                    supplementaryLookup = supplementaryReport.Entries
                        .Where(e => !string.IsNullOrWhiteSpace(e.JobRequisitionGroup?.JobReqId))
                        .GroupBy(e => e.JobRequisitionGroup.JobReqId, StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
                }
                else
                {
                    supplementaryLookup = new Dictionary<string, JobPostingSupplementaryEntry>(StringComparer.OrdinalIgnoreCase);
                }

                await logger.LiveLogInfoAsync(hubClientService, $"About to combine job data ({langLog})...");

                var jobsToReturn = new List<WorkdayJob>();

                await logger.LiveLogSuccessAsync(hubClientService, $"Fetched Workday data successfully ({langLog}). Reqs: {jobRequisitions.Count}, Postings: {jobPostings.Count}, Locations: {locations.Count}");

                // iterate through the job postings and enhance them with the job requisitions and other data to create a complete job object
                // we use DistinctBy to ensure we only process each job posting once, as sometimes we have an external and global posting for the same job

                foreach (var jobPosting in jobPostings.DistinctBy(posting => posting.Reference))
                {
                    // Check if the job posting has a reference to a job requisition

                    if (jobRequisitionsLookup.TryGetValue(jobPosting.Reference, out WorkdayJob? jobRequisition))
                    {
                        // Enhance the job requisition with additional data from the integrations service

                        jobRequisition.LanguageCode = languageCode;

                        if (jobRequisition.TimeType?.Id != null && timeTypesLookup.TryGetValue(jobRequisition.TimeType.Id, out WorkdayReference? timeType))
                        {
                            jobRequisition.TimeType.Description = (timeType.DataDescriptor ?? timeType.Reference.Value).Trim();
                        }

                        // Employee Type comes from the job posting (Job_Type_Reference / Employee_Type_ID), not the
                        // requisition. Copy it onto the job, then upgrade the description from the lookup descriptor
                        // (e.g. "Temporary (inactive)") where one exists. The lookup is keyed by WID.
                        jobRequisition.EmployeeType = jobPosting.JobTypeReference;

                        if (jobRequisition.EmployeeType?.Id != null && employeeTypesLookup.TryGetValue(jobRequisition.EmployeeType.Id, out WorkdayReference? employeeType))
                        {
                            jobRequisition.EmployeeType.Description = (employeeType.DataDescriptor ?? employeeType.Reference.Value).Trim();
                        }

                        if (jobRequisition.WorkerType?.Id != null && workerTypesLookup.TryGetValue(jobRequisition.WorkerType.Id, out WorkdayReference? workerType))
                        {
                            jobRequisition.WorkerType.Description = (workerType.DataDescriptor ?? workerType.Reference.Value).Trim();
                        }

                        if (jobRequisition.ContractType?.Id != null && contractTypesLookup.TryGetValue(jobRequisition.ContractType.Id, out WorkdayReference? contractType))
                        {
                            jobRequisition.ContractType.Description = (contractType.DataDescriptor ?? contractType.Reference.Value).Trim();
                        }

                        if (jobRequisition.RemoteType != null && remoteTypesLookup.TryGetValue(jobRequisition.RemoteType.Id, out WorkdayReference? remoteType))
                        {
                            jobRequisition.RemoteType.Description = (remoteType.DataDescriptor ?? remoteType.Reference.Value).Trim();
                        }

                        if (jobRequisition.SupervisoryOrgReference?.Id != null && organizationsLookup.TryGetValue(jobRequisition.SupervisoryOrgReference.Id, out WorkdayReference? organization))
                        {
                            jobRequisition.SupervisoryOrgReference.Description = (organization.DataDescriptor ?? organization.Reference.Value).Trim();
                        }

                        if (jobRequisition.CompanyAssignmentReference?.Id != null && organizationsLookup.TryGetValue(jobRequisition.CompanyAssignmentReference.Id, out WorkdayReference? company))
                        {
                            jobRequisition.CompanyAssignmentReference.Description = (company.DataDescriptor ?? company.Reference.Value).Trim();
                        }

                        if (jobRequisition.PayPlan?.PayPlanReference?.Id != null && compensationPlansLookup.TryGetValue(jobRequisition.PayPlan.PayPlanReference.Id, out WorkdayReference? compensationPlan))
                        {
                            jobRequisition.PayPlan.Plan = (compensationPlan.DataDescriptor ?? compensationPlan.Reference.Value).Trim();
                        }

                        // Job Family Enhancements

                        if (jobPosting.JobFamilyGroupReference?.Id != null && jobFamilyGroupsLookup.TryGetValue(jobPosting.JobFamilyGroupReference.Id, out WorkdayJobFamilyGroup? jobFamilyGroup))
                        {
                            jobRequisition.JobFamilyGroup = jobFamilyGroup;
                        }

                        if (jobPosting.JobFamilyReference?.Id != null && jobFamilyLookup.TryGetValue(jobPosting.JobFamilyReference.Id, out WorkdayJobFamily? jobFamily))
                        {
                            jobRequisition.JobFamily = jobFamily;
                        }

                        // Add the full location details to the job requisition

                        if (jobRequisition.PrimaryLocation != null)
                        {
                            if (locationsLookup.TryGetValue(jobRequisition.PrimaryLocation.Id, out WorkdayLocation? location))
                            {
                                jobRequisition.Locations.Add(location);
                            }
                        }

                        if (jobRequisition.AdditionalLocations != null)
                        {
                            foreach (var additionalLocation in jobRequisition.AdditionalLocations)
                            {
                                if (locationsLookup.TryGetValue(additionalLocation.Id, out WorkdayLocation? location))
                                {
                                    jobRequisition.Locations.Add(location);
                                }
                            }
                        }

                        // Check if we want to copy data from the job posting to the job requisition

                        if (config.Mapping.PreferJobPostingData)
                        {
                            // If the job posting has a description, use it instead of the job requisition's description
                            if (!string.IsNullOrEmpty(jobPosting.Description))
                            {
                                jobRequisition.Description = jobPosting.Description.Trim();
                            }

                            // If the job posting has a title, use it instead of the job requisition's title
                            if (!string.IsNullOrEmpty(jobPosting.Title))
                            {
                                jobRequisition.Title = jobPosting.Title.Trim();
                            }

                            // If the job posting has a start date, use it instead of the job requisition's start date
                            if (jobPosting.PostingStartDate.HasValue)
                            {
                                jobRequisition.StartDate = jobPosting.PostingStartDate.Value;
                            }
                        }

                        if (questionnaires != null && questionnaires.Questionnaires?.Count > 0)
                        {
                            jobRequisition.ExternalQuestionnaireEntry = questionnaires.Questionnaires.FirstOrDefault(q => q.QuestionnaireID == jobRequisition.ExternalQuestionnaireReference?.Id);
                            jobRequisition.ExternalSecondaryQuestionnaireEntry = questionnaires.Questionnaires.FirstOrDefault(q => q.QuestionnaireID == jobRequisition.ExternalSecondaryQuestionnaireReference?.Id);
                        }

                        // Supplementary RaaS enrichment (Brand, Travel, Licensing, DrugTesting, PayRangeCurrency).
                        // Localised: Brand label, Travel label. Non-localised: Licensing, DrugTesting bools.
                        if (supplementaryLookup.TryGetValue(jobRequisition.Reference, out var supplementaryEntry))
                        {
                            ApplySupplementaryData(jobRequisition, supplementaryEntry);
                        }

                        // get other fields from the job posting

                        jobRequisition.ExternalUrl = jobPosting.ExternalUrl?.Trim();
                        jobRequisition.ApplicationUrl = jobPosting.ExternalApplyUrl?.Trim();

                        jobsToReturn.Add(jobRequisition);
                    }
                    else
                    {
                        logger.LogWarning("Workday: Job posting {JobPostingReference} ({id}) does not have a matching job requisition so skipping.", jobPosting.Reference, jobPosting.Id);
                        var alert = new AlertModel(AlertType.Warning, $"Job posting {jobPosting.Reference} ({jobPosting.Id}) does not have a matching job requisition so skipping.");
                        await hubClientService.LiveLogAsync(alert);
                        result.Alerts.Add(alert);
                    }
                }

                result.Data = jobsToReturn;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Workday: A fatal error occurred while getting all jobs from Workday....");
                var alert = new AlertModel(AlertType.Danger, $"An error occurred while getting all jobs from Workday: {ex.Message}");
                result.Alerts.Add(alert);
            }

            return result;
        }

        /// <summary>
        /// Applies fields from the Job Posting Supplementary RaaS report to a Workday job requisition when present
        /// </summary>
        private static void ApplySupplementaryData(WorkdayJob jobRequisition, JobPostingSupplementaryEntry supplementary)
        {
            // TODO: Process when relevant
        }

        public bool SupportsJobJson => true;

        /// <summary>
        /// Gets the job for a specific job reference ID eg. R-00015 or E-00001
        /// </summary>
        /// <param name="id">The reference</param>
        /// <returns>The job data or null if not found</returns>
        public async Task<WorkdayJob?> GetJobByIdAsync(string id, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            // 1. Define the primary and fallback actions based on the ID format.
            Func<Task<WorkdayJob?>> primaryCall;
            Func<Task<WorkdayJob?>> fallbackCall;

            // Pass languageCode to internal calls
            if (id.StartsWith("E-", StringComparison.OrdinalIgnoreCase))
            {
                primaryCall = () => this.recruitingService.GetEvergreenRequisitionByReferenceAsync(id, languageCode, cancellationToken);
                fallbackCall = () => this.recruitingService.GetRequisitionByReferenceAsync(id, languageCode, cancellationToken);
            }
            else
            {
                primaryCall = () => this.recruitingService.GetRequisitionByReferenceAsync(id, languageCode, cancellationToken);
                fallbackCall = () => this.recruitingService.GetEvergreenRequisitionByReferenceAsync(id, languageCode, cancellationToken);
            }

            WorkdayJob? job;

            try
            {
                job = await primaryCall();
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("Validation error", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    job = await fallbackCall();
                }
                catch (Exception)
                {
                    return null;
                }
            }
            catch (Exception)
            {
                return null;
            }

            return job;
        }

        /// <summary>
        /// Gets the job data as JSON for a specific job reference ID eg. R-00015 or E-00001
        /// </summary>
        public async Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default)
        {
            var job = await GetJobByIdAsync(id, languageCode: null, cancellationToken);

            return job != null ? JsonSerializer.Serialize(job, IndentedJsonSerializationOptions) : string.Empty;
        }

        public bool SupportsJobSearch => true;

        public async Task<DataResponse<AtsJob>> SearchJobsAsync(string? id = null, string? reference = null, string? keyword = null, CancellationToken cancellationToken = default)
        {
            DataResponse<AtsJob> response = new();

            if (!string.IsNullOrEmpty(keyword))
            {
                response.Alerts.Add(new AlertModel(AlertType.Danger, "Keyword search is not supported for Workday"));
                return response;
            }
            ;

            string searchId = id ?? reference ?? string.Empty;

            if (string.IsNullOrEmpty(searchId))
            {
                response.Alerts.Add(new AlertModel(AlertType.Danger, "Either Id or Reference must be supplied (either works)"));
                return response;
            }

            // We default to default language (null) for search, unless you want to expose language here too.
            // If the user needs to search specifically for a Spanish version, this method signature might need updating in the interface.
            var job = await GetJobByIdAsync(searchId, languageCode: null, cancellationToken);

            if (job == null)
            {
                response.Alerts.Add(new(AlertType.Warning, $"No matching job found for Id/Reference '{searchId}'"));
            }
            else
            {
                response.Data = [new AtsJob {
                    Id = job.Reference,
                    Reference = job.Id,
                    Title = job.Title, Status = job.Status.Value,
                    Created = job.StartDate, Location =
                    job.PrimaryLocation?.Value, Visibility =
                    job.Evergreen ? "Evergeen" : "Normal"
                }];
            }

            return response;
        }
    }
}