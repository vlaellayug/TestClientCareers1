using System.Globalization;
using Google.Cloud.Talent.V4;
using Google.Protobuf.WellKnownTypes;
using Google.Type;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.Gts.Api.Extensions;
using Ph.Gts.Api.Models;

namespace Ph.Gts.Api.Services
{
    /// <summary>
    /// Used to construct search queries for GTS
    /// </summary>
    /// <remarks>
    /// Use in conjunction with the <see cref="GtsSearchService"/> - see https://cloud.google.com/talent-solution/job-search/docs/reference/rest/v4/JobQuery
    /// </remarks>
    public sealed class GtsSearchBuilder
    {
        private readonly IOptions<GtsConfig> config;
        private readonly ILogger<GtsSearchBuilder> logger;

        private static readonly RequestMetadata RequestMetadataWithMissingIds = new() { AllowMissingIds = true };
        private static readonly string[] RemoteWorkPatterns = ["Hybrid", "Remote"];

        public GtsSearchBuilder(IOptions<GtsConfig> config, ILogger<GtsSearchBuilder> logger)
        {
            this.config = config;
            this.logger = logger;
        }

        /// <summary>
        /// Used to build up the search query from the criteria
        /// </summary>
        /// <param name="criteria">The search criteria</param>
        /// <param name="httpContext">The current HTTP context (for metadata)</param>
        public async Task<SearchJobsRequest> BuildJobSearchRequestAsync(GtsSearchCriteria criteria, HttpContext? httpContext = null)
        {
            var metadata = httpContext != null ? await GetRequestMetadataAsync(httpContext) : RequestMetadataWithMissingIds;

            logger.LogDebug("Building GTS search query for User {userId} in Session {sessionId}", metadata.UserId, metadata.SessionId);

            JobQuery jobQuery = BuildJobQuery(criteria);

            // Create a SearchJobsRequest
            var searchJobsRequest = new SearchJobsRequest()
            {
                ParentAsTenantName = config.Value.TenantName,
                RequestMetadata = metadata,
                JobQuery = jobQuery,
                EnableBroadening = criteria.EnableBroadening,
                KeywordMatchMode = criteria.KeywordMatchMode,
                MaxPageSize = criteria.PageSize,
                DiversificationLevel = criteria.DiversificationLevel,
                JobView = criteria.JobViewBreadth,
                SearchMode = criteria.SearchMode,
                Offset = criteria.PageSize * (criteria.PageNumber - 1),
                CustomRankingInfo = criteria.CustomRanking
            };

            if (!string.IsNullOrEmpty(criteria.OrderBy))
            {
                searchJobsRequest.OrderBy = criteria.OrderBy;
            }

            if (criteria.Address != null && criteria.LatLng != null && !criteria.HasSearchTerm)
            {
                searchJobsRequest.OrderBy = string.Format("distance_from({0}, {1})", criteria.LatLng.Latitude.ToString("N5", CultureInfo.InvariantCulture), criteria.LatLng.Longitude.ToString("N5", CultureInfo.InvariantCulture));
            }

            if (criteria.SearchTerm != null && criteria.SearchTerm.Length > 255)
            {
                criteria.SearchTerm = criteria.SearchTerm.Substring(0, 250);
            }

            return searchJobsRequest;
        }

        public SearchJobsRequest BuildBotJobSearchRequest()
        {
            var metadata = RequestMetadataWithMissingIds;

            logger.LogDebug("Building GTS search query for Bots");

            // Create a SearchJobsRequest
            var searchJobsRequest = new SearchJobsRequest()
            {
                ParentAsTenantName = config.Value.TenantName,
                RequestMetadata = metadata,
                EnableBroadening = false,
                MaxPageSize = 20
            };

            return searchJobsRequest;
        }

