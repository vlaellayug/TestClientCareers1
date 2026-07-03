using System.Diagnostics.CodeAnalysis;
using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Ph.BasePackage.Core;
using Ph.BasePackage.Helpers;
using Ph.Gts.Api.Models;
using static Google.Cloud.Talent.V4.CompensationInfo.Types;

namespace Ph.Gts.Api.Extensions
{
    /// <summary>
    /// Extensions to the GTS <see cref="Job"/> object to make getting custom attributes a bit simpler
    /// </summary>
    public static class JobExtensions
    {
        /// <summary>
        /// Adds or updates a URL for the job (if the key already exists it's updated otherwise it's added)
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="url">The URL to add or update</param>
        public static void AddOrUpdateUrl(this Job job, IJobUrl url)
        {
            string key = GetUrlKey(url.Culture);

            job.CustomAttributes.Remove(key);

            var urlAttr = new CustomAttribute()
            {
                Filterable = false,
                KeywordSearchable = false
            };

            urlAttr.StringValues.Add(url.Culture);
            urlAttr.StringValues.Add(url.Url);
            urlAttr.StringValues.Add(url.IsDefault ? bool.TrueString : bool.FalseString);

            job.CustomAttributes.Add(key, urlAttr);

            if (url.IsDefault)
            {
                job.CustomAttributes.TryAdd(JobConstants.Url, urlAttr);
            }
        }

        /// <summary>
        /// Adds the job application URL
        /// </summary>
        /// <param name="job">The GTS job</param>
        /// <param name="applicationUrl">The URL to add</param>
        public static void AddOrUpdateApplicationUrl(this Job job, string? applicationUrl)
        {
            if (string.IsNullOrEmpty(applicationUrl))
            {
                return;
            }

            job.CustomAttributes.Remove(JobConstants.ApplicationUrl);
            var attr = new CustomAttribute();
            attr.StringValues.Add(applicationUrl);
            job.CustomAttributes.Add(JobConstants.ApplicationUrl, attr);
        }

        /// <summary>
        /// Gets the job application URL
        /// </summary>
        /// <param name="job">The GTS job</param>
        /// <returns>Returns the URL or null if not set</returns>
        public static string? ApplicationUrl(this Job job)
        {
            if (job.CustomAttributes.TryGetValue(JobConstants.ApplicationUrl, out var attribute))
            {
                return attribute.StringValues.Count > 0 ? attribute.StringValues[0] : null;
            }

            return null;
        }

        /// <summary>
        /// Adds or updates the ATS company name (not the GTS company name)
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="company">The company name string</param>
        /// <param name="filterable">Whether this is filterable in searches (default is true)</param>
        /// <param name="keywordSearchable">Whether this is searchable in the keyword search (default is false)</param>
        public static void AddOrUpdateAtsCompany(this Job job, string? company, bool filterable = true, bool keywordSearchable = false)
        {
            if (string.IsNullOrEmpty(company))
            {
                return;
            }

            job.CustomAttributes.Remove(JobConstants.AtsCompany);
            var attr = new CustomAttribute()
            {
                Filterable = filterable,
                KeywordSearchable = keywordSearchable
            };
            attr.StringValues.Add(company);

            job.CustomAttributes.Add(JobConstants.AtsCompany, attr);
        }

        /// <summary>
        /// Gets the ATS company name (not to be confused with the GTS company)
        /// </summary>
        /// <param name="job">The GTS job</param>
        /// <returns>Returns the company name or null if not set</returns>
        public static string? AtsCompanyName(this Job job)
        {
            if (job.CustomAttributes.TryGetValue(JobConstants.AtsCompany, out var attribute))
            {
                return attribute.StringValues.Count > 0 ? attribute.StringValues[0] : null;
            }

            return null;
        }

        /// <summary>
        /// Adds the work pattern value
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="workPattern">The work pattern to add</param>
        /// <param name="filterable">Whether this is filterable in searches (default is true)</param>
        /// <param name="keywordSearchable">Whether this is searchable in the keyword search (default is true)</param>
        public static void AddOrUpdateWorkPattern(this Job job, string? workPattern, bool filterable = true, bool keywordSearchable = true)
        {
            if (string.IsNullOrEmpty(workPattern))
            {
                return;
            }

            job.CustomAttributes.Remove(JobConstants.WorkPattern);
            var attr = new CustomAttribute
            {
                Filterable = filterable,
                KeywordSearchable = keywordSearchable
            };
            attr.StringValues.Add(workPattern);
            job.CustomAttributes.Add(JobConstants.WorkPattern, attr);
        }

        /// <summary>
        /// Gets the job work pattern
        /// </summary>
        /// <param name="job">The GTS job</param>
        /// <returns>Returns the work pattern or null if not set</returns>
        public static string? WorkPattern(this Job job)
        {
            if (job.CustomAttributes.TryGetValue(JobConstants.WorkPattern, out var attribute))
            {
                return attribute.StringValues.Count > 0 ? attribute.StringValues[0] : null;
            }

            return null;
        }

