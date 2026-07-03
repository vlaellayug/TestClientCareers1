using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Serialization;

namespace Ph.JobsBoard.Search
{
    /// <summary>
    /// Represents the criteria for a job search request
    /// </summary>
    [Serializable]
    public sealed class JobSearchCriteria
    {
        public const int DEFAULT_PAGESIZE = 20;
        public const int DEFAULT_RADIUS = 100;

        [JsonIgnore]
        private Dictionary<string, StringValues>? dict;

        /// <summary>
        /// Gets empty job search criteria
        /// </summary>
        public static readonly JobSearchCriteria Empty = new();

        #region Query String Names

        /// <summary>
        /// Search Term form name
        /// </summary>
        public const string QsSearchTerm = "search";

        /// <summary>
        /// Team / department / category form name
        /// </summary>
        public const string QsTeam = "team";

        /// <summary>
        /// Sub Team / department / category form name
        /// </summary>
        public const string QsSubTeam = "subteam";

        /// <summary>
        /// Contract Type form name
        /// </summary>
        public const string QsContractType = "type";

        /// <summary>
        /// Salary form name
        /// </summary>
        public const string QsSalary = "salary";

        /// <summary>
        /// Location form name
        /// </summary>
        public const string QsLocation = "location";

        /// <summary>
        /// Region form name
        /// </summary>
        public const string QsRegion = "region";

        /// <summary>
        /// Country form name
        /// </summary>
        public const string QsCountry = "country";

        /// <summary>
        /// Remote jobs form name
        /// </summary>
        public const string QsRemote = "remote";

        /// <summary>
        /// Working pattern form name
        /// </summary>
        public const string QsWorkPattern = "pattern";

        /// <summary>
        /// Company form name
        /// </summary>
        public const string QsCompany = "company";

        /// <summary>
        /// Experience Level form name
        /// </summary>
        public const string QsExperienceLevel = "experience";

        /// <summary>
        /// Employment type form name
        /// </summary>
        public const string QsEmploymentType = "employment";

        /// <summary>
        /// Division form name
        /// </summary>
        public const string QsDivision = "division";

        /// <summary>
        /// Order by field form name
        /// </summary>
        public const string QsOrderBy = "orderby";

        /// <summary>
        /// Items per page form name
        /// </summary>
        public const string QsPageSize = "pagesize";

        /// <summary>
        /// Current page form name
        /// </summary>
        public const string QsPage = "page";

        /// <summary>
        /// Include closed form name
        /// </summary>
        public const string QsClosed = "closed";

        /// <summary>
        /// User's location form name
        /// </summary>
        public const string QsUserLocation = "mylocation";

        /// <summary>
        /// Debug mode form name
        /// </summary>
        public const string QsDebugMode = "umbDebug";

        /// <summary>
        /// Radius form name
        /// </summary>
        public const string QsRadius = "radius";

        /// <summary>
        /// Latitude form name
        /// </summary>
        public const string QsLat = "lat";

        /// <summary>
        /// Longitude form name
        /// </summary>
        public const string QsLng = "lng";

        /// <summary>
        /// Created within date form name
        /// </summary>
        public const string QsCreatedWithin = "createdwithin";

        /// <summary>
        /// Alert form name
        /// </summary>
        public const string QsAlert = "alert";

        #endregion Query String Names

        /// <summary>
        /// Get or set the team name
        /// </summary>
        [JsonPropertyName(QsTeam)]
        public IEnumerable<string> Team { get; set; } = [];

        /// <summary>
        /// Get or set the sub team name
        /// </summary>
        public IEnumerable<string> SubTeam { get; set; } = [];

        /// <summary>
        /// Get or set the job contract type
        /// </summary>
        [JsonPropertyName(QsContractType)]
        public IEnumerable<string> ContractType { get; set; } = [];

        /// <summary>
        /// Get or set job working pattern
        /// </summary>
        [JsonPropertyName(QsWorkPattern)]
        public IEnumerable<string> WorkPattern { get; set; } = [];

        /// <summary>
        /// Get or set the company or brand
        /// </summary>
        [JsonPropertyName(QsCompany)]
        public IEnumerable<string> Company { get; set; } = [];

        /// <summary>
        /// Get or set the experience level
        /// </summary>
        [JsonPropertyName(QsExperienceLevel)]
        public IEnumerable<string> ExperienceLevel { get; set; } = [];

