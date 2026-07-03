using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Import.Core;
using Ph.Import.Core.Runner;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Website.Controllers;

namespace Ph.Import.Ats.Controllers
{
    /// <summary>
    /// Single job import controller that delegates to the selected provider's import runner.
    /// This is what is called to run the import.
    /// </summary>
    public sealed class JobImportController : SurfaceController
    {
        private readonly IImportRunner runner;
        private readonly ImportConfig importConfig;
        private readonly ILogger<JobImportController> logger;

        public JobImportController(IImportRunner runner, IOptions<ImportConfig> importConfigOptions, ILogger<JobImportController> logger, IUmbracoContextAccessor umbracoContextAccessor,
            IUmbracoDatabaseFactory databaseFactory, ServiceContext services, AppCaches appCaches, IProfilingLogger profilingLogger, IPublishedUrlProvider publishedUrlProvider)
            : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
        {
            this.runner = runner ?? throw new ArgumentNullException(nameof(runner));
            this.importConfig = importConfigOptions?.Value ?? throw new ArgumentNullException(nameof(importConfigOptions));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <remarks>
        /// /Umbraco/Surface/JobImport/RunImport?key=...&amp;forceUpdate=true&amp;bypassSummarySkip=true&amp;user=someone@happydance.love
        /// </remarks>
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> RunImport(string key, bool forceUpdate = false, string? user = null, bool bypassSummarySkip = false)
        {
            var requestUrl = Request.GetDisplayUrl();
            var baseUrl = BasePackage.Helpers.UriHelper.GetBaseUrlForSite(HttpContext);

            logger.LogInformation("Run {DataSourceName} Import called at {Url} for provider {Provider} with key present: {HasKey}, forceUpdate: {Force}, bypassSummarySkip: {Bypass}",
                importConfig.DataSourceName, baseUrl, runner.ImportName, !string.IsNullOrEmpty(key), forceUpdate, bypassSummarySkip);

            if (!string.Equals(key, importConfig.RunKey, StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning("Unauthorized import attempt for {Provider}", runner.ImportName);
                return new UnauthorizedResult();
            }

            // The presence of `user` is what distinguishes a manual run (triggered from the Vacancies dashboard)
            // from a scheduled one (cron-style background trigger). Manual runs honour the operator&apos;s mode
            // selection exactly; scheduled runs additionally get the periodic full-refresh safety net.
            bool manualTrigger = !string.IsNullOrEmpty(user);

            if (manualTrigger)
            {
                logger.LogInformation("Import manually triggered by {User}", user);
            }

            return await runner.RunImportAsync(forceUpdate, user, baseUrl, requestUrl, bypassSummarySkip, manualTrigger);
        }
    }
}