        /// <summary>
        /// Adds teams list to a job
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="teams">The teams to add</param>
        /// <param name="filterable">Whether this is filterable in searches (default is true)</param>
        /// <param name="keywordSearchable">Whether this is searchable in the keyword search (default is true)</param>
        public static void AddOrUpdateTeams(this Job job, IEnumerable<string> teams, bool filterable = true, bool keywordSearchable = true)
        {
            job.CustomAttributes.Remove(JobConstants.Team);
            var attr = new CustomAttribute
            {
                Filterable = filterable,
                KeywordSearchable = keywordSearchable
            };
            attr.StringValues.AddRange(teams);

            job.CustomAttributes.Add(JobConstants.Team, attr);
        }

        /// <summary>
        /// Adds sub teams list to a job
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="subTeams">The sub teams to add</param>
        /// <param name="filterable">Whether this is filterable in searches (default is true)</param>
        /// <param name="keywordSearchable">Whether this is searchable in the keyword search (default is true)</param>
        public static void AddOrUpdateSubTeams(this Job job, IEnumerable<string> subTeams, bool filterable = true, bool keywordSearchable = true)
        {
            job.CustomAttributes.Remove(JobConstants.SubTeam);
            var attr = new CustomAttribute
            {
                Filterable = filterable,
                KeywordSearchable = keywordSearchable
            };
            attr.StringValues.AddRange(subTeams);

            job.CustomAttributes.Add(JobConstants.SubTeam, attr);
        }

        /// <summary>
        /// Gets the teams list from the job
        /// </summary>
        /// <param name="job">The job</param>
        /// <returns>A list of teams or an empty enumerable if not found</returns>
        public static IEnumerable<string> Teams(this Job job)
        {
            if (job.CustomAttributes.TryGetValue(JobConstants.Team, out var attribute))
            {
                return attribute.StringValues.Count > 0 ? attribute.StringValues : [];
            }

            return [];
        }

        /// <summary>
        /// Gets the sub teams list from the job
        /// </summary>
        /// <param name="job">The job</param>
        /// <returns>A list of sub teams or an empty enumerable if not found</returns>
        public static IEnumerable<string> SubTeams(this Job job)
        {
            if (job.CustomAttributes.TryGetValue(JobConstants.SubTeam, out var attribute))
            {
                return attribute.StringValues.Count > 0 ? attribute.StringValues : [];
            }

            return [];
        }

        /// <summary>
        /// Adds the original ID value
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="originalId">The original ID to add</param>
        /// <param name="filterable">Whether this is filterable in searches (default is false)</param>
        /// <param name="keywordSearchable">Whether this is searchable in the keyword search (default is false)</param>
        public static void AddOrUpdateOriginalId(this Job job, string? originalId, bool filterable = false, bool keywordSearchable = false)
        {
            if (string.IsNullOrEmpty(originalId))
            {
                return;
            }

            job.CustomAttributes.Remove(JobConstants.OriginalId);
            var attr = new CustomAttribute
            {
                Filterable = filterable,
                KeywordSearchable = keywordSearchable
            };
            attr.StringValues.Add(originalId);
            job.CustomAttributes.Add(JobConstants.OriginalId, attr);
        }

        /// <summary>
        /// Gets the job's original ID but falls back to the <see cref="Job.RequisitionId"/> if not set
        /// </summary>
        /// <param name="job">The GTS job</param>
        /// <returns>Returns the original Id or the RequisitionId if not set</returns>
        public static string OriginalId(this Job job)
        {
            if (job.CustomAttributes.TryGetValue(JobConstants.OriginalId, out var attribute))
            {
                return attribute.StringValues.Count > 0 ? attribute.StringValues[0] : job.RequisitionId;
            }

            return job.RequisitionId;
        }

        /// <summary>
        /// Adds the hash value to the job
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="hash">The hash string</param>
        public static void AddOrUpdateHash(this Job job, string hash)
        {
            job.AddOrUpdateCustomStringValue(JobConstants.Hash, hash);
        }

        /// <summary>
        /// Retrieves the hash string from the job
        /// </summary>
        /// <param name="job">The job</param>
        /// <returns>The hash value or null if not found</returns>
        public static string? Hash(this Job job)
        {
            return job.GetCustomStringValue(JobConstants.Hash);
        }

        public static string? GetStringValueOrDefault(this CustomAttribute attr, string? defaultValue = null)
        {
            return attr.StringValues.FirstOrDefault() ?? defaultValue;
        }

