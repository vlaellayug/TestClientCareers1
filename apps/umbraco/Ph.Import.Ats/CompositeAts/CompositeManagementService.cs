using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Scoping;

namespace Ph.Import.Ats.CompositeAts
{
    /// <summary>
    /// The job management service that performs the mapping of content from the models from all the ATS systems to the Azure Index
    /// </summary>
    /// <remarks>
    /// You can overide any of the base methods to customise further
    /// You can also hook into events for finer control of what happens, such as before or after content is created or updated - to register an event type this.On... in the constructor.
    /// </remarks>
    public sealed class CompositeManagementService : AzureManagementServiceBase<CompositeImportModel>
    {
        public CompositeManagementService(ICoreScopeProvider coreScopeProvider, IDataRespositoryService<AzureJob> azureDataService, IContentMapperService<AzureJob, CompositeImportModel> contentMapperService, IExternalDataService<CompositeImportModel> externalDataService,
            IOptions<ImportConfig> importConfig, ILogger<ManagementServiceBase<AzureJob, CompositeImportModel>> logger, IImportHubClientService hubClientService, IHashCodeGenerator hashCodeGenerator, ICacheManagementService<AzureJob> cacheManagementService, IValidIdentifierService validIdentifierService)
            : base(coreScopeProvider, azureDataService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService, validIdentifierService)
        {
        }
    }
}