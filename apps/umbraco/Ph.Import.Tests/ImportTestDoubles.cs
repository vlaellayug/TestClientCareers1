using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ph.BasePackage.Core;
using Ph.BasePackage.Email;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;

namespace Ph.Import.Tests;

public sealed class TestNewContent : INewContent, ISourceChangeSignal
{
    public string Identifier { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }

    public DateTimeOffset? SourceUpdatedAt { get; set; }
}

public sealed class TestImportContent
{
    public string Id { get; set; } = string.Empty;

    public string Identifier { get; set; } = string.Empty;

    public string Hash { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public DateTimeOffset? SourceUpdatedAt { get; set; }
}

/// <summary>
/// Test double that implements both <see cref="IExternalDataService{N}"/> and <see cref="IExternalDataWithSignals{N}"/>
/// so the management-service summary-skip path can be exercised under controlled inputs.
/// </summary>
internal sealed class TestSignallingExternalDataService : IExternalDataService<TestNewContent>, IExternalDataWithSignals<TestNewContent>
{
    public Func<CancellationToken, Task<DataResponse<TestNewContent>>>? OnGetAllNewContent { get; set; }
    public Func<CancellationToken, Task<DataResponse<JobChangeSignal>>>? OnGetSummaries { get; set; }
    public Func<IReadOnlyCollection<string>, CancellationToken, Task<DataResponse<TestNewContent>>>? OnGetDetails { get; set; }

    public int GetAllNewContentCalls { get; private set; }
    public int GetSummariesCalls { get; private set; }
    public List<IReadOnlyCollection<string>> GetDetailsCalls { get; } = [];

    public Task<DataResponse<TestNewContent>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
    {
        GetAllNewContentCalls++;
        return OnGetAllNewContent?.Invoke(cancellationToken) ?? Task.FromResult(new DataResponse<TestNewContent> { Data = [] });
    }

    public Task<DataResponse<JobChangeSignal>> GetSummariesAsync(CancellationToken cancellationToken = default)
    {
        GetSummariesCalls++;
        return OnGetSummaries?.Invoke(cancellationToken) ?? Task.FromResult(new DataResponse<JobChangeSignal> { Data = [] });
    }

    public Task<DataResponse<TestNewContent>> GetDetailsAsync(IReadOnlyCollection<string> identifiers, CancellationToken cancellationToken = default)
    {
        GetDetailsCalls.Add(identifiers);
        return OnGetDetails?.Invoke(identifiers, cancellationToken) ?? Task.FromResult(new DataResponse<TestNewContent> { Data = [] });
    }
}

/// <summary>
/// Minimal <see cref="IImportLogService"/> stub that lets tests dictate the result of <c>GetLastFullRefreshAtAsync</c>.
/// </summary>
internal sealed class StubImportLogService : IImportLogService
{
    public DateTime? LastFullRefreshAt { get; set; }
    public ImportLogEntry? LastLogged { get; private set; }

    public ImportLogEntry ConvertResponse(ImportResponse response) => ImportLogEntry.CreateFromResponse(response);

    public Task<int> DeleteLogsOlderThan(int days) => Task.FromResult(0);

    public Task<ImportLogEntry?> GetById(int id) => Task.FromResult<ImportLogEntry?>(null);

    public Task<ImportLogEntry?> GetLastEntry(bool? successful) => Task.FromResult<ImportLogEntry?>(null);

    public Task<List<ImportLogEntryList>> GetLogsList() => Task.FromResult(new List<ImportLogEntryList>());

    public Task<Dictionary<DateTime, ImportLogEntryList[]>> GetLogsListGroupedByDate() => Task.FromResult(new Dictionary<DateTime, ImportLogEntryList[]>());

    public Task LogEntry(ImportLogEntry logEntry)
    {
        LastLogged = logEntry;
        return Task.CompletedTask;
    }

    public Task<DateTime?> GetLastFullRefreshAtAsync() => Task.FromResult(LastFullRefreshAt);
}

internal sealed class TestOptionsMonitor<T> : IOptionsMonitor<T>
{
    public TestOptionsMonitor(T currentValue)
    {
        this.CurrentValue = currentValue;
    }

    public T CurrentValue { get; private set; }