        /// <summary>
        /// Get or set the location(s) to be searched
        /// </summary>
        [JsonPropertyName(QsLocation)]
        public IEnumerable<string> Location { get; set; } = [];

        /// <summary>
        /// Get or set the region(s) to be searched
        /// </summary>
        [JsonPropertyName(QsRegion)]
        public IEnumerable<string> Region { get; set; } = [];

        /// <summary>
        /// Get or set the countrie(s) to be searched
        /// </summary>
        [JsonPropertyName(QsCountry)]
        public IEnumerable<string> Country { get; set; } = [];

        /// <summary>
        /// Get or set the job employment type
        /// </summary>
        [JsonPropertyName(QsEmploymentType)]
        public IEnumerable<string> EmploymentType { get; set; } = [];

        /// <summary>
        /// Get or set the division
        /// </summary>
        [JsonPropertyName(QsDivision)]
        public IEnumerable<string> Division { get; set; } = [];

        /// <summary>
        /// Gets or sets a list of job Ids to ignore in this search
        /// </summary>
        [JsonIgnore]
        public IEnumerable<int> JobIdsToIgnore { get; set; } = [];

        /// <summary>
        /// Gets whether to only show remote jobs
        /// </summary>
        [JsonPropertyName(QsRemote)]
        public bool? Remote { get; set; }

        /// <summary>
        /// Gets or sets the radius distance
        /// </summary>
        [JsonPropertyName(QsRadius)]
        public int Radius { get; set; } = DEFAULT_RADIUS;

        /// <summary>
        /// Get or set the search term for free-text matching
        /// </summary>
        [JsonPropertyName(QsSearchTerm)]
        public string? SearchTerm { get; set; }

        /// <summary>
        /// Get whether the criteria has a search term
        /// </summary>
        [JsonIgnore]
        [MemberNotNullWhen(returnValue: true, nameof(SearchTerm))]
        public bool HasSearchTerm => !string.IsNullOrEmpty(this.SearchTerm) && this.SearchTerm != "*";

        /// <summary>
        /// Get or set the user location (free text)
        /// </summary>
        [JsonPropertyName(QsUserLocation)]
        public string? UserLocation { get; set; }

        /// <summary>
        /// Get or set the latitude / longitude of the user's location (if it has been geocoded)
        /// </summary>
        [JsonIgnore]
        public ILatLng? LatitudeLongitude { get; set; }

        /// <summary>
        /// Gets whether a latitude / longitude has been added
        /// </summary>
        [JsonIgnore]
        [MemberNotNullWhen(returnValue: true, nameof(LatitudeLongitude))]
        public bool HasLatitudeLongitude => this.LatitudeLongitude != null;

        /// <summary>
        /// Get or set how many jobs per page to show in the results
        /// </summary>
        [JsonPropertyName(QsPageSize)]
        public int PageSize { get; set; } = DEFAULT_PAGESIZE;

        /// <summary>
        /// Get or set the current page for paged jobs
        /// </summary>
        [JsonPropertyName(QsPage)]
        public int CurrentPage { get; set; } = 1;

        /// <summary>
        /// Get or set a time period within which the job must have been created
        /// </summary>
        [JsonIgnore]
        public TimeSpan? CreatedWithin { get; set; }

        /// <summary>
        /// Get or set the method by which results are ordered
        /// </summary>
        [JsonIgnore]
        public JobSearchCriteriaOrderBy OrderBy { get; set; } = JobSearchCriteriaOrderBy.Relevance;

        /// <summary>
        /// Get or set whether debug mode is on. When it is, debugging details are returned in the JobSearchResponse.DebugInfo property.
        /// </summary>
        [JsonPropertyName(QsDebugMode)]
        public bool DebugMode { get; set; }

        /// <summary>
        /// Gets whether an alert has been set for this criteria
        /// </summary>
        [JsonIgnore]
        public bool HasAlert { get; set; }

        // API-friendly properties for complex types

        /// <summary>
        /// Filter jobs created within the last N days (API property)
        /// </summary>
        [JsonPropertyName(QsCreatedWithin)]
        public int? CreatedWithinDays
        {
            get => CreatedWithin?.Days;
            set => CreatedWithin = value.HasValue && value.Value > 0
                ? TimeSpan.FromDays(value.Value)
                : null;
        }

