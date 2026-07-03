using Google.Cloud.Talent.V4;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Workday.Models;
using Ph.BasePackage.Services;
using Ph.Gts.Import.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;

namespace Ph.Import.Ats.WorkdayGts
{
    /// <summary>
    /// The job management service that performs the mapping of content from the Workday API to Azure Index
    /// </summary>
    /// <remarks>
    /// You can override the methods to perform the methods used to match external Workday content to existing Azure Index content
    /// You can also overide any of the base methods to customise further
    /// You can also hook into events for finer control of what happens, such as before or after content is created or updated - to register an event type this.On... in the constructor.
    /// </remarks>
    public sealed class WorkdayManagementService : GtsManagementServiceBase<WorkdayImportModel>
    {
        public WorkdayManagementService(IDataRespositoryService<Job> dataRepositoryService, IContentMapperService<Job, WorkdayImportModel> contentMapperService, IExternalDataService<WorkdayImportModel> externalDataService, IOptions<ImportConfig> importConfig, ILogger<ManagementServiceBase<Job, WorkdayImportModel>> logger, IImportHubClientService hubClientService, IHashCodeGenerator hashCodeGenerator, ICacheManagementService<Job> cacheManagementService) : base(dataRepositoryService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService)
        {
        }
    }
}
