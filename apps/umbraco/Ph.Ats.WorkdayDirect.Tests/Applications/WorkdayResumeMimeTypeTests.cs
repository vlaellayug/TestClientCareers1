using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Services;

namespace Ph.Ats.WorkdayDirect.Tests.Applications
{
    /// <summary>
    /// Verifies that the resume attachment on the Workday application request carries a MIME (content) type
    /// reference. Without it, Workday cannot render the correct file icon or preview the resume inline for
    /// recruiters and instead forces a download. Workday expects the reference ID typed as
    /// <c>Content_Type_ID</c> (for example <c>application/pdf</c>), not a WID.
    /// </summary>
    [TestClass]
    public sealed class WorkdayResumeMimeTypeTests
    {
        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenContentTypeSupplied_SendsMimeTypeReference()
        {
            var sut = CreateRequestCreator();

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData("application/pdf"), "en-US", TestContext.CancellationToken);

            Assert.Contains("<bsvc:Mime_Type_Reference>", xml);
            Assert.Contains(
                "<bsvc:ID bsvc:type=\"Content_Type_ID\">application/pdf</bsvc:ID>",
                xml);
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenNoContentTypeSupplied_OmitsMimeTypeReference()
        {
            var sut = CreateRequestCreator();

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData(contentType: null), "en-US", TestContext.CancellationToken);

            Assert.IsFalse(xml.Contains("Mime_Type_Reference", StringComparison.Ordinal));
        }

        private static ApplicationRequestCreator CreateRequestCreator()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetDefaultRecruitingStageAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateReference("wid-stage-123", "REVIEW"));
            integrationsService
                .Setup(x => x.GetDefaultLanguageAbilityTypeAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync((WorkdayReference?)null);

            var applicantSourceService = new Mock<IApplicantSourceService>(MockBehavior.Strict);
            applicantSourceService
                .Setup(x => x.GetApplicantSourceOrDefault(null, "en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync((Ph.Ats.WorkdayDirect.Soap.Models.Apply.SourceReference?)null);

            return new ApplicationRequestCreator(
                Options.Create(new WorkdayConfig
                {
                    DefaultLanguageCode = "en",
                    Auth = new WorkdayAuth
                    {
                        ClientId = "client-id",
                        ClientSecret = "client-secret"
                    },
                    RefreshTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["en"] = "refresh-token"
                    },
                    Endpoints = new WorkdayEndpoints
                    {
                        ServiceBase = new Uri("https://example.com/ccx/"),
                        Tenant = "tenant",
                        Soap = new SoapConfig(),
                        Rest = new RestConfig(),
                        Raas = new RaaSConfig()
                    },
                    Mapping = new WorkdayMapping(),
                    Apply = new WorkdayApply
                    {
                        InitialRecruitingStage = "REVIEW"
                    },
                    XmlTemplatesRootPath = "App_Plugins/Workday",
                    JobPostingSiteId = "External"
                }),
                integrationsService.Object,
                applicantSourceService.Object);
        }

        private static CandidateApplicationData CreateCandidateApplicationData(string? contentType)
        {
            return new CandidateApplicationData
            {
                JobId = "R0019205",
                GdprConsent = new CandidateGdprConsent
                {
                    Given = true
                },
                Candidate = new CandidateDetails
                {
                    FirstName = "Robert",
                    LastName = "Robertson",
                    EmailAddress = "test@example.com",
                    PhoneNumber = "+447700900123",
                    PhoneTypeReference = "wid-phone-type-123",
                    PhoneCodeReference = "wid-phone-code-123"
                },
                Attachments =
                [
                    new CandidateAttachment
                    {
                        FileName = "resume.pdf",
                        FileContent = "base64content",
                        FileType = "Resume",
                        ContentType = contentType
                    }
                ]
            };
        }

        private static WorkdayReference CreateReference(string wid, string value)
        {
            return new WorkdayReference
            {
                Reference = new WorkdayField(wid, "Recruiting_Stage_ID", value),
                Name = value,
                DataId = wid,
                DataType = "Recruiting_Stage_ID",
                DataDescriptor = value
            };
        }

        public TestContext TestContext { get; set; } = null!;
    }
}
