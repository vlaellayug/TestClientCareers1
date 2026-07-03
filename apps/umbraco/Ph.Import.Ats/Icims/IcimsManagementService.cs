using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Icims.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Scoping;

namespace Ph.Import.Ats.Icims
{
    /// <summary>
    /// Manages create / update / delete of <see cref="AzureJob"/> records sourced from iCIMS.
    /// Most behaviour is inherited; override here if iCIMS-specific hooks are needed.
    /// </summary>
    public sealed class IcimsManagementService : AzureManagementServiceBase<IcimsJob>
    {
        public IcimsManagementService(
            ICoreScopeProvider coreScopeProvider,
            IDataRespositoryService<AzureJob> azureDataService,
            IContentMapperService<AzureJob, IcimsJob> contentMapperService,
            IExternalDataService<IcimsJob> externalDataService,
            IOptions<ImportConfig> importConfig,
            ILogger<IcimsManagementService> logger,
            IImportHubClientService hubClientService,
            IHashCodeGenerator hashCodeGenerator,
            ICacheManagementService<AzureJob> cacheManagementService,
            IValidIdentifierService validIdentifierService,
            IImportLogService importLogService)
            : base(coreScopeProvider, azureDataService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService, validIdentifierService, rawLookupGenerationService: null, importLogService: importLogService)
        {
        }
    }
}
