using Moq;
using Ph.Ats.Greenhouse.Services;
using Ph.EasyApply.Abstractions.Models;
using Ph.Import.Ats.Greenhouse.EasyApply;
using Ph.Rest;

namespace Ph.Ats.Greenhouse.Tests.Applications
{
    [TestClass]
    public class GreenhouseDirectApplicationFormSourceTests
    {
        [TestMethod]
        public async Task GetFormSourceDataAsync_MapsGreenhouseJobIntoGenericSourceData()
        {
            var job = GreenhouseTestData.CreateJob();
            var rawJson = System.Text.Json.JsonSerializer.Serialize(job);
            var service = new Mock<IGreenhouseJobBoardService>();

            service
                .Setup(x => x.GetJobDetail("7469391", true, false, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<Greenhouse.Models.GreenhouseJob>
                {
                    Success = true,
                    Model = job,
                    Json = rawJson
                });

            var source = new GreenhouseDirectApplicationFormSource(service.Object);

            var result = await source.GetFormSourceDataAsync(new ApplicationFormSourceRequest
            {
                JobId = "7469391",
                LanguageCode = "en-GB"
            }, CancellationToken.None);

            Assert.AreEqual("7469391", result.JobId);
            Assert.AreEqual("3317200", result.OriginalId);
            Assert.AreEqual("R11396", result.Reference);
            Assert.AreEqual(job.Title, result.Title);
            Assert.AreEqual(rawJson, result.RawQuestionnairePayload);
            Assert.AreEqual("greenhouse-job-board-job-v1", result.PayloadFormat);
            Assert.AreEqual("true", result.JobAttributes["educationRequired"]);
            Assert.AreEqual("true", result.JobAttributes["employmentRequired"]);
            Assert.AreEqual("Remote - Canada: Select locations", result.LocationDisplay);
        }
    }
}
