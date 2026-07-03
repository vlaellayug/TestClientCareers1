using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.MockAts.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Scoping;

namespace Ph.Import.Ats.FakeAts
{
    /// <summary>
    /// Manages CRUD operations for fake vacancies in the Azure search service.
    /// </summary>
    public class FakeJobManagementService : AzureManagementServiceBase<FakeVacancy>
    {
        public FakeJobManagementService(ICoreScopeProvider coreScopeProvider, IDataRespositoryService<AzureJob> azureDataService, IContentMapperService<AzureJob, FakeVacancy> contentMapperService, IExternalDataService<FakeVacancy> externalDataService, IOptions<ImportConfig> importConfig,
            ILogger<AzureManagementServiceBase<FakeVacancy>> logger, IImportHubClientService hubClientService, IHashCodeGenerator hashCodeGenerator, ICacheManagementService<AzureJob> cacheManagementService, IValidIdentifierService validIdentifierService, IImportLogService importLogService)
            : base(coreScopeProvider, azureDataService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService, validIdentifierService, rawLookupGenerationService: null, importLogService: importLogService)
        {
        }
    }
}