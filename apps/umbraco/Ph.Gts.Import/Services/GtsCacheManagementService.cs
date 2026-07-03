using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Import.Core.Services;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// Used to manage file caches. Currently GTS disk job cache.
    /// </summary>
    /// <remarks>
    /// This doesn't perform any of the caching, it just manages the folders
    /// </remarks>
    public sealed class GtsCacheManagementService : CacheManagementServiceBase<Job>
    {
        public GtsCacheManagementService(IOptions<Ph.Import.Core.ImportConfig> importConfigOpts, ILogger<CacheManagementServiceBase<Job>> logger, IWebHostEnvironment webHostEnvironment)
            : base(importConfigOpts, logger, webHostEnvironment)
        {
        }
    }
}