        /// <summary>
        /// Order by value for API (0=Relevance/Best match, 1=DisplayDate/Newest, 2=TitleAscending/A-Z, 4=Distance)
        /// </summary>
        [JsonPropertyName(QsOrderBy)]
        public int? OrderByValue
        {
            get => (int)OrderBy;
            set => OrderBy = value.HasValue && value.Value >= 0
                ? (JobSearchCriteriaOrderBy)value.Value
                : JobSearchCriteriaOrderBy.Relevance;
        }

        /// <summary>
        /// Include filter metadata with counts in the response (API property)
        /// </summary>
        [JsonPropertyName("includeFilters")]
        public bool IncludeFilters { get; set; }

        /// <summary>
        /// Latitude for geo-distance search (API property)
        /// </summary>
        [JsonPropertyName(QsLat)]
        public double? Latitude
        {
            get => LatitudeLongitude?.Latitude;
            set
            {
                if (value.HasValue && Longitude.HasValue && LatLng.IsValid(value.Value, Longitude.Value))
                {
                    LatitudeLongitude = new LatLng(value.Value, Longitude.Value);
                }
                else if (!value.HasValue)
                {
                    LatitudeLongitude = null;
                }
            }
        }

        /// <summary>
        /// Longitude for geo-distance search (API property)
        /// </summary>
        [JsonPropertyName(QsLng)]
        public double? Longitude
        {
            get => LatitudeLongitude?.Longitude;
            set
            {
                if (value.HasValue && Latitude.HasValue && LatLng.IsValid(Latitude.Value, value.Value))
                {
                    LatitudeLongitude = new LatLng(Latitude.Value, value.Value);
                }
                else if (!value.HasValue)
                {
                    LatitudeLongitude = null;
                }
            }
        }

        /// <summary>
        /// Creates the criteria from the passed query string parameters
        /// </summary>
        /// <param name="query">The query string collection</param>
        /// <returns>A JobSearchCriteria instance based on the query string dictionary. Returns an empty instance if none passed.</returns>
        public static JobSearchCriteria CreateFromRequest(IQueryCollection query)
        {
            if (query == null)
            {
                return new JobSearchCriteria();
            }

            var qs = new QueryStringHelper(query);
            return CreateFromRequest(qs.QueryStringDictionary);
        }

        /// <summary>
        /// Create the job search criteria from the current request name-value collection (ie. Request.QueryString)
        /// </summary>
        /// <param name="query">The request namevalue collection</param>
        /// <returns>A JobSearchCriteria instance based on the query string dictionary. Returns an empty instance if none passed.</returns>
        public static JobSearchCriteria CreateFromRequest(Dictionary<string, StringValues> query)
        {
            var criteria = new JobSearchCriteria();

            if (query == null || query.Count == 0)
            {
                return criteria;
            }

            var qs = new QueryStringHelper(query);

            criteria.SearchTerm = qs.Value(QsSearchTerm)?.Trim();
            criteria.Team = qs.Values(QsTeam);
            criteria.SubTeam = qs.Values(QsSubTeam);
            criteria.ContractType = qs.Values(QsContractType);
            criteria.WorkPattern = qs.Values(QsWorkPattern);
            criteria.Company = qs.Values(QsCompany);
            criteria.ExperienceLevel = qs.Values(QsExperienceLevel);
            criteria.Location = qs.Values(QsLocation);
            criteria.Region = qs.Values(QsRegion);
            criteria.Country = qs.Values(QsCountry);
            criteria.EmploymentType = qs.Values(QsEmploymentType);
            criteria.Division = qs.Values(QsDivision);
            criteria.Remote = qs.Exists(QsRemote) ? qs.Value<bool>(QsRemote) : null;
            criteria.PageSize = qs.Value<int>(QsPageSize, DEFAULT_PAGESIZE, CultureInfo.InvariantCulture);
            criteria.CurrentPage = qs.Value<int>(QsPage, 1, CultureInfo.InvariantCulture);
            criteria.UserLocation = qs.Value(QsUserLocation);
            criteria.DebugMode = qs.Value<bool>(QsDebugMode);
            criteria.HasAlert = qs.Exists(QsAlert);
            criteria.Radius = qs.Value<int>(QsRadius, DEFAULT_RADIUS, CultureInfo.InvariantCulture);

            double? lat = qs.NullableValue<double>(QsLat, formatProvider: CultureInfo.InvariantCulture);
            double? lng = qs.NullableValue<double>(QsLng, formatProvider: CultureInfo.InvariantCulture);

            if (LatLng.IsValid(lat, lng))
            {
                criteria.LatitudeLongitude = new LatLng(lat.Value, lng.Value);
            }

            int createdDays = qs.Value<int>(QsCreatedWithin, -1, CultureInfo.InvariantCulture);

            if (createdDays > 0)
            {
                criteria.CreatedWithin = new TimeSpan(createdDays, 0, 0, 0);
            }

            int orderId = qs.Value<int>(QsOrderBy, 0);

            if (orderId >= 0)
            {
                criteria.OrderBy = (JobSearchCriteriaOrderBy)orderId;
            }

            if (criteria.CurrentPage < 1 || criteria.CurrentPage > 500)
            {
                criteria.CurrentPage = 1;
            }

            if (criteria.PageSize < 1)
            {
                criteria.PageSize = 1;
            }

            if (criteria.PageSize > 50)
            {
                criteria.PageSize = 50;
            }

            return criteria;
        }

