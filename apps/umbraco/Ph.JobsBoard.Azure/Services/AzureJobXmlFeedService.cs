using System.Text;
using System.Web;
using System.Xml;
using System.Xml.Linq;
using Azure.Search.Documents;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Ph.Azure.Search;
using Ph.Azure.Search.Extensions;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Extensions;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Used to generate XML job feeds in various formats
    /// </summary>
    public sealed class AzureJobXmlFeedService : IJobXmlFeedService
    {
        private readonly IAzureSearchService azureSearchService;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly SearchStateService searchState;
        private readonly IOptions<FrontendConfig> frontendConfig;
        private readonly IJobResultLocalizer jobResultLocalizer;
        private readonly IOptions<MultilingualSearchOptions> multilingualOptions;
        private readonly IOptions<AzureSearchConfig> azureSearchConfig;

        // Semaphore to prevent multiple threads from writing to the disk simultaneously
        private static readonly SemaphoreSlim _fileLock = new(1, 1);

        /// <summary>
        /// Gets the relative XML cache directory
        /// </summary>
        public string XmlCacheDirectory => "XmlFeed/";

        /// <summary>
        /// Instantiates the feed with the job service that returns the jobs that form the basis of the XML
        /// </summary>
        public AzureJobXmlFeedService(
            IAzureSearchService azureSearchService,
            IWebHostEnvironment webHostEnvironment,
            SearchStateService searchState,
            IOptions<FrontendConfig> frontendConfig,
            IJobResultLocalizer jobResultLocalizer,
            IOptions<MultilingualSearchOptions> multilingualOptions,
            IOptions<AzureSearchConfig> azureSearchConfig)
        {
            this.azureSearchService = azureSearchService ?? throw new ArgumentNullException(nameof(azureSearchService));
            this.webHostEnvironment = webHostEnvironment;
            this.searchState = searchState;
            this.frontendConfig = frontendConfig;
            this.jobResultLocalizer = jobResultLocalizer ?? throw new ArgumentNullException(nameof(jobResultLocalizer));
            this.multilingualOptions = multilingualOptions ?? throw new ArgumentNullException(nameof(multilingualOptions));
            this.azureSearchConfig = azureSearchConfig ?? throw new ArgumentNullException(nameof(azureSearchConfig));
        }

        /// <summary>
        /// Gets a Feed for Indeed
        /// </summary>
        /// <param name="model">The job XML model</param>
        /// <param name="culture">The optional culture</param>
        /// <remarks>
        /// See https://docs.indeed.com/indeed-apply/xml-feed
        /// Note HTML needs to be decoded within CDATA as per indeed requirements
        /// </remarks>
        public async Task<XDocument> GetIndeedXmlFeedAsync(JobXmlFeed model, string? culture, CancellationToken cancellationToken = default)
        {
            var jobs = await GetAllJobsForXml(model.MultiLocation, culture, cancellationToken);

            return new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement("source",
                    new XElement("publisher", model.Publisher),
                    new XElement("publisherurl", model.PublisherUrl ?? string.Empty),
                    new XElement("lastBuildDate", DateTimeOffset.UtcNow.ToString("o")),
                    jobs.Select(job => new XElement("job",
                        new XElement("title", new XCData(SanitizeXmlString(job.Title))),
                        new XElement("date", new XCData(job.DisplayDate.ToUniversalTime().ToString("o"))),
                        new XElement("requisitionid", new XCData(job.OriginalReference)),
                        new XElement("referencenumber", new XCData(job.Reference)),
                        job.Id != job.OriginalReference ? new XElement("apijobid", new XCData(job.Id)) : null,
                        new XElement("url", new XCData(frontendConfig.Value.BaseUrl.Combine(job.Url(culture)))),
                        new XElement("company", new XCData(model.Company)),
                        new XElement("city", new XCData(job.PrimaryLocation?.City ?? job.LocationDisplay)),
                        new XElement("state", new XCData(job.PrimaryLocation?.Region ?? string.Empty)),
                        new XElement("country", new XCData(job.PrimaryLocation?.Country ?? string.Empty)),
                        new XElement("postalcode", new XCData(job.PrimaryLocation?.PostalCode ?? string.Empty)),
                        new XElement("email", new XCData(model.IndeedEmail)),
                        new XElement("description", new XCData(SanitizeXmlString(HttpUtility.HtmlDecode(job.GetFullJobDescription())))),
                        new XElement("jobtype", new XCData(job.ContractType ?? string.Empty)),
                        new XElement("category", new XCData(job.TeamDisplay)),
                        new XElement("experience", new XCData(job.ExperienceLevel ?? string.Empty)),
                        new XElement("sourcename", new XCData(model.Source)),
                        new XElement("remotetype", new XCData(job.IndeedRemoteType)),
                        new XElement("lastactivitydate", new XCData((job.UpdateDate ?? job.DisplayDate).ToUniversalTime().ToString("o"))),
                        GetIndeedSalaryXml(job.Salary)
                    ))
                )
            );
        }

        public static XElement? GetIndeedSalaryXml(AzureJobSalary? jobSalary)
        {
            if (jobSalary == null || !jobSalary.HasAnyValue())
            {
                return null;
            }

            string? amount;

            if (jobSalary.HasMinValue() && jobSalary.HasMaxValue())
            {
                amount = $"{jobSalary.MinValue} - {jobSalary.MaxValue}";
            }
            else if (jobSalary.HasMinValue())
            {
                amount = jobSalary.MinValue.ToString();
            }
            else
            {
                amount = jobSalary.MaxValue.ToString();
            }

            if (!string.IsNullOrEmpty(amount))
            {
                amount = $"{jobSalary.Currency} {amount} {jobSalary.Period}";
                return new XElement("salary", new XCData(amount));
            }

            return null;
        }

        /// <summary>
        /// Gets a Feed for LinkedIn
        /// </summary>
        /// <param name="model">The job XML model</param>
        /// <param name="culture">The optional culture</param>
        /// <remarks>
        /// See https://learn.microsoft.com/en-us/linkedin/talent/job-postings/xml-feeds-development-guide
        /// </remarks>
        public async Task<XDocument> GetLinkedInXmlFeedAsync(JobXmlFeed model, string? culture, CancellationToken cancellationToken = default)
        {
            var jobs = await GetAllJobsForXml(culture: culture, cancellationToken: cancellationToken);
            var nowRfc1123 = DateTimeOffset.UtcNow.ToString("R");

            return new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement("source",
                    new XElement("publisher", model.Publisher),
                    new XElement("publisherUrl", model.PublisherUrl ?? string.Empty),
                    new XElement("lastBuildDate", nowRfc1123),
                    jobs.Select(job =>
                    {
                        var alternates = job.Locations
                            .Where(x => x.Identifier != job.PrimaryLocation.Identifier)
                            .Select(x => x.Identifier).Distinct().Take(7).ToList();

                        var locationString = $"{job.PrimaryLocation.City}, {job.PrimaryLocation.Region}".Trim().TrimEnd(',');

                        return new XElement("job",
                            new XElement("partnerJobId", new XCData((job.OriginalReference ?? job.OriginalId) ?? string.Empty)),
                            new XElement("company", model.Company),
                            new XElement("title", new XCData(SanitizeXmlString(job.Title))),
                            new XElement("description", new XCData(SanitizeXmlString(HttpUtility.HtmlDecode(job.GetFullJobDescription())))),
                            new XElement("applyUrl", new XCData(frontendConfig.Value.BaseUrl.Combine(job.Url(culture)) ?? job.ApplicationUrl ?? string.Empty)),
                            !string.IsNullOrWhiteSpace(model.CompanyId) ? new XElement("companyId", new XCData(model.CompanyId)) : null,
                            new XElement("posterEmail", new XCData(model.PosterEmail)),
                            new XElement("location", new XCData(locationString)),
                            alternates.Count > 0 ? new XElement("alternateLocations", alternates.Select(a => new XElement("alternateLocation", a))) : null,
                            new XElement("city", new XCData(job.PrimaryLocation.City ?? string.Empty)),
                            new XElement("state", new XCData(job.PrimaryLocation.Region ?? string.Empty)),
                            new XElement("country", new XCData(job.ToLinkedInCountryCode())),
                            !string.IsNullOrEmpty(job.PrimaryLocation.PostalCode) ? new XElement("postalCode", new XCData(job.PrimaryLocation.PostalCode)) : null,
                            // LinkedIn vocabulary mappings rely on English keyword matching, so use the
                            // captured canonical values rather than the (possibly translated) display fields.
                            new XElement("jobtype", new XCData(LinkedInExtensions.ToLinkedInJobType(job.CanonicalContractType ?? job.CanonicalEmploymentType))),
                            !string.IsNullOrEmpty(job.CanonicalWorkPattern) ? new XElement("workplaceTypes", new XCData(LinkedInExtensions.ToLinkedInWorkplaceType(job.CanonicalWorkPattern))) : null,
                            !string.IsNullOrEmpty(job.CanonicalExperienceLevel) ? new XElement("experienceLevel", new XCData(LinkedInExtensions.ToLinkedInExperienceLevel(job.CanonicalExperienceLevel))) : null,
                            GetLinkedInSalaryXml(job.Salary)
                        );
                    })
                )
            );
        }

        private static XElement? GetLinkedInSalaryXml(AzureJobSalary? jobSalary)
        {
            if (jobSalary == null || !jobSalary.HasAnyValue())
                return null;

            if (!jobSalary.MinValue.HasValue && !jobSalary.MaxValue.HasValue)
                return null;

            var min = jobSalary.MinValue ?? jobSalary.MaxValue!.Value;
            var max = jobSalary.MaxValue ?? jobSalary.MinValue!.Value;

            if (max < min) (min, max) = (max, min);

            var minInt = (int)Math.Round(min, MidpointRounding.AwayFromZero);
            var maxInt = (int)Math.Round(max, MidpointRounding.AwayFromZero);

            var currency = jobSalary.ToSalaryCurrency();
            var period = jobSalary.ToLinkedInSalaryPeriod();

            return new XElement("salaries",
                new XElement("salary",
                    new XElement("highEnd",
                        new XElement("amount", new XCData(maxInt.ToString())),
                        new XElement("currencyCode", currency)),
                    new XElement("lowEnd",
                        new XElement("amount", new XCData(minInt.ToString())),
                        new XElement("currencyCode", currency)),
                    new XElement("period", period),
                    new XElement("type", new XCData("BASE_SALARY"))
                )
            );
        }

        /// <summary>
        /// Gets an RSS 2.0 feed of jobs
        /// </summary>
        /// <param name="model">The job XML model</param>
        /// <param name="culture">The optional culture</param>
        public async Task<XDocument> GetRssFeedDocumentAsync(JobXmlFeed model, string? culture, CancellationToken cancellationToken = default)
        {
            var jobs = await GetAllJobsForXml(model.MultiLocation, culture, cancellationToken);

            return new XDocument(
               new XDeclaration("1.0", "utf-8", "no"),
               new XElement("rss",
                   new XAttribute("version", "2.0"),
                   new XElement("channel",
                       new XElement("title", model.Publisher + " jobs feed"),
                       new XElement("link", model.Parent?.Url(mode: UrlMode.Absolute) ?? "#"),
                       new XElement("description", model.Publisher + " jobs feed"),
                       new XElement("copyright", "Copyright " + model.OrganisationName),
                       new XElement("language", culture ?? "en"),
                       jobs.Select(job => new XElement("item",
                           new XElement("title", SanitizeXmlString(job.Title)),
                           new XElement("description", SanitizeXmlString(job.GetFullJobDescription())),
                           new XElement("link", frontendConfig.Value.BaseUrl.Combine(job.Url(culture))),
                           new XElement("guid", job.Id),
                           new XElement("pubDate", job.DisplayDate.ToString("R"))
                       ))
                   )
               ));
        }

        /// <summary>
        /// Gets a Recruitics-format XML feed with hierarchical locations, teams, and salary data.
        /// </summary>
        /// <param name="model">The job XML model</param>
        /// <param name="culture">The optional culture</param>
        /// <remarks>
        /// Shape ported from the Aristocrat fork's Recruitics feed. Localised display fields (Title,
        /// Description, ContractType, EmploymentType, WorkPattern, ExperienceLevel, Company, Division)
        /// are substituted ahead of projection by <see cref="IJobResultLocalizer"/>; per-element
        /// Teams[].Localizations and Locations[].Localizations have already been applied on the same
        /// pass when <c>LocalizeTeamDisplay</c> / <c>LocalizeLocationDisplay</c> are enabled.
        /// </remarks>
        public async Task<XDocument> GetRecruiticsDocumentAsync(JobXmlFeed model, string? culture, CancellationToken cancellationToken = default)
        {
            var jobs = await GetAllJobsForXml(model.MultiLocation, culture, cancellationToken);

            return new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement("source",
                    new XElement("publisher", model.Publisher),
                    new XElement("publisherurl", model.PublisherUrl ?? string.Empty),
                    new XElement("siteurl", frontendConfig.Value.BaseUrl.AbsoluteUri),
                    new XElement("lastBuildDate", DateTimeOffset.UtcNow.ToString("o")),
                    jobs.Select(job =>
                    {
                        return new XElement("job",
                            // AzureJobBase fields
                            new XElement("id", new XCData(job.Id)),
                            new XElement("jobId", new XCData(job.OriginalId ?? job.Id)),
                            new XElement("title", new XCData(SanitizeXmlString(job.Title))),
                            new XElement("url", new XCData(frontendConfig.Value.BaseUrl.Combine(job.Url(culture)) ?? string.Empty)),

                            new XElement("reference", new XCData(job.Reference ?? job.OriginalId ?? string.Empty)),
                            new XElement("startDate", new XCData(job.DisplayDate.ToUniversalTime().ToString("o"))),
                            job.UpdateDate.HasValue ? new XElement("updateDate", new XCData(job.UpdateDate.Value.ToUniversalTime().ToString("o"))) : null,
                            !string.IsNullOrEmpty(job.EmploymentType) ? new XElement("employmentType", new XCData(job.EmploymentType)) : null,
                            !string.IsNullOrEmpty(job.WorkPattern) ? new XElement("workPattern", new XCData(job.WorkPattern)) : null,
                            !string.IsNullOrEmpty(job.ExperienceLevel) ? new XElement("experienceLevel", new XCData(job.ExperienceLevel)) : null,
                            !string.IsNullOrEmpty(job.Company) ? new XElement("company", new XCData(job.Company)) : null,
                            !string.IsNullOrEmpty(job.Division) ? new XElement("division", new XCData(job.Division)) : null,
                            new XElement("description", new XCData(SanitizeXmlString(HttpUtility.HtmlDecode(job.Description)))),

                            // Recruitics Locations
                            job.Locations is { Length: > 0 } ?
                            new object?[]
                            {
                                new XElement("primaryLocation",
                                    CreateLocationElement("location", job.Locations[0]).Elements()
                                ),

                                job.Locations.Length > 1 ?
                                    new XElement("additionalLocations",
                                        job.Locations
                                            .Skip(1)
                                            .Select(l => CreateLocationElement("location", l))
                                    ) : null
                            } : null,

                            // Hierarchical Teams (per-element Localizations have already been applied by IJobResultLocalizer when LocalizeTeamDisplay is enabled)
                            job.Teams != null && job.Teams.Length > 0 ?
                            new XElement("teams",
                                job.Teams.Select(team =>
                                    new XElement("team",
                                        new XElement("name", new XCData(team.Name ?? string.Empty)),
                                        new XElement("subTeam", new XCData(team.SubTeam ?? string.Empty))
                                    )
                                )
                            ) : null,

                            // Hierarchical Salary Data
                            job.Salary != null && job.Salary.HasAnyValue() ?
                            new XElement("salary",
                                job.Salary.HasMinValue() ? new XElement("min", new XCData(job.Salary.MinValue.ToString()!)) : null,
                                job.Salary.HasMaxValue() ? new XElement("max", new XCData(job.Salary.MaxValue.ToString()!)) : null,
                                !string.IsNullOrEmpty(job.Salary.Currency) ? new XElement("currency", new XCData(job.Salary.Currency)) : null,
                                !string.IsNullOrEmpty(job.Salary.Period) ? new XElement("period", new XCData(job.Salary.Period)) : null,
                                !string.IsNullOrEmpty(job.Salary.Description) ? new XElement("payRange", new XCData(job.Salary.Description)) : null
                            ) : null
                        );
                    })
                )
            );
        }

        /// <summary>
        /// Used to return fields from the search index. If additional fields are required
        /// for the XML feed, then be sure to add in here or they won't be fetched!
        /// You will also need to add them to the options select and the part that copies to AzureFeedJob in the multi-locations loop.
        /// </summary>
        /// <param name="multiLocation">When true, expands jobs with multiple locations into one entry per location</param>
        /// <param name="culture">Optional culture used to select localised fields and to drive substitution via <see cref="IJobResultLocalizer"/></param>
        /// <returns>A list of jobs</returns>
        private async Task<List<AzureFeedJob>> GetAllJobsForXml(bool multiLocation = false, string? culture = null, CancellationToken cancellationToken = default)
        {
            if (searchState.IsThrottled)
            {
                throw new InvalidOperationException("Sorry, the search is throttled and we cannot generate an XML feed");
            }

            var options = new SearchOptions();
            options.Select.Add(nameof(AzureJob.Id));
            options.Select.Add(nameof(AzureJob.OriginalId));
            options.Select.Add(nameof(AzureJob.Reference));
            options.Select.Add(nameof(AzureJob.Title));
            options.Select.Add(nameof(AzureJob.Locations));
            options.Select.Add(nameof(AzureJob.ContractType));
            options.Select.Add(nameof(AzureJob.EmploymentType));
            options.Select.Add(nameof(AzureJob.WorkPattern));
            options.Select.Add(nameof(AzureJob.ExperienceLevel));
            options.Select.Add(nameof(AzureJob.Company));
            options.Select.Add(nameof(AzureJob.Division));
            options.Select.Add(nameof(AzureJob.Teams));
            options.Select.Add(nameof(AzureJob.Description));
            options.Select.Add(nameof(AzureJob.ApplicationUrl));
            options.Select.Add(nameof(AzureJob.Urls));
            options.Select.Add(nameof(AzureJob.DisplayDate));
            options.Select.Add(nameof(AzureJob.UpdateDate));
            options.Select.Add(nameof(AzureJob.Salary));

            // Multilingual: include the LocalizedFields collection plus any per-site suffixed fields
            // (e.g. Title_Es, Description_Es) declared in MultilingualSearchOptions.LocalizedDisplayFields.
            // UseCultureSpecificFields is kept as the legacy back-compat alias that turns on the suffix-only
            // flow with the Title/Description pair.
            var multilingual = multilingualOptions.Value;
            var legacyCultureFields = azureSearchConfig.Value.UseCultureSpecificFields;
            var hasCulture = !string.IsNullOrEmpty(culture) && culture != AzureJobSearchService.DefaultCulture;

            if (hasCulture && (multilingual.Enabled || legacyCultureFields))
            {
                if (multilingual.Enabled)
                {
                    options.Select.Add(nameof(AzureJobResult.LocalizedFields));

                    foreach (var localizedField in multilingual.LocalizedDisplayFields)
                    {
                        if (string.IsNullOrWhiteSpace(localizedField))
                        {
                            continue;
                        }

                        var cultureField = AzureJobCultureExtensions.GetCultureSearchField(localizedField, culture);
                        if (FieldExistsOnIndexModel(cultureField))
                        {
                            options.Select.Add(cultureField);
                        }
                    }
                }
                else if (legacyCultureFields)
                {
                    options.Select.Add(AzureJobCultureExtensions.GetCultureSearchField(nameof(AzureJob.Title), culture));
                    options.Select.Add(AzureJobCultureExtensions.GetCultureSearchField(nameof(AzureJob.Description), culture));
                }
            }

            var jobs = await azureSearchService.GetAllJobsAsync<AzureFeedJob>(options, cancellationToken: cancellationToken) ?? [];

            // Capture canonical (English) values BEFORE the localizer runs so feed projections that map
            // to fixed ATS vocabularies (Indeed remote type, LinkedIn job/workplace/experience-level mappings)
            // continue to match against the canonical English keywords. The localizer overwrites the
            // canonical properties with translated display strings.
            foreach (var job in jobs)
            {
                job.CanonicalWorkPattern = job.WorkPattern;
                job.CanonicalExperienceLevel = job.ExperienceLevel;
                job.CanonicalContractType = job.ContractType;
                job.CanonicalEmploymentType = job.EmploymentType;
            }

            // Substitute localised values onto each result before XML projection (no-op when multilingual is disabled or culture is null).
            jobResultLocalizer.ApplyAll(jobs, culture);

            if (multiLocation)
            {
                var mulitLocationJobs = new List<AzureFeedJob>(jobs.Count);

                foreach (var job in jobs)
                {
                    int index = 0;

                    foreach (var location in job.Locations)
                    {
                        var locJob = new AzureFeedJob()
                        {
                            Id = job.Id,
                            OriginalId = job.OriginalId,
                            Title = job.Title,
                            OriginalReference = job.Reference,
                            Reference = job.Reference + GetCharAsStringForInt(index++),
                            Description = job.Description,
                            ApplicationUrl = job.ApplicationUrl,
                            ContractType = job.ContractType,
                            EmploymentType = job.EmploymentType,
                            WorkPattern = job.WorkPattern,
                            ExperienceLevel = job.ExperienceLevel,
                            Company = job.Company,
                            Division = job.Division,
                            Teams = job.Teams,
                            UpdateDate = job.UpdateDate,
                            Urls = job.Urls,
                            DisplayDate = job.DisplayDate,
                            AdditionalText = job.AdditionalText,
                            Locations = [location],
                            Salary = job.Salary,
                            // Carry the canonical (untranslated) values across to the cloned job so feed
                            // projections (Indeed remote type, LinkedIn vocabulary mappings) keep working.
                            CanonicalContractType = job.CanonicalContractType,
                            CanonicalEmploymentType = job.CanonicalEmploymentType,
                            CanonicalWorkPattern = job.CanonicalWorkPattern,
                            CanonicalExperienceLevel = job.CanonicalExperienceLevel
                        };

                        mulitLocationJobs.Add(locJob);
                    }
                }

                return mulitLocationJobs;
            }

            return jobs;
        }

        /// <summary>
        /// Creates a single location element
        /// </summary>
        /// <param name="parentElementName">The element name eg. "location"</param>
        /// <param name="loc">The location data</param>
        /// <returns>An XML Element with the location fields</returns>
        private static XElement CreateLocationElement(string parentElementName, AzureJobLocation loc)
        {
            return new XElement(parentElementName,
                new XElement("city", new XCData(loc.City ?? string.Empty)),
                new XElement("region", new XCData(loc.Region ?? string.Empty)),
                new XElement("country", new XCData(loc.Country ?? string.Empty)),
                new XElement("postalCode", new XCData(loc.PostalCode ?? string.Empty))
            );
        }

        /// <summary>
        /// Writes the passed XML to a file with the given name in the XML cache directory
        /// </summary>
        /// <param name="fileName">The name of the file to write</param>
        /// <param name="xml">The XML to write</param>
        public async Task WriteXmlFileToCacheAsync(string fileName, string xml, CancellationToken cancellationToken = default)
        {
            await _fileLock.WaitAsync(cancellationToken);
            try
            {
                var cacheDir = webHostEnvironment.MapPathPhDataRoot(XmlCacheDirectory);

                if (!Directory.Exists(cacheDir))
                {
                    Directory.CreateDirectory(cacheDir);
                }

                await IOHelper.WriteFileWithRetriesAsync(Path.Combine(cacheDir, fileName), xml, cancellationToken: cancellationToken);
            }
            finally
            {
                _fileLock.Release();
            }
        }

        /// <summary>
        /// Deletes the XML cache directory if it's present
        /// </summary>
        /// <returns>True if deleted; otherwise false</returns>
        public async Task<bool> DeleteXmlCacheAsync(CancellationToken cancellationToken = default)
        {
            // Also lock deletion to prevent deleting while writing
            await _fileLock.WaitAsync(cancellationToken);
            try
            {
                var cacheDir = webHostEnvironment.MapPathPhDataRoot(XmlCacheDirectory);

                if (!Directory.Exists(cacheDir)) return true;

                return await IOHelper.DeleteDirectoryRecursivelyWithRetriesAsync(cacheDir, recreate: true, cancellationToken: cancellationToken);
            }
            finally
            {
                _fileLock.Release();
            }
        }

        /// <summary>
        /// Mirrors the field-existence check used by the search query builder so we only
        /// add suffixed culture fields (e.g. <c>Title_Es</c>) that actually exist on the index model.
        /// </summary>
        private static bool FieldExistsOnIndexModel(string field)
        {
            return typeof(AzureJob).GetProperty(field) != null ||
                typeof(AzureJobResult).GetProperty(field) != null;
        }

        /// <summary>
        /// Helper to provide id postfix to a job reference (particularly for splitting multi location jobs)
        /// Feel free to update method to return as you require.
        /// </summary>
        /// <param name="index"></param>
        /// <returns>In this case returns A, B, C based on index.</returns>
        private static string GetCharAsStringForInt(int index)
        {
            if (index == 0) return "";

            return ((char)('A' + (index - 1))).ToString();
        }

        /// <summary>
        /// Removes characters that are invalid in XML from a string.
        /// </summary>
        /// <param name="text">The input string to sanitize.</param>
        /// <returns>A new string with invalid XML characters removed.</returns>
        private static string SanitizeXmlString(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(text.Length);

            foreach (char c in text)
            {
                if (XmlConvert.IsXmlChar(c))
                {
                    sb.Append(c);
                }
                else if (c == '\u0009' || c == '\u000A' || c == '\u000D')
                {
                    // Allow valid XML whitespace characters (tab, newline, carriage return)
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }
}