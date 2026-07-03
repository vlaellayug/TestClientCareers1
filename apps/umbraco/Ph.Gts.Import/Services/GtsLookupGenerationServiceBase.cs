using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.Gts.Api.Extensions;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// The base GTS lookup generation service that handles writing lookups to disk
    /// </summary>
    public abstract class GtsLookupGenerationServiceBase : LookupGenerationServiceBase<Job>
    {
        protected GtsLookupGenerationServiceBase(IOptions<ImportConfig> importConfigOptions, ILogger<LookupGenerationServiceBase<Job>> logger, IImportHubClientService hubClientService, IWebHostEnvironment webHostEnvironment, AppCaches appCaches)
            : base(importConfigOptions, logger, hubClientService, webHostEnvironment, appCaches)
        {
        }

        /// <summary>
        /// Generates the lookups and persists to disk from the passed list of jobs
        /// </summary>
        public override async Task<List<AlertModel>> GenerateLookupsAsync(IEnumerable<Job> jobs, CancellationToken cancellationToken = default)
        {
            var jobList = jobs?.ToList() ?? [];

            if (jobList.Count == 0)
            {
                return [new AlertModel(AlertType.Danger, "The GTS job vacancies list was null or empty so couldn't generate lookups.")];
            }

            await hubClientService.SendAlertAsync(new AlertModel(AlertType.Info, "About to generate lookups from the GTS Jobs collection..."), cancellationToken);

            // Create all collections to be populated
            var teams = new HashSet<string>();
            var contractTypes = new HashSet<string>();
            var workPatterns = new HashSet<string>();
            var idMapping = new Dictionary<string, string>();

            // Populate EVERYTHING in loop
            foreach (var job in jobList)
            {
                AddToList(teams, job.Teams());
                AddToList(workPatterns, job.WorkPattern());

                // Special handling for EmploymentTypes (which is an IEnumerable) - We just need to convert the enum to strings
                var employmentTypeStrings = job.EmploymentTypes?.Select(et => et.ToString());
                AddToList(contractTypes, employmentTypeStrings);

                // Populate mapping
                if (job.RequisitionId != null && job.JobName != null)
                {
                    idMapping.TryAdd(job.RequisitionId, job.JobName.ToString());
                }
            }

            // This doesn't depend on the jobs loop so sites outside
            var categories = Enum.GetNames(typeof(JobCategory)).Where(jc => jc != "Unspecified").ToDictionary(k => StringHelper.ParseByCase(k), v => v);

            // Create the cache folder
            var lookUpFolder = await CreateLookUpCacheFolder(cancellationToken);

            // Add tasks using the pre-populated collections
            var lookupTasks = new List<Task<AlertModel>>
            {
                WriteListAsJsonAsync(lookUpFolder, "teams.json", teams.OrderBy(x => x), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "contractTypes.json", contractTypes.OrderBy(x => x), cancellationToken),
                WriteListAsJsonAsync(lookUpFolder, "workPatterns.json", workPatterns.OrderBy(x => x), cancellationToken),
                WriteDictionaryAsJson(lookUpFolder, "jobCategories.json", categories, cancellationToken),
                WriteDictionaryAsJson(lookUpFolder, "jobIdMapping.json", idMapping, cancellationToken)
            };

            var alerts = (await Task.WhenAll(lookupTasks)).ToList();

            base.ClearLookupMemoryCache();

            return alerts;
        }
    }
}