        /// <summary>
        /// Create the job search criteria from a flattened "querystring" string
        /// </summary>
        /// <param name="criteriaString">The query string</param>
        /// <returns>A JobSearchCriteria instance or NULL if empty</returns>
        public static JobSearchCriteria CreateFromCriteriaString(string criteriaString)
        {
            if (string.IsNullOrWhiteSpace(criteriaString))
            {
                return new JobSearchCriteria();
            }

            var qs = new QueryStringHelper(criteriaString);
            return CreateFromRequest(qs.QueryStringDictionary);
        }

        /// <summary>
        /// Converts the criteria to a name value collection
        /// </summary>
        /// <returns>A collection of names and values</returns>
        public Dictionary<string, StringValues> ToDictionary()
        {
            if (dict != null)
            {
                return dict;
            }

            dict = new Dictionary<string, StringValues>
            {
                { QsSearchTerm, this.SearchTerm },
                { QsOrderBy, ((int)this.OrderBy).ToString(CultureInfo.InvariantCulture) },
                { QsPageSize, this.PageSize.ToString(CultureInfo.InvariantCulture) },
                { QsPage, this.CurrentPage.ToString(CultureInfo.InvariantCulture) },
                { QsUserLocation, this.UserLocation },
                { QsRadius, this.Radius.ToString(CultureInfo.InvariantCulture) },
                { QsTeam, this.Team.ToStringValues() },
                { QsSubTeam, this.SubTeam.ToStringValues() },
                { QsCompany, this.Company.ToStringValues() },
                { QsExperienceLevel, this.ExperienceLevel.ToStringValues() },
                { QsEmploymentType, this.EmploymentType.ToStringValues() },
                { QsDivision, this.Division.ToStringValues() },
                { QsLocation, this.Location.ToStringValues() },
                { QsCountry, this.Country.ToStringValues() },
                { QsRegion, this.Region.ToStringValues() },
                { QsContractType, this.ContractType.ToStringValues() },
                { QsWorkPattern, this.WorkPattern.ToStringValues() }
            };

            if (this.LatitudeLongitude != null)
            {
                dict.Add(QsLat, this.LatitudeLongitude.Latitude.ToString(CultureInfo.InvariantCulture));
                dict.Add(QsLng, this.LatitudeLongitude.Longitude.ToString(CultureInfo.InvariantCulture));
            }

            if (this.CreatedWithin.HasValue)
            {
                dict.Add(QsCreatedWithin, this.CreatedWithin.Value.TotalDays.ToString(CultureInfo.InvariantCulture));
            }

            if (this.Remote.HasValue)
            {
                dict.Add(QsRemote, this.Remote.ToString());
            }

            return dict;
        }

        /// <summary>
        /// Converts the criteria to a query string
        /// </summary>
        /// <param name="keysToRemove">Optional array of keys that will be purged from the query string</param>
        /// <returns>A query string</returns>
        public string ToQueryString(IEnumerable<string>? keysToRemove = null)
        {
            return QueryStringHelper.ToQueryString(this.ToDictionary(), removeEmpty: true, keysToRemove);
        }

        /// <summary>
        /// Gets whether or not the job search criteria actually has criteria or if it's just a fresh, unspecific search.
        /// </summary>
        [JsonIgnore]
        public bool HasCriteria => this.HasSearchTerm || this.Location.Any() || this.Team.Any() || this.SubTeam.Any()
            || this.ContractType.Any() || this.WorkPattern.Any() || this.Country.Any() || this.Region.Any()
            || this.Company.Any() || this.ExperienceLevel.Any() || this.Division.Any() || !string.IsNullOrEmpty(this.UserLocation);
    }
}