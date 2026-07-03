using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Lever.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Scoping;

namespace Ph.Import.Ats.Lever
{
    /// <summary>
    /// The job management service that performs the mapping of content from the Lever API to Azure Index
    /// </summary>
    /// <remarks>
    /// You can override the methods to perform the methods used to match external ATS content to existing Azure Index content
    /// You can also overide any of the base methods to customise further
    /// You can also hook into events for finer control of what happens, such as before or after content is created or updated - to register an event type this.On... in the constructor.
    /// </remarks>
    public sealed class LeverManagementService : AzureManagementServiceBase<LeverJob>
    {
        public LeverManagementService(ICoreScopeProvider coreScopeProvider, IDataRespositoryService<AzureJob> azureDataService, IContentMapperService<AzureJob, LeverJob> contentMapperService, IExternalDataService<LeverJob> externalDataService, IOptions<ImportConfig> importConfig,
            ILogger<LeverManagementService> logger, IImportHubClientService hubClientService, IHashCodeGenerator hashCodeGenerator, ICacheManagementService<AzureJob> cacheManagementService, IValidIdentifierService validIdentifierService)
            : base(coreScopeProvider, azureDataService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService, validIdentifierService)
        {
        }
    }
}
