using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Services
{
    public abstract class JobSaveCookieServiceBase : IJobSaveService
    {
        protected readonly HttpRequest? request;
        protected readonly HttpResponse? response;
        private HashSet<string>? _internalSavedJobIds;

        public const int MaxSaveJobs = 30;
        private const int CookieExpiryInDays = 7;
        protected const string SavedJobsCookieName = JobAliases.Cookie.SavedJobsCookie;
        protected IValidIdentifierService validIdentifierService;

        public JobSaveCookieServiceBase(IHttpContextAccessor httpContextAccessor, IValidIdentifierService validIdentifierService)
        {
            this.request = httpContextAccessor.HttpContext?.Request;
            this.response = httpContextAccessor.HttpContext?.Response;
            this.validIdentifierService = validIdentifierService;
        }

        /// <summary>
        /// Gets or initializes the internal set of saved job IDs.
        /// </summary>
        /// <returns>A hashet of Ids</returns>
        protected HashSet<string> GetOrInitializeInternalSet()
        {
            if (_internalSavedJobIds == null && this.request != null)
            {
                // Use OrdinalIgnoreCase for case-insensitive comparison, or Ordinal for case-sensitive
                var loadedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (this.request.Cookies.TryGetValue(JobAliases.Cookie.SavedJobsCookie, out var cookieValue) && !string.IsNullOrWhiteSpace(cookieValue))
                {
                    // Split, validate, ensure distinctness (automatic with HashSet), and apply limit
                    var potentialIds = cookieValue.Split(',').Where(validIdentifierService.IsValidIdentifier).Distinct(StringComparer.OrdinalIgnoreCase);

                    // Apply TakeLast *after* filtering and initial distinct check
                    var finalIds = potentialIds.TakeLast(MaxSaveJobs);

                    // Populate the HashSet with the final list
                    // Re-create the HashSet here based on the filtered/limited IDs
                    loadedIds = new HashSet<string>(finalIds, StringComparer.OrdinalIgnoreCase);
                }
                _internalSavedJobIds = loadedIds;
            }
            // Ensure we always return a set, even if empty and couldn't be loaded
            _internalSavedJobIds ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            return _internalSavedJobIds;
        }

        /// <summary>
        /// Gets the IDs of all saved Job identifiers as an IEnumerable.
        /// </summary>
        /// <returns>An IEnumerable of Job IDs</returns>
        public virtual HashSet<string> GetSavedJobIds()
        {
            // Ensure the internal set is loaded/initialized and return it.
            return GetOrInitializeInternalSet();
        }

        /// <summary>
        /// Updates the saved jobs cookie with the list of supplied job Ids.
        /// </summary>
        /// <param name="jobIdsToSave">The Ids of the jobs to save</param>
        /// <returns>A total count of the distinct saved jobs after update</returns>
        public virtual int UpdateSavedJobs(IEnumerable<string> jobIdsToSave)
        {
            // Ensure input is not null, filter, apply distinctness and limit.
            var validDistinctLimitedIds = (jobIdsToSave ?? [])
                .Where(AzureDocumentHelper.IsValidAzureKey)
                .Distinct(StringComparer.OrdinalIgnoreCase) // Ensure distinctness based on comparer
                .TakeLast(MaxSaveJobs); // Apply limit

            // Create the final set to be saved and cached internally
            // This replaces the existing internal cache with the new state
            _internalSavedJobIds = new HashSet<string>(validDistinctLimitedIds, StringComparer.OrdinalIgnoreCase);

            string savedJobsCsv = GetSavedJobCsv(_internalSavedJobIds); // Generate CSV from the final set

            if (this.response != null)
            {
                var options = new CookieOptions()
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTimeOffset.UtcNow.AddDays(CookieExpiryInDays)
                };

                response.Cookies.Append(SavedJobsCookieName, savedJobsCsv, options);
            }

            return _internalSavedJobIds.Count;
        }

        /// <summary>
        /// Synchronises the saved job IDs so we only have valid ones (that exist)
        /// </summary>
        /// <returns></returns>
        public virtual async Task SynchroniseSavedJobsAsync(CancellationToken cancellationToken = default)
        {
            // Get the full job objects (implementation specific)
            var actualSavedJobs = await this.GetSavedJobsAsync(cancellationToken); // Returns AzureJobResult[]

            // Extract only the IDs of jobs that were confirmed to exist
            var existingIds = actualSavedJobs.Select(x => x.Id);

            // Update the cookie and internal cache with only the IDs that actually exist
            UpdateSavedJobs(existingIds);
        }

        /// <summary>
        /// Removes all saved jobs from the cookie and internal cache.
        /// </summary>
        public virtual void RemoveAllSavedJobs()
        {
            // Update with an empty list, which clears the internal cache and the cookie
            UpdateSavedJobs([]);
        }

        /// <summary>
        /// Removes a saved Job from the saved jobs.
        /// </summary>
        /// <param name="id">The Id of the job to remove</param>
        /// <returns>A total count of saved jobs after removal</returns>
        public virtual int RemoveSavedJob(string id)
        {
            // Ensure the internal set is loaded
            var currentIds = GetOrInitializeInternalSet();

            if (string.IsNullOrWhiteSpace(id) || !validIdentifierService.IsValidIdentifier(id))
            {
                return currentIds.Count; // No change, return the current count
            }

            // Remove from the HashSet (efficient)
            currentIds.Remove(id); // HashSet.Remove ignores if item not found

            // Update the cookie with the modified set
            return UpdateSavedJobs(currentIds);
        }

        /// <summary>
        /// Gets whether there are any saved jobs.
        /// </summary>
        public virtual bool HasSavedJobs => GetOrInitializeInternalSet().Count > 0;

        /// <summary>
        /// Gets a list of the saved Job objects asynchronously.
        /// </summary>
        public abstract Task<AzureJobResult[]> GetSavedJobsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets whether a job with the given Id has been saved.
        /// </summary>
        /// <param name="id">The Id of the job</param>
        /// <returns>True if the job is saved; otherwise false</returns>
        public bool JobIsSaved(string id)
        {
            // Use the HashSet's efficient Contains method
            return GetOrInitializeInternalSet().Contains(id);
        }

        /// <summary>
        /// Converts a list of saved Job Ids to a CSV string.
        /// </summary>
        private static string GetSavedJobCsv(IEnumerable<string> savedJobIds)
        {
            return string.Join(",", savedJobIds ?? []);
        }
    }
}