    public T Get(string? name) => this.CurrentValue;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
}

internal static class ImportTestHelpers
{
    public static IOptions<ImportConfig> CreateImportConfigOptions(Action<ImportConfig>? configure = null)
    {
        var config = new ImportConfig
        {
            IndexProvider = IndexProviderType.AzureSearch,
            LogFileDirectory = "Logs",
            LogFileJsonName = "import-log.json",
            ErrorEmailAddress = "alerts@example.com",
            LookUpDirectory = "Lookups",
            JobCacheDirectory = "JobCache",
            RunKey = "run-key",
            ImportContentType = "job",
            LookupCacheKeyPrefix = "Ph.Lookups.",
            DataSourceName = "Test ATS"
        };

        configure?.Invoke(config);

        return Options.Create(config);
    }

    public static TestOptionsMonitor<HostingSettings> CreateHostingSettings(bool debug = false)
    {
        return new TestOptionsMonitor<HostingSettings>(new HostingSettings
        {
            Debug = debug
        });
    }

    /// <summary>
    /// Creates an <see cref="IWebHostEnvironment"/> whose paths resolve under a unique in-memory-style root.
    /// The root directory is only created on disk when <paramref name="createOnDisk"/> is true.
    /// </summary>
    public static Mock<IWebHostEnvironment> CreateEnvironment(string rootPath, bool createOnDisk = false)
    {
        if (createOnDisk)
        {
            Directory.CreateDirectory(rootPath);
        }

        var env = new Mock<IWebHostEnvironment>();
        env.SetupProperty(x => x.ApplicationName, "Ph.Tests");
        env.SetupProperty(x => x.EnvironmentName, "UnitTests");
        env.SetupProperty(x => x.ContentRootPath, rootPath);
        env.SetupProperty(x => x.WebRootPath, rootPath);

        if (createOnDisk)
        {
            var provider = new PhysicalFileProvider(rootPath);
            env.SetupProperty(x => x.ContentRootFileProvider, provider);
            env.SetupProperty(x => x.WebRootFileProvider, provider);
        }

        return env;
    }

    /// <summary>
    /// Returns a unique path that will NOT be created on disk. Use when the SUT only needs a path string,
    /// not real filesystem I/O.
    /// </summary>
    public static string CreateVirtualRoot()
        => Path.Combine(Path.GetTempPath(), "ph-import-tests", Guid.NewGuid().ToString("N"));

    public static string CreateTempRoot()
    {
        var path = CreateVirtualRoot();
        Directory.CreateDirectory(path);
        return path;
    }

    public static void DeleteTempRoot(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}

internal sealed class TestManagementService : ManagementServiceBase<TestImportContent, TestNewContent>
{
    public TestManagementService(
        IDataRespositoryService<TestImportContent> dataRepositoryService,
        IContentMapperService<TestImportContent, TestNewContent> contentMapperService,
        IExternalDataService<TestNewContent> externalDataService,
        IOptions<ImportConfig> importConfig,
        ILogger<ManagementServiceBase<TestImportContent, TestNewContent>> logger,
        IImportHubClientService hubClientService,
        IHashCodeGenerator hashCodeGenerator,
        ICacheManagementService<TestImportContent> cacheManagementService,
        IRawLookupGenerationService<TestNewContent>? rawLookupGenerationService = null,
        IImportLogService? importLogService = null)
        : base(dataRepositoryService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService, rawLookupGenerationService, importLogService)
    {
    }

    public Func<ContentUpdateResult, bool, CancellationToken, Task<ContentCrudData<TestImportContent, INewContent>?>>? CreateCrudContentMapAsyncHandler { get; set; }

    public bool LastReceivedBypassSummarySkipRequested { get; private set; }

    public Func<ContentCrudData<TestImportContent, INewContent>, List<AlertModel>, CancellationToken, Task>? UpdateExistingContentAsyncHandler { get; set; }

    public Func<ContentCrudData<TestImportContent, INewContent>, List<AlertModel>, CancellationToken, Task>? DeleteExpiredContentAsyncHandler { get; set; }

    public Func<List<string>, List<AlertModel>, CancellationToken, Task>? DeleteExpiredContentIdsAsyncHandler { get; set; }

    public Func<TestImportContent, INewContent, bool>? HasTheSameHashHandler { get; set; }

    public int CreateCalls { get; private set; }

    public int UpdateCalls { get; private set; }

    public int DeleteCalls { get; private set; }

