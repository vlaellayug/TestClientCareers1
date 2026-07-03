using System.Web;
using System.Xml.Linq;
using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Hosting;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Gts.Api.Extensions;
using Ph.Gts.Api.Services;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Used to generate XML job feeds in various formats
    /// </summary>
    public sealed class GtsJobXmlFeedService : IJobXmlFeedService
    {
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly GtsJobService gtsJobService;
        private readonly Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment;
        // Semaphore to prevent multiple threads from writing to the disk simultaneously
        private static readonly SemaphoreSlim _fileLock = new(1, 1);

        /// <summary>
        /// Gets the relative XML cache directory
        /// </summary>
        public string XmlCacheDirectory => "XmlFeed/";

        /// <summary>
        /// Instantiates the feed with the job service that returns the jobs that form the basis of the XML
        /// </summary>
        public GtsJobXmlFeedService(IWebHostEnvironment webHostEnvironment, GtsJobService gtsJobService, Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment)
        {
            this.webHostEnvironment = webHostEnvironment;
            this.gtsJobService = gtsJobService ?? throw new ArgumentNullException(nameof(gtsJobService));
            this.hostingEnvironment = hostingEnvironment;
        }

        /// <summary>
        /// Gets a Feed for Indeed
        /// </summary>
        /// <param name="model">The job XML model</param>
        /// <param name="culture">The optional culture</param>
        /// <remarks>
        /// See https://developer.indeed.com/docs/indeed-apply/direct-employer/#xml_job_feed
        /// Note HTML needs to be decoded within CDATA as per indeed requirements
        /// </remarks>
        public async Task<XDocument> GetIndeedXmlFeedAsync(JobXmlFeed model, string? culture, CancellationToken cancellationToken = default)
        {
            var jobs = await GetAllJobsForXml(model.MultiLocation, cancellationToken);

            return new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement("source",
                    new XElement("publisher", model.Publisher),
                    new XElement("publisherurl", model.PublisherUrl ?? string.Empty),
                    new XElement("lastBuildDate", DateTimeOffset.UtcNow.ToString("o")),
                    jobs.Select(job =>
                    {
                        var publishTime = job.GtsJob.PostingPublishTime?.ToDateTimeOffset() ?? DateTimeOffset.UtcNow;
                        var updateTime = job.GtsJob.PostingUpdateTime?.ToDateTimeOffset() ?? publishTime;
                        var requisitionId = job.OriginalRequisitionId;
                        var apiJobId = job.GtsJob.JobName?.JobId;

                        return new XElement("job",
                            new XElement("title", new XCData(job.GtsJob.Title ?? string.Empty)),
                            new XElement("date", new XCData(publishTime.UtcDateTime.ToString("o"))),
                            new XElement("requisitionid", new XCData(requisitionId ?? string.Empty)),
                            new XElement("referencenumber", new XCData(job.GtsJob.RequisitionId ?? string.Empty)),
                            (!string.IsNullOrWhiteSpace(apiJobId) && !string.Equals(apiJobId, requisitionId, StringComparison.Ordinal))
                                ? new XElement("apijobid", new XCData(apiJobId)) : null,
                            new XElement("url", new XCData(job.GtsJob.UrlAbsolute(this.hostingEnvironment, culture) ?? string.Empty)),
                            new XElement("company", new XCData(model.Company)),
                            new XElement("city", new XCData(job.PrimaryLocation.City ?? string.Empty)),
                            new XElement("state", new XCData(job.PrimaryLocation?.Region ?? string.Empty)),
                            new XElement("country", new XCData(job.PrimaryLocation?.Country ?? string.Empty)),
                            new XElement("postalcode", new XCData(job.PrimaryLocation?.PostalCode ?? string.Empty)),
                            new XElement("description", new XCData(HttpUtility.HtmlDecode(job.GtsJob.Description) ?? string.Empty)),
                            new XElement("jobtype", new XCData(job.GtsJob.EmploymentTypes.FirstOrDefault().ToString() ?? string.Empty)),
                            new XElement("category", new XCData(job.GtsJob.Department ?? string.Empty)),
                            new XElement("sourcename", new XCData(model.Source)),
                            new XElement("remotetype", new XCData(job.IndeedRemoteType)),
                            new XElement("lastactivitydate", new XCData(updateTime.UtcDateTime.ToString("o"))),
                            new XElement("email", new XCData(model.IndeedEmail)),
                            GetIndeedSalaryXml(job.GtsJob)
                        );
                    })
                )
            );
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
            var jobs = await GetAllJobsForXml(cancellationToken: cancellationToken);

            return new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement("source",
                    new XElement("publisher", model.Publisher),
                    new XElement("publisherUrl", model.PublisherUrl ?? string.Empty),
                    new XElement("lastBuildDate", DateTimeOffset.UtcNow.ToString("R")),
                    jobs.Select(job =>
                    {
                        var loc = job.PrimaryLocation;
                        var isUs = string.Equals(loc?.RegionCode, "US", StringComparison.OrdinalIgnoreCase);
                        var locationString = isUs
                            ? $"{loc?.City}, {loc?.Region}".Trim().TrimEnd(',')
                            : $"{loc?.City}, {loc?.Country}".Trim().TrimEnd(',');

                        return new XElement("job",
                            new XElement("partnerJobId", new XCData(job.OriginalRequisitionId ?? string.Empty)),
                            new XElement("company", model.Company),
                            new XElement("title", new XCData(job.GtsJob.Title ?? string.Empty)),
                            new XElement("description", new XCData(HttpUtility.HtmlDecode(job.GtsJob.Description) ?? string.Empty)),
                            new XElement("applyUrl", new XCData(job.GtsJob.UrlAbsolute(this.hostingEnvironment, culture) ?? job.GtsJob.ApplicationUrl() ?? string.Empty)),
                            new XElement("posterEmail", new XCData(model.PosterEmail)),
                            !string.IsNullOrWhiteSpace(model.CompanyId) ? new XElement("companyId", new XCData(model.CompanyId)) : null,
                            new XElement("location", new XCData(locationString)),
                            new XElement("city", new XCData(loc?.City ?? string.Empty)),
                            new XElement("state", new XCData(loc?.Region ?? string.Empty)),
                            new XElement("country", new XCData(loc?.RegionCode ?? string.Empty)),
                            !string.IsNullOrEmpty(loc?.PostalCode) ? new XElement("postalCode", new XCData(loc.PostalCode)) : null,
                            new XElement("jobtype", new XCData(job.LinkedInJobType ?? string.Empty)),
                            !string.IsNullOrEmpty(job.GtsJob.WorkPattern()) ? new XElement("workplaceTypes", new XCData(job.LinkedInWorkplaceType ?? string.Empty)) : null,
                            GetLinkedInSalaryXml(job.GtsJob)
                        );
                    })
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
            var jobs = await GetAllJobsForXml(model.MultiLocation, cancellationToken);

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
                           new XElement("title", job.GtsJob.Title),
                           new XElement("description", job.GtsJob.Description),
                           new XElement("link", job.GtsJob.UrlAbsolute(this.hostingEnvironment, culture: culture)),
                           new XElement("guid", job.GtsJob.JobName.JobId),
                           new XElement("pubDate", job.GtsJob.PostingPublishTime.ToDateTime().ToString("R"))
                       ))
                   )
               ));
        }

        /// <summary>
        /// This is not implemented for GTS so ner ner
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        public Task<XDocument> GetRecruiticsDocumentAsync(JobXmlFeed model, string? culture, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Used to return fields from the search index. If additional fields are required
        /// for the XML feed, then be sure to add in here or they won't be fetched!
        /// You will also need to add them to the options select and the part that copies to AzureFeedJob in the multi-locations loop.
        /// </summary>
        /// <returns>A list of jobs</returns>
        private async Task<List<GtsFeedJob>> GetAllJobsForXml(bool multiLocation = false, CancellationToken cancellationToken = default)
        {
            var jobsList = (await gtsJobService.GetAllJobsAsync(JobView.Full, cancellationToken)).Select(job => new GtsFeedJob(job)).ToList();

            if (multiLocation)
            {
                var mulitLocationJobs = new List<GtsFeedJob>(jobsList.Count);

                foreach (var job in jobsList)
                {
                    int index = 0;

                    foreach (var location in job.GtsJob.Addresses)
                    {
                        var gtsJob = new Job(job.GtsJob);
                        gtsJob.Addresses.RemoveAll(x => x != location);
                        var locJob = new GtsFeedJob(gtsJob)
                        {
                            OriginalRequisitionId = job.GtsJob.RequisitionId
                        };

                        locJob.GtsJob.RequisitionId = job.GtsJob.RequisitionId + GetCharAsStringForInt(index++);

                        mulitLocationJobs.Add(locJob);
                    }
                }

                return mulitLocationJobs;
            }

            return jobsList;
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

        private static XElement? GetLinkedInSalaryXml(Job job)
        {
            var entries = job.CompensationInfo?.Entries;
            if (entries == null || entries.Count == 0)
                return null;

            var comp = entries.First();

            decimal? min = null;
            decimal? max = null;
            string? currency = null;

            if (comp.Range != null)
            {
                if (comp.Range.MinCompensation != null)
                {
                    min = comp.Range.MinCompensation.DecimalValue;
                    currency = comp.Range.MinCompensation.CurrencyCode;
                }
                if (comp.Range.MaxCompensation != null)
                {
                    max = comp.Range.MaxCompensation.DecimalValue;
                    currency ??= comp.Range.MaxCompensation.CurrencyCode;
                }
            }
            else if (comp.Amount != null)
            {
                min = max = comp.Amount.DecimalValue;
                currency = comp.Amount.CurrencyCode;
            }

            if (min == null && max == null)
                return null;

            var low = min ?? max!.Value;
            var high = max ?? min!.Value;
            if (high < low) (low, high) = (high, low);

            var minInt = (int)Math.Round(low, MidpointRounding.AwayFromZero);
            var maxInt = (int)Math.Round(high, MidpointRounding.AwayFromZero);

            string period = comp.Unit switch
            {
                CompensationInfo.Types.CompensationUnit.Hourly => "HOURLY",
                CompensationInfo.Types.CompensationUnit.Daily => "DAILY",
                CompensationInfo.Types.CompensationUnit.Weekly => "WEEKLY",
                CompensationInfo.Types.CompensationUnit.Monthly => "MONTHLY",
                CompensationInfo.Types.CompensationUnit.Yearly => "YEARLY",
                CompensationInfo.Types.CompensationUnit.OneTime => "ONCE",
                _ => "YEARLY"
            };

            return new XElement("salaries",
                new XElement("salary",
                    new XElement("highEnd",
                        new XElement("amount", new XCData(maxInt.ToString())),
                        new XElement("currencyCode", currency ?? string.Empty)),
                    new XElement("lowEnd",
                        new XElement("amount", new XCData(minInt.ToString())),
                        new XElement("currencyCode", currency ?? string.Empty)),
                    new XElement("period", period),
                    new XElement("type", new XCData("BASE_SALARY"))
                )
            );
        }

        private static XElement? GetIndeedSalaryXml(Job job)
        {
            if (job.CompensationInfo == null)
            {
                return null;
            }

            string? salary;

            if (job.CompensationInfo.AnnualizedTotalCompensationRange != null)
            {
                salary = job.CompensationInfo.AnnualizedTotalCompensationRange.ToString();
            }
            else if (job.CompensationInfo.AnnualizedBaseCompensationRange != null)
            {
                salary = job.CompensationInfo.AnnualizedBaseCompensationRange.ToString();
            }
            else
            {
                salary = FormatSalary(job.CompensationInfo);
            }

            if (salary != null)
            {
                return new XElement("salary", new XCData(salary));
            }

            return null;
        }

        private static string FormatSalary(CompensationInfo compensation)
        {
            if (compensation == null)
            {
                return string.Empty;
            }

            if (compensation.Entries != null)
            {
                var entry = compensation.Entries.FirstOrDefault();
                return entry.ToSalaryFormatted();
            }

            return string.Empty;
        }
    }
}