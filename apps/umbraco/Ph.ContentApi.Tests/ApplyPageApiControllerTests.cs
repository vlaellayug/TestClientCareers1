using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Core;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Controllers.Apply;
using Ph.ContentApi.Services;
using Ph.JobsBoard.Apply;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public sealed class ApplyPageApiControllerTests
    {
        [TestMethod]
        public void GetApplicationCompletedData_ReturnsOkWhenChecksumMatches()
        {
            var applicationDataService = new Mock<IApplicationDataService>(MockBehavior.Strict);
            IApplyData? storedData = new TestApplyData
            {
                ApplicationId = "app-1",
                JobId = "job-1",
                JobReference = "REF-1",
                JobTitle = "Developer",
                FirstName = "Jane",
                LastName = "Doe",
                Success = true
            };

            applicationDataService
                .Setup(x => x.TryGetApplicationData("app-1", out storedData))
                .Returns(true);
            applicationDataService
                .Setup(x => x.ValidateChecksum(storedData, "hash-1"))
                .Returns(true);

            var controller = CreateController(applicationDataService.Object);

            var result = controller.GetApplicationCompletedData("app-1", "hash-1");

            var ok = result as OkObjectResult;
            Assert.IsNotNull(ok);
            var response = ok.Value as ApplicationCompletionDataResponse;
            Assert.IsNotNull(response);
            Assert.AreEqual("Developer", response.JobTitle);
            Assert.AreEqual("Jane", response.FirstName);
        }

        [TestMethod]
        public void GetApplicationCompletedData_ReturnsBadRequestWhenChecksumIsInvalid()
        {
            var applicationDataService = new Mock<IApplicationDataService>(MockBehavior.Strict);
            IApplyData? storedData = new TestApplyData
            {
                ApplicationId = "app-1",
                JobId = "job-1",
                JobReference = "REF-1",
                JobTitle = "Developer",
                FirstName = "Jane",
                LastName = "Doe",
                Success = true
            };

            applicationDataService
                .Setup(x => x.TryGetApplicationData("app-1", out storedData))
                .Returns(true);
            applicationDataService
                .Setup(x => x.ValidateChecksum(storedData, "bad-hash"))
                .Returns(false);

            var controller = CreateController(applicationDataService.Object);

            var result = controller.GetApplicationCompletedData("app-1", "bad-hash");

            var problem = result as ObjectResult;
            Assert.IsNotNull(problem);
            Assert.AreEqual(StatusCodes.Status400BadRequest, problem.StatusCode);
        }

        private static ApplyPageApiController CreateController(IApplicationDataService applicationDataService)
        {
            var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
            return new ApplyPageApiController(
                accessor,
                Mock.Of<IContentJsonSerializationService>(),
                Enumerable.Empty<IApplyPageProvider>(),
                Options.Create(new FeaturesConfig()),
                Mock.Of<IDefaultLanguageService>(),
                applicationDataService,
                Mock.Of<IPublicAccessService>(),
                Mock.Of<IPublishedUrlProvider>());
        }

        private sealed class TestApplyData : IApplyData
        {
            public string ApplicationId { get; set; } = string.Empty;

            public string JobReference { get; set; } = string.Empty;

            public string JobId { get; set; } = string.Empty;

            public string JobTitle { get; set; } = string.Empty;

            public string FirstName { get; set; } = string.Empty;

            public string LastName { get; set; } = string.Empty;

            public string? Message { get; set; }

            public string? Oucome { get; set; }

            public string? RejectionReason { get; set; }

            public bool Success { get; set; }

            public Dictionary<string, string>? AdditionalData { get; } = new(StringComparer.OrdinalIgnoreCase);
        }
    }
}
