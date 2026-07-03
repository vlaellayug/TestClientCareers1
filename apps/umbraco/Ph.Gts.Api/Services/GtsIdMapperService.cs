using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.Import.Core;
using Umbraco.Cms.Core.Cache;

namespace Ph.Gts.Api.Services
{
    /// <summary>
    /// Maps the GTS reference (requisition ID) to the GTS job name identifier
    /// </summary>
    public sealed class GtsIdMapperService
    {
        private readonly IOptions<ImportConfig> importConfig;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly ILogger<GtsIdMapperService> logger;
        private readonly AppCaches appCaches;

        public GtsIdMapperService(IOptions<ImportConfig> importConfig, IWebHostEnvironment webHostEnvironment, ILogger<GtsIdMapperService> logger, AppCaches appCaches)
        {
            this.importConfig = importConfig;
            this.webHostEnvironment = webHostEnvironment;
            this.logger = logger;
            this.appCaches = appCaches;
        }

        /// <summary>
        /// Attempts to get the GTS job name (which is the unique identifier) from the GTS reference (requisition ID) which is the job reference we know and love
        /// </summary>
        /// <param name="reference">The job reference (requisition ID)</param>
        /// <param name="jobName">The GTS job name</param>
        /// <returns>True if found; otherwise false</returns>
        public bool TryGetJobNameFromReference(string reference, [NotNullWhen(returnValue: true)] out JobName? jobName)
        {
            var jobIdMap = GetCachedContent("GtsJobIdMapping", () => LoadFromFile("jobIdMapping.json"));

            jobName = null;

            if (string.IsNullOrEmpty(reference))
            {
                return false;
            }

            if (jobIdMap.TryGetValue(reference, out string? jobId))
            {
                if (!string.IsNullOrEmpty(jobId))
                {
                    jobName = JobName.Parse(jobId);
                    return true;
                }
            }

            return false;
        }

        private Dictionary<string, string> GetCachedContent(string cacheKey, Func<Dictionary<string, string>> query)
        {
            cacheKey = importConfig.Value.LookupCacheKeyPrefix + cacheKey;

            try
            {
                return appCaches.RuntimeCache.GetCacheItem<Dictionary<string, string>>(cacheKey, query, TimeSpan.FromMinutes(30)) ?? new Dictionary<string, string>();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting job data for key {cacheKey}", cacheKey);
                return new Dictionary<string, string>();
            }
        }

        private Dictionary<string, string> LoadFromFile(string fileName)
        {
            try
            {
                var lookupsPath = webHostEnvironment.MapPathPhDataRoot(Path.Combine(this.importConfig.Value.LookUpDirectory, fileName));

                if (File.Exists(lookupsPath))
                {
                    return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(lookupsPath)) ?? new Dictionary<string, string>();
                }
                else
                {
                    return new Dictionary<string, string>();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading GTS Job Id mapping from file {fileName}", fileName);
                return new Dictionary<string, string>();
            }
        }
    }
}