        /// <summary>
        /// Gets the URL for a job for a culture. If non found for the culture returns the default URL.
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="culture">The culture ( if present)</param>
        /// <returns>A URL or the empty URL if one not set</returns>
        public static IJobUrl Url(this Job job, string? culture = null) 
        {
            string key = GetUrlKey(culture);

            IJobUrl? url = null;

            if (job.CustomAttributes.TryGetValue(key, out CustomAttribute attr))
            {
                if (attr.StringValues.Count > 2)
                {
                    attr.TryGetUrl(out url);
                }
            }
            else if (job.CustomAttributes.TryGetValue(JobConstants.Url, out attr))
            {
                attr.TryGetUrl(out url);
            }

            return url ?? JobUrl.Empty;
        }

        /// <summary>
        /// Gets the URL key
        /// </summary>
        /// <param name="culture"></param>
        /// <returns></returns>
        private static string GetUrlKey(string? culture) => $"{JobConstants.Url}_{culture?.ToLower().Replace("-", "_")}";

        /// <summary>
        /// Gets all the URLs set for this job for all cultures
        /// </summary>
        /// <param name="job">The job URLs</param>
        /// <returns>A list of URLs</returns>
        public static List<IJobUrl>Urls(this Job job)
        {
            var urls = new List<IJobUrl>();

            foreach (var attr in job.CustomAttributes.Where(x => x.Key.StartsWith(JobConstants.Url)))
            {
                if (attr.Value.TryGetUrl(out var url) && !urls.Any(x => x.Culture == url.Culture))
                {
                    urls.Add(url);
                }
            }

            return urls;
        }

        /// <summary>
        /// Gets the absolute URL for the job based on culture
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="context">The current HTTP context</param>
        /// <param name="culture">The culture (if present)</param>
        /// <returns>The full URL</returns>
        [Obsolete("Use the Umbraco.Cms.Core.Hosting.IHostingEnvironment version instead")]
        public static string UrlAbsolute(this Job job, HttpContext context, string? culture = null)
        {
            var jobUrl = job.Url(culture);

            if (context != null && jobUrl != null)
            {
                return UriHelper.MakeAbsoluteUrl(jobUrl.Url, context);
            }

            return jobUrl?.Url ?? "#";
        }

        /// <summary>
        /// Gets the absolute URL for the GTS job based on culture
        /// </summary>
        /// <param name="job">The GTS job</param>
        /// <param name="hostingEnvironment">The Umbraco hosting environment</param>
        /// <param name="culture">The culture (if present)</param>
        /// <returns>The absolute URL for the job based on the Umbraco application URL</returns>
        public static string UrlAbsolute(this Job job, Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment, string? culture = null)
        {
            var jobUrl = job.Url(culture);

            if (hostingEnvironment != null && jobUrl != null)
            {
                return new Uri(hostingEnvironment.ApplicationMainUrl, job.Url(culture).Url).AbsoluteUri.ToString();
            }

            return jobUrl?.Url ?? "#";
        }

        public static string ToSalaryFormatted(this CompensationEntry? compensation)
        {
            if (compensation == null)
            {
                return string.Empty;
            }

            if (compensation.Range != null)
            {
                return $"{compensation.Range.MinCompensation.Units} - {compensation.Range.MaxCompensation.Units} : {compensation.Type}, {compensation.Unit}";
            }
            else if (compensation.Amount != null)
            {
                return $"{compensation.Amount.DecimalValue} : {compensation.Type}, {compensation.Unit}";
            }

            return string.Empty;
        }

        /// <summary>
        /// Adds or updates a string into a custom attribute for the job
        /// </summary>
        /// <param name="job">The job to add to</param>
        /// <param name="key">The name of the attribute to add</param>
        /// <param name="value">The value of the attribute to add</param>
        /// <param name="filterable">Whether this is filterable in searches (default is false)</param>
        /// <param name="keywordSearchable">Whether this is searchable in the keyword search (default is false)</param>
        public static void AddOrUpdateCustomStringValue(this Job job, string key, string value, bool filterable = false, bool keywordSearchable = false)
        {
            job.CustomAttributes.Remove(key);
            var attr = new CustomAttribute()
            {
                Filterable = filterable,
                KeywordSearchable = keywordSearchable,
            };
            attr.StringValues.Add(value);
            job.CustomAttributes.Add(key, attr);
        }

        /// <summary>
        /// Gets a custom string value from a job
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="key">The key of the custom attribute</param>
        /// <param name="defaultValue">The default value if null</param>
        /// <returns>A value or null</returns>
        public static string? GetCustomStringValue(this Job job, string key, string? defaultValue = null)
        {
            if (job.CustomAttributes.TryGetValue(key, out var attribute))
            {
                return attribute.StringValues?.FirstOrDefault() ?? defaultValue;
            }

            return defaultValue;
        }

        private static bool TryGetUrl(this CustomAttribute attr, [NotNullWhen(returnValue: true)] out IJobUrl? url)
        {
            if (attr.StringValues.Count > 2)
            {
                url = new JobUrl()
                {
                    Culture = attr.StringValues[0],
                    Url = attr.StringValues[1],
                    IsDefault = attr.StringValues[2].ParseInto<bool>()
                };

                return true;
            }

            url = null;

            return false;
        }
    }
}