    public override Task<TestImportContent?> CreateContentFromAsync(TestNewContent content, List<AlertModel> alerts, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<TestImportContent?>(new TestImportContent
        {
            Id = content.Identifier,
            Identifier = content.Identifier,
            Title = content.Title,
            Hash = content.Identifier
        });
    }

    public override Task<ContentCrudData<TestImportContent, INewContent>> CreateCrudContentMapAsync(ContentUpdateResult contentUpdateResult, bool forceUpdate = false, CancellationToken cancellationToken = default, bool bypassSummarySkipRequested = false, bool manualTrigger = false)
    {
        this.LastReceivedBypassSummarySkipRequested = bypassSummarySkipRequested;
        this.LastReceivedManualTrigger = manualTrigger;

        if (this.CreateCrudContentMapAsyncHandler is null)
        {
            return Task.FromResult(new ContentCrudData<TestImportContent, INewContent>());
        }

        return this.CreateCrudContentMapAsyncHandler(contentUpdateResult, forceUpdate, cancellationToken)!;
    }

    public bool LastReceivedManualTrigger { get; private set; }

    public override async Task CreateNewContentAsync(ContentCrudData<TestImportContent, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default)
    {
        this.CreateCalls++;
        await base.CreateNewContentAsync(crudData, messages, cancellationToken);
    }

    public override async Task UpdateExistingContentAsync(ContentCrudData<TestImportContent, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default)
    {
        this.UpdateCalls++;

        if (this.UpdateExistingContentAsyncHandler is not null)
        {
            await this.UpdateExistingContentAsyncHandler(crudData, messages, cancellationToken);
        }
    }

    public override async Task DeleteExpiredContentAsync(ContentCrudData<TestImportContent, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default)
    {
        this.DeleteCalls++;

        if (this.DeleteExpiredContentAsyncHandler is not null)
        {
            await this.DeleteExpiredContentAsyncHandler(crudData, messages, cancellationToken);
        }
    }

    public override Task DeleteExpiredContentIdsAsync(List<string> ids, List<AlertModel> messages, CancellationToken cancellationToken = default)
    {
        if (this.DeleteExpiredContentIdsAsyncHandler is null)
        {
            return Task.CompletedTask;
        }

        return this.DeleteExpiredContentIdsAsyncHandler(ids, messages, cancellationToken);
    }

    public override bool HasTheSameHash(TestImportContent currentContent, INewContent newContent)
    {
        return this.HasTheSameHashHandler?.Invoke(currentContent, newContent) ?? false;
    }

    public Task<List<TestNewContent>> InvokeGetNewJobsWithSafetyCheckAsync(ContentUpdateResult result, CancellationToken cancellationToken = default)
        => this.GetNewJobsWithSafetyCheckAsync(result, cancellationToken);

    public Task<bool> InvokeShouldBypassSummarySkipAsync(bool forceUpdate, CancellationToken cancellationToken = default, bool bypassSummarySkipRequested = false, bool manualTrigger = false)
        => this.ShouldBypassSummarySkipAsync(forceUpdate, cancellationToken, bypassSummarySkipRequested, manualTrigger);

    public Task InvokeEnforceDeleteCapAsync(int deleteCount, int currentJobsCount, ContentUpdateResult contentUpdateResult, CancellationToken cancellationToken = default)
        => this.EnforceDeleteCapAsync(deleteCount, currentJobsCount, contentUpdateResult, cancellationToken);

    public Task<(List<TestNewContent> NewJobs, HashSet<string> UnchangedIds)> InvokeFetchNewJobsWithSignalsAsync(
        ContentUpdateResult contentUpdateResult,
        IReadOnlyList<TestImportContent> currentJobs,
        Func<TestImportContent, string?> extractIdentifier,
        Func<TestImportContent, DateTimeOffset?> extractSourceUpdatedAt,
        bool forceUpdate,
        bool bypassSummarySkip,
        CancellationToken cancellationToken = default,
        Func<string, string>? sanitizeSummaryIdentifier = null)
        => this.FetchNewJobsWithSignalsAsync(contentUpdateResult, currentJobs, extractIdentifier, extractSourceUpdatedAt, forceUpdate, bypassSummarySkip, cancellationToken, sanitizeSummaryIdentifier);

