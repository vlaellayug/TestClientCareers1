using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.MockAts;
using Ph.Ats.MockAts.Drift;
using Ph.Import.Core;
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
    /// Dev-only convenience endpoint that overrides the in-memory <see cref="MockAtsDriftConfig"/> Tick without
    /// requiring a config restart. Intended for poking the mock ATS during integration tests of the summary-skip
    /// pipeline — bump the tick, run an import, observe the deltas.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Auth is the same <see cref="ImportConfig.RunKey"/> the regular import endpoint uses: this is dev-only
    /// scaffolding, not a public surface. The endpoint returns 404 when the configured ATS isn&apos;t the mock — no
    /// information leak about the drift simulator for production tenants.
    /// </para>
    /// <para>
    /// The override is per-process: it doesn&apos;t survive an app restart. For persistent overrides, set
    /// <c>FakeAts:Drift:Tick</c> directly in <c>appsettings.Local.json</c>. Both paths go through the same
    /// <see cref="MockAtsDriftConfig"/> instance because the <see cref="IOptions{T}"/>-bound config is mutable.
    /// </para>
    /// </remarks>
    public sealed class MockAtsDriftController : SurfaceController
    {
        private readonly ImportConfig importConfig;
        private readonly FakeAtsConfig fakeAtsConfig;
        private readonly ILogger<MockAtsDriftController> logger;

        public MockAtsDriftController(
            IOptions<ImportConfig> importConfigOptions,
            IOptions<FakeAtsConfig> fakeAtsConfigOptions,
            ILogger<MockAtsDriftController> logger,
            IUmbracoContextAccessor umbracoContextAccessor,
            IUmbracoDatabaseFactory databaseFactory,
            ServiceContext services,
            AppCaches appCaches,
            IProfilingLogger profilingLogger,
            IPublishedUrlProvider publishedUrlProvider)
            : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
        {
            this.importConfig = importConfigOptions?.Value ?? throw new ArgumentNullException(nameof(importConfigOptions));
            this.fakeAtsConfig = fakeAtsConfigOptions?.Value ?? throw new ArgumentNullException(nameof(fakeAtsConfigOptions));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// GET /Umbraco/Surface/MockAtsDrift/State?key=...
        /// Inspect the live drift configuration. Useful when debugging "did my config change actually land?".
        /// </summary>
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        [HttpGet]
        public IActionResult State(string key)
        {
            if (!IsAuthorised(key))
            {
                return Unauthorized();
            }

            if (!IsMockAtsActive())
            {
                return NotFound("MockAts is not the configured ATS provider.");
            }

            return new JsonResult(new
            {
                fakeAtsConfig.Drift.Tick,
                fakeAtsConfig.Drift.UpdatePercentage,
                fakeAtsConfig.Drift.AddCount,
                fakeAtsConfig.Drift.RemoveCount,
                fakeAtsConfig.Drift.Seed,
                fakeAtsConfig.Drift.SimulateSummaryFailure,
                fakeAtsConfig.Drift.IsActive,
            });
        }

        /// <summary>
        /// POST /Umbraco/Surface/MockAtsDrift/Set?key=...&amp;tick=...&amp;updatePercentage=...&amp;addCount=...&amp;removeCount=...&amp;simulateSummaryFailure=...
        /// Overrides any drift knob for the lifetime of this process. Any parameter left null is left unchanged.
        /// </summary>
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        [HttpPost]
        public IActionResult Set(string key, int? tick = null, int? updatePercentage = null, int? addCount = null, int? removeCount = null, int? seed = null, bool? simulateSummaryFailure = null)
        {
            if (!IsAuthorised(key))
            {
                return Unauthorized();
            }

            if (!IsMockAtsActive())
            {
                return NotFound("MockAts is not the configured ATS provider.");
            }

            var drift = fakeAtsConfig.Drift;

            if (tick.HasValue) drift.Tick = tick.Value;
            if (updatePercentage.HasValue) drift.UpdatePercentage = Math.Clamp(updatePercentage.Value, 0, 100);
            if (addCount.HasValue) drift.AddCount = Math.Max(0, addCount.Value);
            if (removeCount.HasValue) drift.RemoveCount = Math.Max(0, removeCount.Value);
            if (seed.HasValue) drift.Seed = seed.Value;
            if (simulateSummaryFailure.HasValue) drift.SimulateSummaryFailure = simulateSummaryFailure.Value;

            logger.LogInformation("MockAts drift override: Tick={Tick}, UpdatePercentage={UpdatePercentage}, AddCount={AddCount}, RemoveCount={RemoveCount}, Seed={Seed}, SimulateSummaryFailure={SimulateSummaryFailure}",
                drift.Tick, drift.UpdatePercentage, drift.AddCount, drift.RemoveCount, drift.Seed, drift.SimulateSummaryFailure);

            return new JsonResult(new
            {
                drift.Tick,
                drift.UpdatePercentage,
                drift.AddCount,
                drift.RemoveCount,
                drift.Seed,
                drift.SimulateSummaryFailure,
                drift.IsActive,
            });
        }

        /// <summary>
        /// POST /Umbraco/Surface/MockAtsDrift/Reset?key=...
        /// Reverts drift to the no-op zero state. Same effect as POSTing Set with all zeros.
        /// </summary>
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        [HttpPost]
        public IActionResult Reset(string key)
        {
            if (!IsAuthorised(key))
            {
                return Unauthorized();
            }

            if (!IsMockAtsActive())
            {
                return NotFound("MockAts is not the configured ATS provider.");
            }

            fakeAtsConfig.Drift.Tick = 0;
            fakeAtsConfig.Drift.UpdatePercentage = 0;
            fakeAtsConfig.Drift.AddCount = 0;
            fakeAtsConfig.Drift.RemoveCount = 0;
            fakeAtsConfig.Drift.SimulateSummaryFailure = false;

            logger.LogInformation("MockAts drift reset to no-op state.");

            return new JsonResult(new { reset = true });
        }

        private bool IsAuthorised(string key) =>
            !string.IsNullOrWhiteSpace(importConfig.RunKey) && string.Equals(key, importConfig.RunKey, StringComparison.Ordinal);

        private bool IsMockAtsActive() =>
            string.Equals(importConfig.AtsProvider, "FakeAts", StringComparison.OrdinalIgnoreCase);
    }
}
