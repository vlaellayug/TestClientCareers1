using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Models;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// The base lookup generation service that handles writing lookups to disk (as JSON)
    /// </summary>
    public abstract class LookupGenerationServiceBase<T> : LookupDiskCacheServiceBase, ILookupGenerationService<T> where T : class
    {
        protected LookupGenerationServiceBase(IOptions<ImportConfig> importConfigOptions, ILogger logger, IImportHubClientService hubClientService, IWebHostEnvironment webHostEnvironment, AppCaches appCaches)
            : base(importConfigOptions, logger, hubClientService, webHostEnvironment, appCaches)
        {
        }

        /// <summary>
        /// Generates the lookups and persists to disk from the passed list of jobs
        /// </summary>
        /// <param name="jobs">The jobs to generate the lookups from</param>
        /// <returns>A list of alerts</returns>
        public abstract Task<List<AlertModel>> GenerateLookupsAsync(IEnumerable<T> jobs, CancellationToken cancellationToken = default);
    }
}