    public Task<List<TestNewContent>> InvokeDeDuplicateNewJobsIfConfiguredAsync(List<TestNewContent> jobs, Func<TestNewContent, string> keySelector, string systemName, ContentUpdateResult result, CancellationToken cancellationToken = default)
        => this.DeDuplicateNewJobsIfConfiguredAsync(jobs, keySelector, systemName, result, cancellationToken);

    public Task<Dictionary<string, TestNewContent>> InvokeBuildNewJobsByKeyAsync(List<TestNewContent> jobs, Func<TestNewContent, string> keySelector, string systemName, ContentUpdateResult result, CancellationToken cancellationToken = default)
        => this.BuildNewJobsByKeyAsync(jobs, keySelector, systemName, result, cancellationToken);

    public Task<List<AlertModel>> InvokeGenerateRawLookupsIfConfiguredAsync(IEnumerable<TestNewContent> newContent, CancellationToken cancellationToken = default)
        => this.GenerateRawLookupsIfConfiguredAsync(newContent, cancellationToken);
}

internal sealed class TestImportService : ImportServiceBase<TestImportContent, TestNewContent>
{
    public TestImportService(
        IContentManagementService<TestImportContent, TestNewContent> managementService,
        ILogger<ImportServiceBase<TestImportContent, TestNewContent>> logger,
        ISiteMapXmlService<TestImportContent> siteMapXmlService,
        ILookupGenerationService<TestImportContent> lookupGenerationService,
        IDataRespositoryService<TestImportContent> dataRepositoryService,
        IOptions<ImportConfig> importConfig,
        IImportHubClientService hubClientService,
        IMailService mailService,
        AppCaches appCaches,
        IWebHostEnvironment webHostEnvironment,
        IOptionsMonitor<HostingSettings> hostingSettings,
        IEmailBuilder emailBuilder,
        ICacheManagementService<TestImportContent> cacheManagementService,
        IImportLogService importLogService,
        IEventLookupGenerationService eventLookupGenerationService,
        IImportErrorThrottle<TestImportContent, TestNewContent>? errorThrottle = null)
        : base(managementService, logger, siteMapXmlService, lookupGenerationService, dataRepositoryService, importConfig, hubClientService, mailService, appCaches, webHostEnvironment, hostingSettings, emailBuilder, cacheManagementService, importLogService, eventLookupGenerationService, errorThrottle ?? new ImportErrorThrottle<TestImportContent, TestNewContent>())
    {
    }

    public bool CallBaseGenerateSitemapAsync { get; set; }

    public bool CallBaseGenerateLookupsAsync { get; set; }

    public bool CallBaseClearCachesAsync { get; set; }

    public bool CallBaseWriteLogFileAsync { get; set; }

    public TimeSpan OverrideUpdateDelay { get; set; } = TimeSpan.Zero;

    public int GenerateSitemapCallCount { get; private set; }

    public int GenerateLookupsCallCount { get; private set; }

    public int ClearCachesCallCount { get; private set; }

    public int WriteLogFileCallCount { get; private set; }

    public override TimeSpan UpdateDelay => this.OverrideUpdateDelay;

    public override async Task GenerateSitemapAsync(IEnumerable<TestImportContent> vacancies, string baseUrl, ImportResponse response, CancellationToken cancellationToken)
    {
        this.GenerateSitemapCallCount++;

        if (this.CallBaseGenerateSitemapAsync)
        {
            await base.GenerateSitemapAsync(vacancies, baseUrl, response, cancellationToken);
        }
    }

    public override async Task GenerateLookupsAsync(IEnumerable<TestImportContent> vacancies, ImportResponse response, CancellationToken cancellationToken)
    {
        this.GenerateLookupsCallCount++;

        if (this.CallBaseGenerateLookupsAsync)
        {
            await base.GenerateLookupsAsync(vacancies, response, cancellationToken);
        }
    }

    public override async Task ClearCachesAsync(ImportResponse response, List<TestImportContent> jobs, CancellationToken cancellationToken = default)
    {
        this.ClearCachesCallCount++;

        if (this.CallBaseClearCachesAsync)
        {
            await base.ClearCachesAsync(response, jobs, cancellationToken);
        }
    }

    public override async Task WriteLogFileAsync(ImportResponse response, string baseUrl, CancellationToken cancellationToken)
    {
        this.WriteLogFileCallCount++;

        if (this.CallBaseWriteLogFileAsync)
        {
            await base.WriteLogFileAsync(response, baseUrl, cancellationToken);
        }
    }
}
