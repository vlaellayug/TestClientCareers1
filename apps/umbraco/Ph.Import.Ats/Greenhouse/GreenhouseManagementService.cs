using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Services;
using Ph.Ats.Greenhouse.Models;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Scoping;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Greenhouse
{
    /// <summary>
    /// The job management service that performs the mapping of content from the Greenhouse API to Azure Index
    /// </summary>
    /// <remarks>
    /// You can override the methods to perform the methods used to match external ATS content to existing Azure Index content
    /// You can also overide any of the base methods to customise further
    /// You can also hook into events for finer control of what happens, such as before or after content is created or updated - to register an event type this.On... in the constructor.
    /// </remarks>
    public sealed class GreenhouseManagementService : AzureManagementServiceBase<GreenhouseJob>
    {
        public GreenhouseManagementService(ICoreScopeProvider coreScopeProvider, IDataRespositoryService<AzureJob> azureDataService, IContentMapperService<AzureJob, GreenhouseJob> contentMapperService, IExternalDataService<GreenhouseJob> externalDataService, IOptions<ImportConfig> importConfig,
            ILogger<GreenhouseManagementService> logger, IImportHubClientService hubClientService, IHashCodeGenerator hashCodeGenerator, ICacheManagementService<AzureJob> cacheManagementService, IValidIdentifierService validIdentifierService)
            : base(coreScopeProvider, azureDataService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService, validIdentifierService)
        {
        }
    }
}
