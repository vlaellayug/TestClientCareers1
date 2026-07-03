using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.EasyApply;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Services;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.WorkdayDirect.Tests.Applications
{
    /// <summary>
    /// Verifies preferred-name handling on the Workday application request. The tenant's "Collect Preferred
    /// Names" setting must be mirrored by <see cref="WorkdayApply.CollectPreferredName"/>: when off, no
    /// Preferred_Name is sent even if a value is supplied, because Workday rejects the request otherwise.
    /// </summary>
    [TestClass]
    public sealed class WorkdayPreferredNameTests
    {
        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenFlagOff_DoesNotSendPreferredName()
        {
            var sut = CreateRequestCreator(collectPreferredName: false);

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData("Robbie", "Robertson"), "en-US", TestContext.CancellationToken);

            Assert.IsFalse(xml.Contains("Preferred_Name", StringComparison.Ordinal));
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenFlagOnAndValueSupplied_SendsPreferredName()
        {
            var sut = CreateRequestCreator(collectPreferredName: true);

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData("Robbie", "Robertson"), "en-US", TestContext.CancellationToken);

            Assert.Contains("<bsvc:Preferred_Name>", xml);
            Assert.Contains("<bsvc:First_Name>Robbie</bsvc:First_Name>", xml);
            Assert.Contains("<bsvc:Last_Name>Robertson</bsvc:Last_Name>", xml);
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenOnlyPreferredFirstNameSupplied_FallsBackToLegalLastName()
        {
            var sut = CreateRequestCreator(collectPreferredName: true);

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData("Kaz", preferredLastName: null), "en-US", TestContext.CancellationToken);

            Assert.Contains("<bsvc:Preferred_Name>", xml);
            Assert.Contains("<bsvc:First_Name>Kaz</bsvc:First_Name>", xml);
            // Legal last name (Robertson) is used because no preferred last name was supplied; Workday requires it.
            Assert.Contains("<bsvc:Last_Name>Robertson</bsvc:Last_Name>", xml);
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenOnlyPreferredLastNameSupplied_FallsBackToLegalFirstName()
        {
            var sut = CreateRequestCreator(collectPreferredName: true);

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData(preferredFirstName: null, preferredLastName: "Rob"), "en-US", TestContext.CancellationToken);

            Assert.Contains("<bsvc:Preferred_Name>", xml);
            // Legal first name (Robert) is used because no preferred first name was supplied; Workday requires it.
            Assert.Contains("<bsvc:First_Name>Robert</bsvc:First_Name>", xml);
            Assert.Contains("<bsvc:Last_Name>Rob</bsvc:Last_Name>", xml);
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenFlagOnButNoValueSupplied_OmitsPreferredName()
        {
            var sut = CreateRequestCreator(collectPreferredName: true);

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData(preferredFirstName: null, preferredLastName: null), "en-US", TestContext.CancellationToken);

            Assert.IsFalse(xml.Contains("Preferred_Name", StringComparison.Ordinal));
        }

        [TestMethod]
        public void Map_ReadsPreferredNameFromSubmission()
        {
            var sut = new WorkdayApplicationSubmissionMapper();

            var result = sut.Map(new ApplicationSubmitRequest
            {
                FormId = "workday-R0019205",
                JobId = "r0019205",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "firstName", Value = "Robert" },
                    new ApplicationSubmissionValueDto { Name = "lastName", Value = "Robertson" },
                    new ApplicationSubmissionValueDto { Name = "preferredFirstName", Value = "Robbie" },
                    new ApplicationSubmissionValueDto { Name = "preferredLastName", Value = "Rob" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", Value = "candidate@happydance.love" }
                ],
                Files = [],
                Meta = new Dictionary<string, string?>()
            });

            Assert.AreEqual("Robbie", result.Candidate.PreferredFirstName);
            Assert.AreEqual("Rob", result.Candidate.PreferredLastName);
        }

        [TestMethod]
        public void Map_WhenNoPreferredNameSupplied_LeavesPreferredNameNull()
        {
            var sut = new WorkdayApplicationSubmissionMapper();

            var result = sut.Map(new ApplicationSubmitRequest
            {
                FormId = "workday-R0019205",
                JobId = "r0019205",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "firstName", Value = "Robert" },
                    new ApplicationSubmissionValueDto { Name = "lastName", Value = "Robertson" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", Value = "candidate@happydance.love" }
                ],
                Files = [],
                Meta = new Dictionary<string, string?>()
            });

            Assert.IsNull(result.Candidate.PreferredFirstName);
            Assert.IsNull(result.Candidate.PreferredLastName);
        }

        private static ApplicationRequestCreator CreateRequestCreator(bool collectPreferredName)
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
                        InitialRecruitingStage = "REVIEW",
                        CollectPreferredName = collectPreferredName
                    },
                    XmlTemplatesRootPath = "App_Plugins/Workday",
                    JobPostingSiteId = "External"
                }),
                integrationsService.Object,
                applicantSourceService.Object);
        }

        private static CandidateApplicationData CreateCandidateApplicationData(string? preferredFirstName = "Robbie", string? preferredLastName = "Robertson")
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
                    PreferredFirstName = preferredFirstName,
                    PreferredLastName = preferredLastName,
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

        public TestContext TestContext { get; set; } = null!;
    }
}
