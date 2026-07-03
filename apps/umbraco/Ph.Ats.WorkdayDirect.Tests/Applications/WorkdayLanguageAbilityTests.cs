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
    /// Verifies Language Ability Type and Language Proficiency handling on the Workday application request.
    /// Both are gated on the form by <see cref="WorkdayApply.CollectLanguageAbility"/>; on the request the
    /// candidate's selected ability type is used (falling back to the filtered default when empty) and the
    /// optional proficiency reference is only sent when the candidate supplied one.
    /// </summary>
    [TestClass]
    public sealed class WorkdayLanguageAbilityTests
    {
        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenAbilitySupplied_SendsSelectedAbilityType()
        {
            var sut = CreateRequestCreator();

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData(ability: "wid-ability-speak", proficiency: string.Empty),
                "en-US",
                TestContext.CancellationToken);

            Assert.Contains("<bsvc:Language_Ability_Type_Reference>", xml);
            Assert.Contains("wid-ability-speak", xml);
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenNoAbilitySupplied_FallsBackToDefaultAbilityType()
        {
            var sut = CreateRequestCreator();

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData(ability: string.Empty, proficiency: string.Empty),
                "en-US",
                TestContext.CancellationToken);

            Assert.Contains("wid-default-ability", xml);
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenProficiencySupplied_SendsProficiencyReference()
        {
            var sut = CreateRequestCreator();

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData(ability: "wid-ability-speak", proficiency: "wid-proficiency-advanced"),
                "en-US",
                TestContext.CancellationToken);

            Assert.Contains("<bsvc:Language_Proficiency_Reference>", xml);
            Assert.Contains("wid-proficiency-advanced", xml);
        }

        [TestMethod]
        public async Task GenerateSoapRequestXmlAsync_WhenNoProficiencySupplied_OmitsProficiencyReference()
        {
            var sut = CreateRequestCreator();

            var xml = await sut.GenerateSoapRequestXmlAsync(
                CreateCandidateApplicationData(ability: "wid-ability-speak", proficiency: string.Empty),
                "en-US",
                TestContext.CancellationToken);

            Assert.IsFalse(xml.Contains("Language_Proficiency_Reference", StringComparison.Ordinal));
        }

        [TestMethod]
        public void Map_ReadsAbilityAndProficiencyFromSubmission()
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
                    new ApplicationSubmissionValueDto { Name = "languageSkills[0].spoken", Value = "wid-language-en" },
                    new ApplicationSubmissionValueDto { Name = "languageSkills[0].ability", Value = "wid-ability-speak" },
                    new ApplicationSubmissionValueDto { Name = "languageSkills[0].proficiency", Value = "wid-proficiency-advanced" },
                    new ApplicationSubmissionValueDto { Name = "languageSkills[0].fluent", Value = "true" }
                ],
                Files = [],
                Meta = new Dictionary<string, string?>()
            });

            var language = result.Candidate.LanguageExperience.Single();
            Assert.AreEqual("wid-language-en", language.LanguageSpoken);
            Assert.AreEqual("wid-ability-speak", language.LanguageAbility);
            Assert.AreEqual("wid-proficiency-advanced", language.LanguageProficiency);
            Assert.IsTrue(language.Fluent);
        }

        [TestMethod]
        public void Map_WhenNoAbilityOrProficiencySupplied_LeavesThemEmpty()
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
                    new ApplicationSubmissionValueDto { Name = "languageSkills[0].spoken", Value = "wid-language-en" }
                ],
                Files = [],
                Meta = new Dictionary<string, string?>()
            });

            var language = result.Candidate.LanguageExperience.Single();
            Assert.AreEqual(string.Empty, language.LanguageAbility);
            Assert.AreEqual(string.Empty, language.LanguageProficiency);
        }

        private static ApplicationRequestCreator CreateRequestCreator()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetDefaultRecruitingStageAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateRecruitingStageReference("wid-stage-123", "REVIEW"));
            integrationsService
                .Setup(x => x.GetDefaultLanguageAbilityTypeAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateAbilityTypeReference("wid-default-ability", "Overall"));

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

        private static CandidateApplicationData CreateCandidateApplicationData(string ability, string proficiency)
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
                        City = "London",
                        CountryCode = "GBR",
                        PostCode = "NW1 6XE"
                    },
                    LanguageExperience =
                    [
                        new CandidateLanguageExperience
                        {
                            LanguageSpoken = "wid-language-en",
                            LanguageAbility = ability,
                            LanguageProficiency = proficiency,
                            Fluent = true
                        }
                    ]
                }
            };
        }

        private static WorkdayReference CreateRecruitingStageReference(string wid, string value)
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

        private static WorkdayReference CreateAbilityTypeReference(string wid, string value)
        {
            return new WorkdayReference
            {
                Reference = new WorkdayField(wid, "Language_Ability_Type_ID", value),
                Name = value,
                DataId = wid,
                DataType = "Language_Ability_Type_ID",
                DataDescriptor = value
            };
        }

        public TestContext TestContext { get; set; } = null!;
    }
}
