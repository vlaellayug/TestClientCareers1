using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Models;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Api.Models;
using Ph.JobsBoard.Apply;
using Ph.JobsBoard.Controllers;
using Ph.JobsBoard.Extensions;
using Ph.JobsBoard.Models;
using Ph.JobsBoard.Search;
using Ph.Modules;
using Ph.Modules.Extensions;
using Ph.Modules.Locations;
using Ph.Modules.Teams;
using Schema.NET;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Content
{
    /// <summary>
    /// Represents the Umbraco content for a job detail page.
    /// </summary>
    [DebuggerDisplay("Job, Ref = {Reference}")]
    [PublishedModel("job")]
    public sealed class JobDetail : StandardContentWithBlocksModelBase, IHasBodyText, IRelatedContentMaps
    {
        private JobBoard? _jobBoardRoot;
        private string? _videoUrl;

        public JobDetail(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Used to set the heading
        /// </summary>
        [JsonIgnore]
        public string? HeadingSetter { private get; set; }

        /// <summary>
        /// Use the Heading instead of node name
        /// </summary> 
        [System.Diagnostics.DebuggerBrowsable(DebuggerBrowsableState.Never)]
        public override string Name => this.HeadingSetter ?? base.Name;

        /// <summary>
        /// Gets a reference to the underlying Azure vacancy base content
        /// </summary>
        [JsonIgnore]
        public AzureJobResult? AzureJob { get; set; }

        /// <summary>
        /// Gets the main body rich-text content (job description).
        /// This is populated by the job mapper services.
        /// </summary>
        public RichTextValue? BodyText { get; set; }

        /// <summary>
        /// Gets the unique identifier (this will normally be the Azure job ID)
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets the short reference
        /// </summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>
        /// Gets the internal identifier for this job (most relevant for GTS)
        /// </summary>
        public string InternalName { get; set; } = string.Empty;

        /// <summary>
        /// Gets whether the short reference has been provided
        /// </summary>
        [JsonIgnore]
        public bool HasReference => !string.IsNullOrEmpty(this.Reference);

        /// <summary>
        /// Gets all the job locations
        /// </summary>
        public IEnumerable<AzureJobLocation> Locations { get; set; } = [];


        /// <summary>
        /// Gets a reference to the primary job location
        /// </summary>
        public AzureJobLocation PrimaryLocation => this.Locations.FirstOrDefault() ?? AzureJobLocation.Empty();

        /// <summary>
        /// Gets the "friendly" location display name
        /// </summary>
        public string LocationDisplay => string.Join(AzureJobResult.Delimiter, this.Locations.Select(l => l.ToDisplayString()));

        /// <summary>
        /// Gets the "friendly" team display name
        /// </summary>
        public string TeamDisplay => string.Join(AzureJobResult.Delimiter, this.Teams);

        /// <summary>
        /// Gets all the job teams
        /// </summary>
        public IEnumerable<AzureJobTeam> Teams { get; set; } = [];

        [JsonIgnore]
        public bool HasTeams => this.Teams != null && this.Teams.Any();

        /// <summary>
        /// Gets a reference to the primary team
        /// </summary>
        public AzureJobTeam PrimaryTeam => this.Teams.FirstOrDefault() ?? AzureJobTeam.Empty();

        /// <summary>
        /// Gets the working pattern eg. Hybrid, Remote etc
        /// </summary>
        public string? WorkPattern { get; set; }

        /// <summary>
        /// Gets whether the working pattern has been provided
        /// </summary>
        [JsonIgnore]
        public bool HasWorkPattern => !string.IsNullOrEmpty(this.WorkPattern);

        /// <summary>
        /// Gets whether the job is just remote. Normally you'd check <see cref="WorkPattern"/> but for some ATS you might just have this
        /// </summary>
        public bool Remote { get; set; }

        /// <summary>
        /// Gets the contract type of the job
        /// </summary>
        public string? ContractType { get; set; }

        [JsonIgnore]
        public bool HasContractType => !string.IsNullOrEmpty(this.ContractType);

        /// <summary>
        /// Gets the employment type (e.g., Permanent, Contract, Temporary)
        /// </summary>
        public string? EmploymentType { get; set; }

        /// <summary>
        /// Gets the experience level required (e.g., Senior, Mid-level, Junior)
        /// </summary>
        public string? ExperienceLevel { get; set; }

        /// <summary>
        /// Gets the company or brand name
        /// </summary>
        public string? Company { get; set; }

        /// <summary>
        /// Gets the division (e.g., Sales, Operations, Technology)
        /// </summary>
        public string? Division { get; set; }

        /// <summary>
        /// Gets the salary details if set
        /// </summary>
        public AzureJobSalary? Salary { get; set; }

        /// <summary>
        /// Gets optional additional description field one
        /// </summary>
        public IHtmlEncodedString? AdditionalDescription1 { get; set; }

        /// <summary>
        /// Gets optional additional description field two
        /// </summary>
        public IHtmlEncodedString? AdditionalDescription2 { get; set; }

        /// <summary>
        /// Gets optional additional description field three
        /// </summary>
        public IHtmlEncodedString? AdditionalDescription3 { get; set; }

        /// <summary>
        /// Gets the lat/lng if set
        /// </summary>
        public LatLng? LatLng { get; set; }


        /// <summary>
        /// Gets all the locations pages related
        /// </summary>
        [JsonIgnore]
        public Dictionary<string, Location?> LocationPageMap { get; set; } = [];

        /// <summary>
        /// Gets all related location pages as a collection, filtering out null values.
        /// Exposed for API serialization since LocationPageMap is marked with JsonIgnore.
        /// </summary>
        public IEnumerable<Location> RelatedLocations => this.LocationPageMap.Select(x => x.Value).WhereNotNull();

        /// <summary>
        /// Gets location information with structured city/region/country and URLs for masthead display
        /// </summary>
        public IEnumerable<LocationLinkItem> LocationLinks
        {
            get
            {
                var boardUrl = this.GetJobsBoard().Url();

                // Group locations by unique cities to avoid duplicates
                var uniqueLocations = this.Locations
                    .GroupBy(loc => loc.City ?? loc.Identifier)
                    .Select(g => g.First());

                foreach (var location in uniqueLocations)
                {
                    yield return new LocationLinkItem
                    {
                        City = CreateSimpleLink(location.City, this.LocationPageMap, boardUrl, JobSearchCriteria.QsLocation),
                        Region = CreateSimpleLink(location.Region, this.LocationPageMap, boardUrl, JobSearchCriteria.QsRegion),
                        Country = CreateSimpleLink(location.Country, this.CountryPageMap, boardUrl, JobSearchCriteria.QsCountry)
                    };
                }
            }
        }

        /// <summary>
        /// Gets the labelled detail rows rendered in the job's "Additional Details" section.
        /// Frontend uses <see cref="AdditionalDetailItem.FieldType"/> to pick the renderer for <see cref="AdditionalDetailItem.Value"/>.
        /// Populated by the job mapper services so the labels can be localised against the request culture.
        /// </summary>
        public IEnumerable<AdditionalDetailItem> AdditionalDetails { get; set; } = [];

        /// <summary>
        /// Gets all the country pages related
        /// </summary>
        [JsonIgnore]
        public Dictionary<string, Location?> CountryPageMap { get; set; } = [];

        /// <summary>
        /// Gets all related country pages as a collection, filtering out null values.
        /// Exposed for API serialization since CountryPageMap is marked with JsonIgnore.
        /// </summary>
        public IEnumerable<Location> RelatedCountries => this.CountryPageMap.Select(x => x.Value).WhereNotNull();

        /// <summary>
        /// Gets all the asscociated locations as links
        /// </summary>
        /// <remarks>
        /// If you don't have country you can remove the concat or maybe replace with region
        /// </remarks>
        public IEnumerable<IHtmlEncodedString> LocationLinksHtml()
        {
            return YieldLinks<Location>(this.LocationPageMap, JobSearchCriteria.QsLocation).Concat(YieldLinks<Location>(this.CountryPageMap, JobSearchCriteria.QsCountry));
        }

        /// <summary>
        /// Gets all the teams pages as links
        /// </summary>
        [JsonIgnore]
        public Dictionary<string, Team?> TeamPageMap { get; set; } = [];

        /// <summary>
        /// Gets all related team pages as a collection, filtering out null values.
        /// Exposed for API serialization since TeamPageMap is marked with JsonIgnore.
        /// </summary>
        public IEnumerable<Team> RelatedTeams => this.TeamPageMap.Select(x => x.Value).WhereNotNull();

        /// <summary>
        /// Gets all the sub teams pages as links
        /// </summary>
        [JsonIgnore]
        public Dictionary<string, Team?> SubTeamPageMap { get; set; } = [];

        IReadOnlyDictionary<string, IPublishedContent?> IRelatedContentMaps.LocationPageMap => this.LocationPageMap.ToDictionary(x => x.Key, x => (IPublishedContent?)x.Value);

        IReadOnlyDictionary<string, IPublishedContent?> IRelatedContentMaps.TeamPageMap => this.TeamPageMap.ToDictionary(x => x.Key, x => (IPublishedContent?)x.Value);

        /// <summary>
        /// Gets all the asscociated teams and, if linked to a team page, returns it as an HTML href tag
        /// </summary>
        public IEnumerable<IHtmlEncodedString> TeamLinksHtml()
        {
            return YieldLinks<Team>(this.TeamPageMap, JobSearchCriteria.QsTeam).Concat(YieldLinks<Team>(this.SubTeamPageMap, JobSearchCriteria.QsSubTeam));
        }

        /// <summary>
        /// Gets team information with structured name and URL for masthead/expanded section display
        /// </summary>
        public IEnumerable<SimpleLink> TeamLinks
        {
            get
            {
                var boardUrl = this.GetJobsBoard().Url();

                return this.TeamPageMap.Select(kvp => new SimpleLink
                {
                    Name = kvp.Key,
                    Url = kvp.Value != null && kvp.Value.HasUrl()
                        ? kvp.Value.Url()
                        : $"{boardUrl}?{JobSearchCriteria.QsTeam}={Uri.EscapeDataString(kvp.Key)}"
                });
            }
        }

        /// <summary>
        /// Gets the publication date to display for this job
        /// </summary>
        public DateTime DisplayDate { get; set; }

        /// <summary>
        /// Gets the job closing date
        /// </summary>
        public DateTime? DueDate { get; set; }

        #region Application

        /// <summary>
        /// Gets the optional external application URL
        /// </summary>
        public string? ApplicationUrl { get; set; }

        /// <summary>
        /// Gets whether an application URL has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(ApplicationUrl))]
        [JsonIgnore]
        public bool HasApplicationUrl => !string.IsNullOrEmpty(this.ApplicationUrl);

        /// <summary>
        /// Gets whether there is an application form page configured
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(ApplicationFormPage))]
        [JsonIgnore]
        public bool HasApplicationForm => this.ApplicationFormPage != null;

        /// <summary>
        /// Gets a reference to the application form page
        /// </summary>
        public ApplicationPageBase? ApplicationFormPage { get; set; }

        #endregion Application

        /// <summary>
        /// Gets the root job board this job is under from any content node
        /// </summary>
        /// <returns>The job board node</returns>
        public JobBoard GetJobsBoard()
        {
            _jobBoardRoot ??= JobBoard.GetRootNode(this);
            return _jobBoardRoot!;
        }

        /// <summary>
        /// Gets any global extra job content
        /// </summary>
        public IHtmlEncodedString? ExtraContent => this.Value<IHtmlEncodedString>("extraJobContent");

        /// <summary>
        /// Gets whether we should always use the configured mast image, if set
        /// </summary>
        public bool AlwaysUseMastImage => this.Value<bool>("alwaysUseMastImage", fallback: Fallback.ToDefaultValue, defaultValue: false);

        /// <summary>
        /// Gets any Video URL associated with the Job
        /// </summary>
        public string? VideoUrl
        {
            get
            {
                if (string.IsNullOrEmpty(_videoUrl))
                {
                    _videoUrl = this.Value<string>("defaultVideoURL", fallback: Fallback.ToLanguage);
                }

                return _videoUrl;
            }
            set
            {
                _videoUrl = value;
            }
        }

        /// <summary>
        /// Gets whether the job hero should use dark mode (inverted) text colors
        /// </summary>
        public bool JobHeroDarkMode => this.Value<bool>("jobHeroDarkMode", fallback: Fallback.ToDefaultValue, defaultValue: false);

        /// <summary>
        /// Gets the background image to use for the related jobs section to follow the same as latest jobs/dynamic jobs block etc
        /// </summary>
        [Crop(CropSize.Square_1440x1440, CropDevice.Desktop)]
        [Crop(CropSize.Portrait_375x2000, CropDevice.Mobile)]
        public MediaWithCrops? RelatedJobsBackgroundImage => this.Value<MediaWithCrops>("relatedJobsBackgroundImage");

        /// <summary>
        /// Gets whether to switch text to white when using background image
        /// </summary>
        public bool RelatedJobsInvertText => this.Value<bool>("relatedJobsInvertText", fallback: Fallback.ToDefaultValue, defaultValue: false);

        /// <summary>
        /// Used to store whether the job has been saved. This needs to be explicitly set.
        /// </summary>
        [JsonIgnore]
        public bool IsSaved { get; set; }

        /// <summary>
        /// Gets the related jobs. This is set in the <see cref="JobController"/>
        /// </summary>
        public List<RelatedJob> RelatedJobs { get; set; } = [];

        /// <summary>
        /// Gets whether there are any related jobs
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(RelatedJobs))]
        [JsonIgnore]
        public bool HasRelatedJobs => this.RelatedJobs != null && this.RelatedJobs.Count != 0;

        /// <summary>
        /// Gets a string representation of this job
        /// </summary>
        /// <returns>A string containing the Id, Heading and Reference for this job</returns>
        public override string ToString()
        {
            return string.Format("{0}: {1} ({2})", this.Id, this.Heading, this.Reference);
        }

        /// <summary>
        /// Creates a list of HTML links from a location or team mapping.
        /// This will attempt to map to the associated category page, if it exists, otherwise it creates a link to the related job search results.
        /// </summary>
        /// <summary>
        /// Creates a SimpleLink from a location name and page map.
        /// Falls back to job board search URL with querystring if no page exists.
        /// </summary>
        /// <param name="locationName">The location name (city, region, or country)</param>
        /// <param name="pageMap">The mapping of location names to Location pages</param>
        /// <param name="boardUrl">The job board URL for fallback search links</param>
        /// <param name="queryStringKey">The querystring parameter key (e.g., "location", "region", "country")</param>
        /// <returns>SimpleLink with name and URL, or null if location name is empty</returns>
        private static SimpleLink? CreateSimpleLink(
            string? locationName,
            Dictionary<string, Location?> pageMap,
            string boardUrl,
            string queryStringKey)
        {
            if (string.IsNullOrEmpty(locationName))
                return null;

            // Try to find the page for this location
            if (pageMap.TryGetValue(locationName, out var page) && page != null && page.HasUrl())
            {
                return new SimpleLink { Name = locationName, Url = page.Url() };
            }

            // No page found - return fallback search URL with querystring
            return new SimpleLink
            {
                Name = locationName,
                Url = $"{boardUrl}?{queryStringKey}={Uri.EscapeDataString(locationName)}"
            };
        }

        /// <typeparam name="T">The Team or Location</typeparam>
        /// <param name="map">The mapping</param>
        /// <param name="queryString">The search criteria query string used for search links</param>
        /// <returns>An iteration of links</returns>
        private IEnumerable<IHtmlEncodedString> YieldLinks<T>(Dictionary<string, T?> map, string queryString) where T : JobCategoriesBase
        {
            var boardUrl = this.GetJobsBoard().Url();

            foreach (var location in map)
            {
                if (location.Value != null && location.Value.HasUrl())
                {
                    yield return new HtmlEncodedString(string.Format("<a href=\"{0}\">{1}</a>", location.Value.Url(), location.Key));
                }
                else
                {
                    yield return new HtmlEncodedString(string.Format("<a rel=\"nofollow\" href=\"{0}?{1}={2}\">{3}</a>", boardUrl, queryString, Uri.EscapeDataString(location.Key), location.Key));
                }
            }
        }

        /// <summary>
        /// Gets the Job as a JobPosting that can be output as JSON-LD
        /// </summary>
        /// <returns>http://schema.org/JobPosting</returns>
        /// <remarks>
        /// For Google Jobs requirements check https://developers.google.com/search/docs/data-types/job-postings
        /// Tweak this depending on what job fields you have - test with https://search.google.com/structured-data/testing-tool
        /// </remarks>
        public JobPosting ToJobPosting(HttpContext context, string? culture = null)
        {
            var url = new Uri(this.Url(mode: UrlMode.Absolute));

            var posting = new JobPosting()
            {
                Identifier = this.Reference,
                DatePosted = this.DisplayDate,
                Description = this.BodyText?.ToString() ?? string.Empty,
                EmploymentType = this.ToContractTypeSchemaValue(),
                Industry = this.Teams.ToTeams(),
                JobLocation = this.Locations.ToPlaces(),
                Title = this.Heading.StripTags(),
                Url = url,
                MainEntityOfPage = url,
                ValidThrough = this.DueDate,
                HiringOrganization = this.SiteSettings.ToOrganization(context)
            };

            if (this.Remote || (this.WorkPattern != null && this.WorkPattern.Contains("remote", StringComparison.OrdinalIgnoreCase)))
            {
                posting.JobLocationType = "TELECOMMUTE";
                posting.ApplicantLocationRequirements = this.Locations.Select(l => new Country() { Name = l.Country ?? string.Empty, Description = l.Country ?? string.Empty }).Distinct().Cast<IAdministrativeArea>().ToList();
            }

            if (this.Salary != null && this.Salary.HasAnyValue())
            {
                posting.BaseSalary = new MonetaryAmount()
                {
                    Currency = this.Salary.ToSalaryCurrency(),
                    Value = new QuantitativeValue()
                    {
                        MinValue = this.Salary.MinValue,
                        MaxValue = this.Salary.MaxValue,
                        UnitText = this.Salary.ToSalaryPeriodSchema(),
                    },
                    Name = this.Salary.Description ?? string.Empty,
                };
            }

            return posting;
        }
    }
}
