using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// Used to manage file caches. Currently job cache.
    /// </summary>
    /// <remarks>
    /// This doesn't perform any of the caching, it just manages the folders. See Ph.Modules.JobsBoard.Services.DiskCachedJobService for that.
    /// </remarks>
    public sealed class AzureJobCacheManagementService : CacheManagementServiceBase<AzureJob>
    {
        public AzureJobCacheManagementService(IOptions<ImportConfig> importConfigOpts, ILogger<CacheManagementServiceBase<AzureJob>> logger, IWebHostEnvironment webHostEnvironment) : base(importConfigOpts, logger, webHostEnvironment)
        {
        }
    }
}
