using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.Greenhouse.EasyApply;
using Ph.Ats.Greenhouse.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.Rest;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.Greenhouse.Tests.Applications
{
    [TestClass]
    public class GreenhouseApplicationProviderAdapterTests
    {
        [TestMethod]
        public async Task ValidateAsync_ThrowsNotSupportedException()
        {
            var adapter = CreateAdapter();

            await Assert.ThrowsExactlyAsync<NotSupportedException>(() =>
                adapter.ValidateAsync("validatePhone", new ApplicationValidationRequest(), null, CancellationToken.None));
        }

        [TestMethod]
        public async Task GetStatusAsync_ThrowsNotSupportedException()
        {
            var adapter = CreateAdapter();

            var ex = await Assert.ThrowsExactlyAsync<NotSupportedException>(() =>
                adapter.GetStatusAsync("candidate", "job", null, CancellationToken.None));

            Assert.AreEqual("Greenhouse status checks are not supported by the current integration.", ex.Message);
        }

        [TestMethod]
        public async Task SubmitAsync_WhenGreenhouseReturnsClosedJob_ThrowsFriendlyMessage()
        {
            var greenhouseService = new Mock<IGreenhouseJobBoardService>();
            greenhouseService
                .Setup(x => x.SubmitApplication("7469391", It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<Greenhouse.Models.ApplicationResponse>
                {
                    Success = false,
                    StatusCode = System.Net.HttpStatusCode.UnprocessableEntity,
                    ErrorMessage = "Job is not live"
                });

            var adapter = CreateAdapter(greenhouseService: greenhouseService);

            var ex = await Assert.ThrowsExactlyAsync<ApplicationSubmissionException>(() =>
                adapter.SubmitAsync(new ApplicationSubmitRequest
                {
                    JobId = "7469391",
                    FormId = "greenhouse-7469391"
                }, null, CancellationToken.None));

            Assert.AreEqual(ApplicationSubmissionErrorCode.InvalidRequest, ex.Code);
            Assert.AreEqual("Sorry, this position has closed and is no longer accepting applications.", ex.Message);
        }

        [TestMethod]
        public async Task GenerateRawPayloadAsync_ReturnsJsonPayloadIncludingResumeAttachment()
        {
            var adapter = CreateAdapter();
            var request = new ApplicationSubmitRequest
            {
                JobId = "7469391",
                FormId = "greenhouse-7469391",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "firstName", FieldId = "firstName", Value = "Jane" },
                    new ApplicationSubmissionValueDto { Name = "lastName", FieldId = "lastName", Value = "Doe" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", FieldId = "emailAddress", Value = "jane@example.com" }
                ],
                Files =
                [
                    new ApplicationSubmissionFileDto
                    {
                        Name = "cvFile",
                        FileName = "resume.pdf",
                        ContentType = "application/pdf",
                        Base64 = "dGVzdC1maWxl"
                    }
                ]
            };

            var result = await adapter.GenerateRawPayloadAsync(request, null, CancellationToken.None);
            var payload = JsonNode.Parse(result.RawPayload)?.AsObject();

            Assert.IsNotNull(payload);
            Assert.AreEqual("application/json", result.ContentType);
            Assert.AreEqual("json", result.Format);
            Assert.AreEqual("dGVzdC1maWxl", payload["resume_content"]?.GetValue<string>());
            Assert.AreEqual("resume.pdf", payload["resume_content_filename"]?.GetValue<string>());
            Assert.AreEqual("application/pdf", payload["resume_content_mimetype"]?.GetValue<string>());
        }

        private static GreenhouseApplicationProviderAdapter CreateAdapter(
            Mock<IGreenhouseJobBoardService>? greenhouseService = null,
            GreenhouseListService? greenhouseListService = null)
        {
            greenhouseService ??= new Mock<IGreenhouseJobBoardService>();

            // Updated line here:
            greenhouseListService ??= (GreenhouseListService)RuntimeHelpers.GetUninitializedObject(typeof(GreenhouseListService));

            var builder = new GreenhouseApplicationFormBuilder(
                Options.Create(new FeaturesConfig()),
                CreateDictionaryFactory(),
                NullLogger<GreenhouseApplicationFormBuilder>.Instance);

            return new GreenhouseApplicationProviderAdapter(
                builder,
                new GreenhouseApplicationSubmissionMapper(),
                greenhouseService.Object,
                greenhouseListService);
        }

        private static ICultureDictionaryFactory CreateDictionaryFactory()
        {
            var dictionaryFactory = new Mock<ICultureDictionaryFactory>(MockBehavior.Strict);
            var dictionary = new Mock<ICultureDictionary>(MockBehavior.Strict);

            dictionary
                .Setup(x => x[It.IsAny<string>()])
                .Returns((string key) => key);

            dictionaryFactory
                .Setup(x => x.CreateDictionary())
                .Returns(dictionary.Object);

            return dictionaryFactory.Object;
        }
    }
}
