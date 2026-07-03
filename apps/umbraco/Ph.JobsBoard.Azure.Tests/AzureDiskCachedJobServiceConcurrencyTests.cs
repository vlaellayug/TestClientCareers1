using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Ph.Azure.Search.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Azure.Services;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Azure.Tests
{
    /// <summary>
    /// Regression test for the cross-request data race in <see cref="AzureDiskCachedJobService.GetJobById(JobDetail, string, HttpRequest, string, bool, CancellationToken)"/>.
    ///
    /// The headless <c>/jobs/{id}</c> controller resolves a single shared <see cref="JobDetail"/> from
    /// Umbraco's published cache (<c>siteService.GetJobDetailPage()</c>) and hands it to the service, which
    /// maps the Azure job onto it and returns it. When two requests for different jobs overlap in time,
    /// they mutate the same instance and one request can serialise another request's job data — which is
    /// exactly the "asked for r-00567, got r-00015" symptom seen in production. It never reproduces for a
    /// single isolated request.
    /// </summary>
    [TestClass]
    public sealed class AzureDiskCachedJobServiceConcurrencyTests
    {
        private const int Concurrency = 12;

        [TestMethod]
        public async Task GetJobById_ConcurrentRequestsForDifferentJobs_DoNotCrossContaminate()
        {
            // Give the pool enough threads for every request to sit at the barrier simultaneously.
            ThreadPool.SetMinThreads(Concurrency + 8, Concurrency + 8);

            var fallback = Mock.Of<IPublishedValueFallback>();

            // The single shared "job detail holding page" — mirrors what siteService.GetJobDetailPage()
            // hands back from Umbraco's shared published cache to every concurrent request.
            var sharedPage = CreateJobDetailPage(fallback);

            // The mapper writes the job identity onto the target, then waits at a barrier until every
            // concurrent request has written. If the target is shared, the field now holds the last
            // writer's id for everyone → cross-contamination on read-back.
            using var barrier = new Barrier(Concurrency);
            var mapper = new BarrierMapper(barrier);

            // Pre-seed the hot in-memory cache so GetHotAsync returns immediately without disk/search I/O,
            // keeping the test focused on the mutation. Key format matches DiskCachedJobServiceBase.MemKey.
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var ids = Enumerable.Range(0, Concurrency).Select(i => $"r-{i:00000}").ToArray();
            foreach (var id in ids)
            {
                memoryCache.Set($"{id}:en:False", new AzureJobWithRelated { Id = id, OriginalId = id.ToUpperInvariant(), Title = id });
            }

            var service = new AzureDiskCachedJobService(
                Mock.Of<IAzureSearchService>(),
                Mock.Of<IRelatedJobsService>(),
                mapper,
                NullLogger<AzureDiskCachedJobService>.Instance,
                Mock.Of<ICacheManagementService<AzureJob>>(),
                new SearchStateService(NullLogger<SearchStateService>.Instance),
                memoryCache,
                fallback);

            // Act — fire every request concurrently, each asking for a distinct job id.
            var tasks = ids.Select(id => Task.Run(async () =>
            {
                var job = await service.GetJobById(sharedPage, id, CreateCleanRequest(), "en", includeRelated: false);
                return (requested: id, returned: job?.Identifier ?? "<null>");
            })).ToArray();

            var results = await Task.WhenAll(tasks);

            // Assert — every request must get back exactly the job it asked for.
            var contaminated = results.Where(r => r.requested != r.returned).ToList();
            Assert.AreEqual(
                0,
                contaminated.Count,
                "Concurrent job requests cross-contaminated via a shared mutable JobDetail: " +
                string.Join(", ", contaminated.Select(c => $"asked {c.requested} → got {c.returned}")));
        }

        private static JobDetail CreateJobDetailPage(IPublishedValueFallback fallback)
        {
            var content = new Mock<IPublishedContent>(MockBehavior.Loose);
            content.SetupGet(x => x.ContentType).Returns(Mock.Of<IPublishedContentType>());
            return new JobDetail(content.Object, fallback);
        }

        private static HttpRequest CreateCleanRequest()
        {
            var request = new DefaultHttpContext().Request;
            // A normal UA so the IsMalicious()/IsABadBot() guards don't short-circuit to null.
            request.Headers.UserAgent = "Mozilla/5.0 (concurrency-test)";
            return request;
        }

        /// <summary>
        /// Test mapper that sets the identity then synchronises all concurrent callers at a barrier
        /// before any of them reads back — deterministically surfacing shared-instance contamination.
        /// </summary>
        private sealed class BarrierMapper : IJobMapperService<AzureJobWithRelated>
        {
            private readonly Barrier _barrier;

            public BarrierMapper(Barrier barrier) => _barrier = barrier;

            public void MapToUmbracoJob(AzureJobWithRelated azureJob, JobDetail umbracoJob, HttpRequest request, string culture)
            {
                umbracoJob.Identifier = azureJob.Id;
                // Wait until every concurrent request has written its own id onto its target.
                _barrier.SignalAndWait(TimeSpan.FromSeconds(15));
            }
        }
    }
}
