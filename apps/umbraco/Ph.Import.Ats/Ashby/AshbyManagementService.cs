using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Ashby.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Scoping;

namespace Ph.Import.Ats.Ashby
{
    /// <summary>
    /// Job management service mapping Ashby content to the Azure index.
    /// </summary>
    public sealed class AshbyManagementService : AzureManagementServiceBase<AshbyJob>
    {
        public AshbyManagementService(ICoreScopeProvider coreScopeProvider, IDataRespositoryService<AzureJob> azureDataService, IContentMapperService<AzureJob, AshbyJob> contentMapperService, IExternalDataService<AshbyJob> externalDataService, IOptions<ImportConfig> importConfig,
            ILogger<AshbyManagementService> logger, IImportHubClientService hubClientService, IHashCodeGenerator hashCodeGenerator, ICacheManagementService<AzureJob> cacheManagementService, IValidIdentifierService validIdentifierService, IImportLogService importLogService)
            : base(coreScopeProvider, azureDataService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService, validIdentifierService, rawLookupGenerationService: null, importLogService: importLogService)
        {
        }
    }
}
