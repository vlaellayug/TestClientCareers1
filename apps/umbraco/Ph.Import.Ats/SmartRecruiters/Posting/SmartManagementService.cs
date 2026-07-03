using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.SmartRecruiters.Models.Json.Posting;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Scoping;

namespace Ph.Import.Ats.SmartRecruiters.Posting
{
    /// <summary>
    /// The job management service that performs the mapping of content from the SmartRecruiters API to Azure Index.
    /// </summary>
    /// <remarks>
    /// You can override the methods to perform the methods used to match external ATS content to existing Azure Index content
    /// You can also overide any of the base methods to customise further
    /// You can also hook into events for finer control of what happens, such as before or after content is created or updated - to register an event type this.On... in the constructor.
    /// <para>
    /// <see cref="IImportLogService"/> is required by the base — without it the summary-skip optimization's
    /// scheduled full-refresh window can't be evaluated and every scheduled import would silently bypass
    /// the fast path. See <c>ManagementServiceBase.ShouldBypassSummarySkipAsync</c>.
    /// </para>
    /// </remarks>
    public sealed class SmartRecruitersManagementService : AzureManagementServiceBase<PostingDetail>
    {
        public SmartRecruitersManagementService(
            ICoreScopeProvider coreScopeProvider,
            IDataRespositoryService<AzureJob> azureDataService,
            IContentMapperService<AzureJob, PostingDetail> contentMapperService,
            IExternalDataService<PostingDetail> externalDataService,
            IOptions<ImportConfig> importConfig,
            ILogger<SmartRecruitersManagementService> logger,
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
