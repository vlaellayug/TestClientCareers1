using Ph.BasePackage.Core;
using JobsContent = Ph.Ats.SmartRecruiters.Models.Json.JobsApi.Content;

namespace Ph.Ats.SmartRecruiters.Tests.JobsApi
{
    [TestClass]
    public class JobsServiceTests
    {
        [TestMethod]
        public async Task GetJobsList_AddsPagingAndPublicPostingStatusQuery()
        {
            var handler = new QueueHttpMessageHandler(SmartRecruitersTestFactory.JsonResponse("""
                {"totalFound":0,"offset":0,"limit":25,"nextPageId":"","content":[]}
                """));
            var service = SmartRecruitersTestFactory.CreateJobsService(handler);

            var result = await service.GetJobsList(limit: 25, pageId: "next-page");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("https://api.smartrecruiters.test/jobs?limit=25&pageId=next-page&postingStatus=PUBLIC", handler.Requests.Single().RequestUri!.AbsoluteUri);
        }

        [TestMethod]
        public async Task GetJobDetailById_RejectsNonPublicPostingStatus()
        {
            var handler = new QueueHttpMessageHandler(SmartRecruitersTestFactory.JsonResponse("""
                {"id":"job-1","title":"Developer","refNumber":"SR-1","status":"CREATED","postingStatus":"INTERNAL"}
                """));
            var service = SmartRecruitersTestFactory.CreateJobsService(handler);

            var result = await service.GetJobDetailById("job-1");

            Assert.IsFalse(result.Success);
            Assert.IsNotNull(result.ErrorMessage);
            Assert.Contains("Posting Status is not PUBLIC", result.ErrorMessage);
        }

        [TestMethod]
        public async Task GetJobDetailById_RejectsIgnoredJobStatus()
        {
            var handler = new QueueHttpMessageHandler(SmartRecruitersTestFactory.JsonResponse("""
                {"id":"job-1","title":"Developer","refNumber":"SR-1","status":"ON_HOLD","postingStatus":"PUBLIC"}
                """));
            var service = SmartRecruitersTestFactory.CreateJobsService(handler);

            var result = await service.GetJobDetailById("job-1");

            Assert.IsFalse(result.Success);
            Assert.IsNotNull(result.ErrorMessage);
            Assert.Contains("ignore list", result.ErrorMessage);
        }

        [TestMethod]
        public async Task GetAllJobsList_FollowsNextPageAndPrunesIgnoredStatuses()
        {
            var handler = new QueueHttpMessageHandler(
                SmartRecruitersTestFactory.JsonResponse("""
                    {"totalFound":3,"offset":0,"limit":100,"nextPageId":"page-2","content":[
                        {"id":"job-1","title":"One","refNumber":"SR-1","status":"CREATED","postingStatus":"PUBLIC"},
                        {"id":"job-2","title":"Two","refNumber":"SR-2","status":"CANCELLED","postingStatus":"PUBLIC"}
                    ]}
                    """),
                SmartRecruitersTestFactory.JsonResponse("""
                    {"totalFound":3,"offset":0,"limit":100,"nextPageId":"","content":[
                        {"id":"job-3","title":"Three","refNumber":"SR-3","status":"FILLED","postingStatus":"PUBLIC"}
                    ]}
                    """));
            var service = SmartRecruitersTestFactory.CreateJobsService(handler);

            List<JobsContent> jobs = await service.GetAllJobsList();

            CollectionAssert.AreEqual(new[] { "job-1", "job-3" }, jobs.Select(x => x.Id).ToArray());
            Assert.AreEqual("https://api.smartrecruiters.test/jobs?limit=100&postingStatus=PUBLIC", handler.Requests[0].RequestUri!.AbsoluteUri);
            Assert.AreEqual("https://api.smartrecruiters.test/jobs?limit=100&pageId=page-2&postingStatus=PUBLIC", handler.Requests[1].RequestUri!.AbsoluteUri);
        }

        [TestMethod]
        public async Task GetJobsByIdsAsync_DeduplicatesAndSkipsBlankIds()
        {
            var handler = new QueueHttpMessageHandler(
                SmartRecruitersTestFactory.JsonResponse("""
                    {"id":"job-1","title":"One","refNumber":"SR-1","status":"CREATED","postingStatus":"PUBLIC"}
                    """),
                SmartRecruitersTestFactory.JsonResponse("""
                    {"id":"job-2","title":"Two","refNumber":"SR-2","status":"CREATED","postingStatus":"PUBLIC"}
                    """));
            var service = SmartRecruitersTestFactory.CreateJobsService(handler);

            var result = await service.GetJobsByIdsAsync(["job-1", "", "job-1", "job-2"], batchSize: 20);

            Assert.IsTrue(result.HasData);
            CollectionAssert.AreEqual(new[] { "job-1", "job-2" }, result.Data.Select(x => x.Id).ToArray());
            CollectionAssert.AreEqual(new[]
            {
                "https://api.smartrecruiters.test/jobs/job-1",
                "https://api.smartrecruiters.test/jobs/job-2"
            }, handler.Requests.Select(x => x.RequestUri!.AbsoluteUri).ToArray());
        }

        [TestMethod]
        public void JobDetail_SourceChangeSignal_UsesUpdatedOnAsUtcOffset()
        {
            var job = new Ph.Ats.SmartRecruiters.Models.Json.JobsApi.JobDetail
            {
                Id = "job-1",
                UpdatedOn = new DateTime(2026, 5, 26, 9, 30, 0)
            };

            var signalled = (ISourceChangeSignal)job;

            Assert.AreEqual(new DateTimeOffset(2026, 5, 26, 9, 30, 0, TimeSpan.Zero), signalled.SourceUpdatedAt);
        }
    }
}
