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
    /// Verifies street-address (Address Line 1) handling on the Workday application request. Address Line 1
    /// is gated by <see cref="WorkdayApply.CollectStreetAddress"/>: when off, Address_Line_1 is never sent
    /// even if a value is supplied, because Workday validates address components per country and rejects the
    /// whole request if an invalid component is sent.
    /// </summary>
    [TestClass]
    public sealed class WorkdayStreetAddressTests
    {
        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenFlagOff_DoesNotSendAddressLine1()
        {
            var sut = CreateRequestCreator(collectStreetAddress: false);

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData("221B Baker Street"), "en-US", TestContext.CancellationToken);

            Assert.IsFalse(xml.Contains("Address_Line_1", StringComparison.Ordinal));
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenFlagOnAndValueSupplied_SendsAddressLine1()
        {
            var sut = CreateRequestCreator(collectStreetAddress: true);

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData("221B Baker Street"), "en-US", TestContext.CancellationToken);

            Assert.Contains("<bsvc:Address_Line_1>221B Baker Street</bsvc:Address_Line_1>", xml);
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenFlagOnButNoValueSupplied_OmitsAddressLine1()
        {
            var sut = CreateRequestCreator(collectStreetAddress: true);

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData(addressLine1: null), "en-US", TestContext.CancellationToken);

            Assert.IsFalse(xml.Contains("Address_Line_1", StringComparison.Ordinal));
        }

        [TestMethod]
        public void Map_ReadsAddressLine1FromSubmission()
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
                    new ApplicationSubmissionValueDto { Name = "emailAddress", Value = "candidate@happydance.love" },
                    new ApplicationSubmissionValueDto { Name = "addressLine1", Value = "221B Baker Street" }
                ],
                Files = [],
                Meta = new Dictionary<string, string?>()
            });

            Assert.AreEqual("221B Baker Street", result.Candidate.Location?.AddressLine1);
        }

        [TestMethod]
        public void Map_WhenNoAddressLine1Supplied_LeavesAddressLine1Null()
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

            Assert.IsNull(result.Candidate.Location?.AddressLine1);
        }

        private static ApplicationRequestCreator CreateRequestCreator(bool collectStreetAddress)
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
                        CollectStreetAddress = collectStreetAddress
                    },
                    XmlTemplatesRootPath = "App_Plugins/Workday",
                    JobPostingSiteId = "External"
                }),
                integrationsService.Object,
                applicantSourceService.Object);
        }

        private static CandidateApplicationData CreateCandidateApplicationData(string? addressLine1 = "221B Baker Street")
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
                    PhoneCodeReference = "wid-phone-code-123",
                    Location = new CandidateLocation
                    {
                        AddressLine1 = addressLine1,
                        City = "London",
                        CountryCode = "GBR",
                        PostCode = "NW1 6XE"
                    }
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