        /// <summary>
        /// Constructs the job search query part of the search
        /// </summary>
        /// <param name="criteria">The search criteria</param>
        /// <returns>A job query</returns>
        public static JobQuery BuildJobQuery(GtsSearchCriteria criteria)
        {
            var jobQuery = new JobQuery();

            if (criteria.HasReference)
            {
                jobQuery.Query = "req:" + criteria.Reference;
            }
            else if (criteria.HasSearchTerm)
            {
                jobQuery.Query += criteria.SearchTerm;
            }

            if (criteria.JobCategories.Count != 0)
            {
                jobQuery.JobCategories.AddRange(criteria.JobCategories);
            }

            var customFilterClauses = new List<string>();

            AddListClause(JobConstants.Team, criteria.Teams, customFilterClauses);

            AddListClause(JobConstants.WorkPattern, criteria.WorkPatterns, customFilterClauses);

            // Need to be careful with booleans, as we want them to be nullable

            if (criteria.Remote.HasValue)
            {
                AddClause("Remote", criteria.Remote.Value.ToString(), customFilterClauses);
            }

            if (criteria.Hybrid.HasValue)
            {
                AddClause("Hybrid", criteria.Hybrid.Value.ToString(), customFilterClauses);
            }

            jobQuery.CustomAttributeFilter += string.Join(" AND ", customFilterClauses);

            if (criteria.Companies != null && criteria.Companies.Any())
            {
                foreach (var companyName in criteria.Companies)
                {
                    jobQuery.Companies.Add(companyName);
                }
            }

            if (criteria.ContractTypes != null && criteria.ContractTypes.Any())
            {
                foreach (var contractType in criteria.ContractTypes)
                {
                    if (System.Enum.TryParse<EmploymentType>(contractType, out EmploymentType employmentType))
                    {
                        jobQuery.EmploymentTypes.Add(employmentType);
                    }
                }
            }

            // For telecommute we only want to search remote if ONLY remote is selected, as this essentially removes location anchor. If hybrid selected we still want to search within location.

            if (criteria.Address != null)
            {
                jobQuery.LocationFilters.Add(
                    new LocationFilter()
                    {
                        Address = criteria.Address,
                        DistanceInMiles = criteria.Radius ?? GtsSearchCriteria.DefaultSearchRadius,
                        LatLng = criteria.LatLng != null ? new LatLng() { Latitude = criteria.LatLng.Latitude, Longitude = criteria.LatLng.Longitude } : null,
                        TelecommutePreference = criteria.WorkPatterns.ContainsAny(RemoteWorkPatterns) ? LocationFilter.Types.TelecommutePreference.TelecommuteAllowed : LocationFilter.Types.TelecommutePreference.Unspecified
                    });

            }

            // For a date range

            if (criteria.PostedDays.HasValue && criteria.PostedDays.Value > 0)
            {
                jobQuery.PublishTimeRange = new TimestampRange()
                {
                    StartTime = Timestamp.FromDateTime(System.DateTime.UtcNow.AddDays(criteria.PostedDays.Value * -1)),
                    EndTime = Timestamp.FromDateTime(System.DateTime.UtcNow)
                };
            }

            return jobQuery;
        }


        /// <summary>
        /// Gets the request metadata that is sent to GTS to help personalise results
        /// </summary>
        /// <param name="context">The current HTTP context</param>
        /// <returns>The metadata</returns>
        /// <remarks>
        /// See https://cloud.google.com/talent-solution/job-search/docs/reference/rest/v4/RequestMetadata
        /// </remarks>
        public static async Task<RequestMetadata> GetRequestMetadataAsync(HttpContext context)
        {
            await context.Session.LoadAsync(); // https://learn.microsoft.com/en-us/aspnet/core/fundamentals/app-state?view=aspnetcore-7.0#load-session-state-asynchronously

            if (!context.Session.TryGetValue("_", out var _))
            {
                context.Session.Set("_", []); // for session ID to be consistent we HAVE to set something (anything) otherwise it changes on every request
            }

            string sessionId = context.Session.Id;

            if (string.IsNullOrEmpty(sessionId))
            {
                return RequestMetadataWithMissingIds;
            }
            else
            {
                var requestMetadata = new RequestMetadata
                {
                    SessionId = sessionId,
                    Domain = context.Request.GetBaseUri().Host
                };
                return requestMetadata;
            }
        }

        /// <summary>
        /// Used by the query builder to add a list clause to the GTS search query
        /// </summary>
        /// <param name="name">The field to be searched</param>
        /// <param name="listToAdd">The list values to add</param>
        /// <param name="clausesToAddTo">The search query to append to</param>
        /// <param name="clause">Should be OR or AND (defaults to OR)</param>
        /// <param name="forceLower">Whether to force both sides of the query to be all lower case</param>
        private static void AddListClause(string name, IEnumerable<string> listToAdd, List<string> clausesToAddTo, string clause = "OR", bool forceLower = false)
        {
            if (listToAdd != null && listToAdd.Any())
            {
                var values = new List<string>(listToAdd.Count());

                foreach (var value in listToAdd)
                {
                    values.Add(AddEqualsClause(name, value, forceLower));
                }

                clausesToAddTo.Add($"( {string.Join($" {clause} ", values)} )");
            }
        }

        /// <summary>
        /// Used by the query builder to add a single value to the GTS search query
        /// </summary>
        /// <param name="name">The field to be searched</param>
        /// <param name="value">The value to add</param>
        /// <param name="clausesToAddTo">The search query to append to</param>
        /// <param name="clause">Should be AND or OR (defaults to AND)</param>
        /// <param name="forceLower">Whether to force both sides of the query to be all lower case</param>
        private static void AddClause(string name, string value, List<string> clausesToAddTo, string clause = "AND", bool forceLower = false)
        {
            if (!string.IsNullOrEmpty(value))
            {
                string query = AddEqualsClause(name, value, forceLower);

                clausesToAddTo.Add(string.Join($" {clause} ", query));
            }
        }

        private static string AddEqualsClause(string name, string value, bool forceLower = false)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            if (forceLower)
            {
                return string.Format("LOWER({0}) = \"{1}\"", name, value.ToLowerInvariant());
            }
            else
            {
                return string.Format("{0} = \"{1}\"", name, value);
            }
        }
    }
}
