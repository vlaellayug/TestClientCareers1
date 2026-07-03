using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.EasyApply;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Models.Test;
using Ph.Ats.WorkdayDirect.Services;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.WorkdayDirect.Tests.Applications
{
    [TestClass]
    public sealed class WorkdayRecruitingStageTests
    {
        [TestMethod]
        public void Map_DoesNotStampConfiguredRecruitingStage()
        {
            var sut = new WorkdayApplicationSubmissionMapper();

            var result = sut.Map(new ApplicationSubmitRequest
            {
                FormId = "workday-R0019205",
                JobId = "r0019205",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "firstName", Value = "Test" },
                    new ApplicationSubmissionValueDto { Name = "lastName", Value = "Candidate" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", Value = "candidate@happydance.love" }
                ],
                Files = [],
                Meta = new Dictionary<string, string?>()
            });

            Assert.IsNull(result.RecruitingStage);
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_ResolvesConfiguredStageToWid()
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

            var sut = CreateRequestCreator(integrationsService, applicantSourceService, "REVIEW");

            var xml = await sut.GenerateSoapRequestXmlAsync(CreateCandidateApplicationData(), "en-US", TestContext.CancellationToken);

            Assert.Contains("<bsvc:Stage_Reference>", xml);
            Assert.Contains("<bsvc:ID bsvc:type=\"WID\">wid-stage-123</bsvc:ID>", xml);
            Assert.IsFalse(xml.Contains(">REVIEW</bsvc:ID>", StringComparison.Ordinal));

            integrationsService.VerifyAll();
            applicantSourceService.VerifyAll();
        }

        [TestMethod]
        public async Task GenerateSoapRequestAsync_WhenConfiguredStageCannotBeResolved_ThrowsClearError()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetDefaultRecruitingStageAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync((WorkdayReference?)null);

            var applicantSourceService = new Mock<IApplicantSourceService>(MockBehavior.Strict);
            var sut = CreateRequestCreator(integrationsService, applicantSourceService, "REVIEW");

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.GenerateSoapRequestAsync(CreateCandidateApplicationData(), "en-US", TestContext.CancellationToken));

            Assert.Contains("Unable to resolve Workday recruiting stage 'REVIEW'", exception.Message);

            integrationsService.VerifyAll();
            applicantSourceService.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_IncludesResumeAttachmentDataWhenCvAttachmentPresent()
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

            var sut = CreateRequestCreator(integrationsService, applicantSourceService, "REVIEW");

            var xml = await sut.GenerateSoapRequestXmlAsync(ApplicationTestData.GetMockApplicationData(includeCv: true), "en-US", TestContext.CancellationToken);

            Assert.Contains("<bsvc:Resume_Attachment_Data>", xml);
            Assert.Contains("<bsvc:Filename>Test_CV.docx</bsvc:Filename>", xml);
            Assert.Contains("<bsvc:File_Content>", xml);

            integrationsService.VerifyAll();
            applicantSourceService.VerifyAll();
        }

        [TestMethod]
        public void Map_PreservesRawQuestionnaireOrderWhenProvided()
        {
            var sut = new WorkdayApplicationSubmissionMapper();

            var result = sut.Map(WorkdayApplicationTestData.CreateQuestionnaireSubmissionWithRawOrder());

            var questionnaire = result.ScreeningQuestionnaires!.Single();
            var answer = questionnaire.Answers.Single();

            Assert.AreEqual("a", answer.Order);
            Assert.AreEqual("QUESTION_MULTIPLE_CHOICE_ANSWER-3-1470", answer.Answers.Single());
        }

        private static ApplicationRequestCreator CreateRequestCreator(
            Mock<IWorkdayIntegrationsService> integrationsService,
            Mock<IApplicantSourceService> applicantSourceService,
            string initialRecruitingStage)
        {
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
                        InitialRecruitingStage = initialRecruitingStage
                    },
                    XmlTemplatesRootPath = "App_Plugins/Workday",
                    JobPostingSiteId = "External"
                }),
                integrationsService.Object,
                applicantSourceService.Object);
        }

        private static CandidateApplicationData CreateCandidateApplicationData()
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
                    FirstName = "Test",
                    LastName = "Candidate",
                    EmailAddress = "test@example.com",
                    PhoneNumber = "+447700900123",
                    PhoneTypeReference = "wid-phone-type-123",
                    PhoneCodeReference = "wid-phone-code-123"
                }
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

        public TestContext TestContext { get; set; }
    }
}
