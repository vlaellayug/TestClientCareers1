using Ph.BasePackage.Models;
using PostingContent = Ph.Ats.SmartRecruiters.Models.Json.Posting.Content;

namespace Ph.Ats.SmartRecruiters.Tests.PostingApi
{
    [TestClass]
    public class PostingServiceTests
    {
        [TestMethod]
        public async Task GetPostingsList_UsesCompanyIdentifierAndPagingQuery()
        {
            var handler = new QueueHttpMessageHandler(SmartRecruitersTestFactory.JsonResponse("""
                {"offset":20,"limit":10,"totalFound":0,"content":[]}
                """));
            var service = SmartRecruitersTestFactory.CreatePostingService(handler);

            var result = await service.GetPostingsList(limit: 10, offset: 20);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("https://api.smartrecruiters.test/v1/companies/happydance/postings?limit=10&offset=20", handler.Requests.Single().RequestUri!.AbsoluteUri);
        }

        [TestMethod]
        public async Task GetAllPostingsList_FollowsOffsetsUntilTotalFound()
        {
            var handler = new QueueHttpMessageHandler(
                SmartRecruitersTestFactory.JsonResponse("""
                    {"offset":0,"limit":100,"totalFound":3,"content":[
                        {"id":"post-1","name":"One","refNumber":"SR-1"},
                        {"id":"post-2","name":"Two","refNumber":"SR-2"}
                    ]}
                    """),
                SmartRecruitersTestFactory.JsonResponse("""
                    {"offset":100,"limit":100,"totalFound":3,"content":[
                        {"id":"post-3","name":"Three","refNumber":"SR-3"}
                    ]}
                    """));
            var service = SmartRecruitersTestFactory.CreatePostingService(handler);

            List<PostingContent> postings = await service.GetAllPostingsList();

            CollectionAssert.AreEqual(new[] { "post-1", "post-2", "post-3" }, postings.Select(x => x.Id).ToArray());
            Assert.AreEqual("https://api.smartrecruiters.test/v1/companies/happydance/postings?limit=100&offset=0", handler.Requests[0].RequestUri!.AbsoluteUri);
            Assert.AreEqual("https://api.smartrecruiters.test/v1/companies/happydance/postings?limit=100&offset=100", handler.Requests[1].RequestUri!.AbsoluteUri);
        }

        [TestMethod]
        public async Task GetAllPostingsWithDetails_WhenBelowMinimumExpectedJobs_AddsDangerAlertAndSkipsDetails()
        {
            var config = SmartRecruitersTestFactory.CreateConfig();
            config.MinExpectedJobs = 2;
            var handler = new QueueHttpMessageHandler(SmartRecruitersTestFactory.JsonResponse("""
                {"offset":0,"limit":100,"totalFound":1,"content":[{"id":"post-1","name":"One","refNumber":"SR-1"}]}
                """));
            var service = SmartRecruitersTestFactory.CreatePostingService(handler, config);

            var result = await service.GetAllPostingsWithDetails();

            Assert.IsFalse(result.HasData);
            Assert.AreEqual(1, result.Alerts.Count);
            Assert.AreEqual(AlertType.Danger, result.Alerts.Single().AlertType);
            Assert.AreEqual(1, handler.Requests.Count);
        }

        [TestMethod]
        public async Task GetAllPostingsWithDetails_ReturnsSuccessfulDetails()
        {
            var handler = new QueueHttpMessageHandler(
                SmartRecruitersTestFactory.JsonResponse("""
                    {"offset":0,"limit":100,"totalFound":2,"content":[
                        {"id":"post-1","name":"One","refNumber":"SR-1"},
                        {"id":"post-2","name":"Two","refNumber":"SR-2"}
                    ]}
                    """),
                SmartRecruitersTestFactory.JsonResponse("""
                    {"id":"post-1","name":"One","refNumber":"SR-1","active":true,"visibility":"PUBLIC"}
                    """),
                SmartRecruitersTestFactory.JsonResponse("""
                    {"id":"post-2","name":"Two","refNumber":"SR-2","active":false,"visibility":"PUBLIC"}
                    """));
            var service = SmartRecruitersTestFactory.CreatePostingService(handler);

            var result = await service.GetAllPostingsWithDetails();

            Assert.IsTrue(result.HasData);
            CollectionAssert.AreEqual(new[] { "post-1", "post-2" }, result.Data.Select(x => x.Id).ToArray());
            Assert.AreEqual("https://api.smartrecruiters.test/v1/companies/happydance/postings/post-1", handler.Requests[1].RequestUri!.AbsoluteUri);
            Assert.AreEqual("https://api.smartrecruiters.test/v1/companies/happydance/postings/post-2", handler.Requests[2].RequestUri!.AbsoluteUri);
        }

        [TestMethod]
        public async Task SearchJobsAsync_WithReference_ReturnsUnsupportedAlertWithoutCallingApi()
        {
            var handler = new QueueHttpMessageHandler();
            var service = SmartRecruitersTestFactory.CreatePostingService(handler);

            var result = await service.SearchJobsAsync(id: null, reference: "SR-1", keyword: null, CancellationToken.None);

            Assert.IsFalse(result.HasData);
            Assert.AreEqual(AlertType.Danger, result.Alerts.Single().AlertType);
            Assert.AreEqual(0, handler.Requests.Count);
        }

        [TestMethod]
        public async Task SearchJobsAsync_WithKeywordMapsPostingSummariesAndAddsHundredResultNotice()
        {
            var content = string.Join(",", Enumerable.Range(1, 100).Select(i =>
                $"{{\"id\":\"post-{i}\",\"name\":\"Role {i}\",\"refNumber\":\"SR-{i}\",\"releasedDate\":\"2026-05-26T09:00:00Z\",\"visibility\":\"PUBLIC\",\"location\":{{\"city\":\"London\",\"country\":\"UK\"}}}}"));
            var handler = new QueueHttpMessageHandler(SmartRecruitersTestFactory.JsonResponse(
                $"{{\"offset\":0,\"limit\":100,\"totalFound\":100,\"content\":[{content}]}}"));
            var service = SmartRecruitersTestFactory.CreatePostingService(handler);

            var result = await service.SearchJobsAsync(id: null, reference: null, keyword: "engineer", CancellationToken.None);

            Assert.IsTrue(result.HasData);
            Assert.AreEqual(100, result.Data.Count);
            Assert.AreEqual("post-1", result.Data[0].Id);
            Assert.AreEqual("Role 1", result.Data[0].Title);
            Assert.AreEqual("London UK", result.Data[0].Location);
            Assert.AreEqual(AlertType.Info, result.Alerts.Single().AlertType);
            Assert.AreEqual("https://api.smartrecruiters.test/v1/companies/happydance/postings?q=engineer&limit=100", handler.Requests.Single().RequestUri!.AbsoluteUri);
        }
    }
}
