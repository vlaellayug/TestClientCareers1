using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Configuration;
using Ph.EasyApply.GenericApi.Services;
using Ph.EasyApply.Tests.TestData;

namespace Ph.EasyApply.Tests.Mocking
{
    [TestClass]
    public sealed class ApplicationMockSubmissionGeneratorTests
    {
        private static readonly MockApplicationGeneratorConfig Config = new()
        {
            Defaults = CreateDefaults()
        };

        [TestMethod]
        public async Task GenerateAsync_RequiredMode_FillsRequiredCoreFieldsOnly()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var sut = CreateSut(orchestrator);

            var result = await sut.GenerateAsync(
                MockApplicationTestData.CreateGreenhouseForm(),
                "en-GB",
                MockApplicationFillMode.Required,
                overrides: null,
                CancellationToken.None);

            Assert.AreEqual("123", result.Submission.JobId);
            Assert.AreEqual("greenhouse-123", result.Submission.FormId);
            Assert.HasCount(1, result.Submission.Files);
            Assert.Contains(x => x.Name == "firstName", result.Submission.Values);
            Assert.Contains(x => x.Name == "lastName", result.Submission.Values);
            Assert.Contains(x => x.Name == "emailAddress", result.Submission.Values);
            Assert.Contains(x => x.Name == "applicantSource", result.Submission.Values);
            Assert.Contains(x => x.Name == "question-location" && x.QuestionMetadata?.QuestionKey == "location_question", result.Submission.Values);
            Assert.DoesNotContain(x => x.Name == "question-portfolio", result.Submission.Values);
            Assert.DoesNotContain(x => x.Name == "educationExperience", result.Submission.Values);
            Assert.IsEmpty(result.Warnings);

            orchestrator.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GenerateAsync_AllMode_FillsOptionalAndLookupBackedFields()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.ResolveLookupAsync(
                    "educationSchools",
                    It.IsAny<ApplicationLookupRequest>(),
                    "en-GB",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationLookupResponse
                {
                    SourceKey = "educationSchools",
                    Options =
                    [
                        new ApplicationOptionDto { Value = "101", Label = "Example University" }
                    ]
                });

            var sut = CreateSut(orchestrator);

            var result = await sut.GenerateAsync(
                MockApplicationTestData.CreateGreenhouseForm(),
                "en-GB",
                MockApplicationFillMode.All,
                overrides: null,
                CancellationToken.None);

            Assert.Contains(x => x.Name == "question-portfolio", result.Submission.Values);
            Assert.Contains(x => x.Name == "educationExperience", result.Submission.Values);
            Assert.Contains("educationSchools", result.Summary.LookupSourcesUsed);
            Assert.IsEmpty(result.Warnings);
        }

        [TestMethod]
        public async Task GenerateAsync_WorkdayForm_ResolvesDependentLookupAndAllModeRepeatable()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.ResolveLookupAsync(
                    "regions",
                    It.Is<ApplicationLookupRequest>(r => r.Parameters["countryCode"] == "GBR"),
                    "en-GB",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationLookupResponse
                {
                    SourceKey = "regions",
                    Options =
                    [
                        new ApplicationOptionDto { Value = "GB-LND", Label = "London" }
                    ]
                });

            var sut = CreateSut(orchestrator);

            var result = await sut.GenerateAsync(
                MockApplicationTestData.CreateWorkdayForm(),
                "en-GB",
                MockApplicationFillMode.All,
                overrides: null,
                CancellationToken.None);

            Assert.Contains(x => x.Name == "regionCode" && (x.Value?.ToString() == "GB-LND"), result.Submission.Values);
            Assert.Contains(x => x.Name == "crmCandidateConsent", result.Submission.Values);
            Assert.Contains(x => x.Name == "workExperience", result.Submission.Values);
            Assert.Contains("regions", result.Summary.LookupSourcesUsed);
        }

        [TestMethod]
        public async Task GenerateAsync_WorkdayNumericQuestion_GeneratesNumericValue()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var sut = CreateSut(orchestrator);

            var result = await sut.GenerateAsync(
                MockApplicationTestData.CreateWorkdayFormWithNumericQuestion(),
                "en-GB",
                MockApplicationFillMode.Required,
                overrides: null,
                CancellationToken.None);

            var numericQuestion = result.Submission.Values.Single(x => x.Name == "question-numeric");
            Assert.AreEqual("1", numericQuestion.Value?.ToString());
            Assert.AreEqual("NUMERIC", numericQuestion.QuestionMetadata?.QuestionType);

            orchestrator.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GenerateAsync_UsesGlobalDefaults_WhenProviderHasNoOverride()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var sut = CreateSut(orchestrator, new MockApplicationGeneratorConfig
            {
                Defaults = CreateDefaults(emailAddress: "global@example.test")
            });

            var result = await sut.GenerateAsync(
                MockApplicationTestData.CreateGreenhouseForm(),
                "en-GB",
                MockApplicationFillMode.Required,
                overrides: null,
                CancellationToken.None);

            Assert.AreEqual("global@example.test", result.Submission.Values.Single(x => x.Name == "emailAddress").Value);

            orchestrator.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GenerateAsync_UsesProviderOverride_WhenConfigured()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.ResolveLookupAsync(
                    "regions",
                    It.Is<ApplicationLookupRequest>(r => r.Parameters["countryCode"] == "GBR"),
                    "en-GB",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationLookupResponse
                {
                    SourceKey = "regions",
                    Options =
                    [
                        new ApplicationOptionDto { Value = "GB-LND", Label = "London" }
                    ]
                });

            var sut = CreateSut(orchestrator, new MockApplicationGeneratorConfig
            {
                Defaults = CreateDefaults(emailAddress: "global@example.test"),
                Providers = new Dictionary<string, MockApplicationProviderConfig>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Workday"] = new()
                    {
                        Defaults = new MockApplicationValueConfig
                        {
                            EmailAddress = "workday@testcandidate.com"
                        }
                    }
                }
            });

            var result = await sut.GenerateAsync(
                MockApplicationTestData.CreateWorkdayForm(),
                "en-GB",
                MockApplicationFillMode.Required,
                overrides: null,
                CancellationToken.None);

            Assert.AreEqual("workday@testcandidate.com", result.Submission.Values.Single(x => x.Name == "emailAddress").Value);
        }

        [TestMethod]
        public async Task GenerateAsync_UsesCountryOverrideOverProviderDefaults()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.ResolveLookupAsync(
                    "regions",
                    It.IsAny<ApplicationLookupRequest>(),
                    "en-US",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationLookupResponse
                {
                    SourceKey = "regions",
                    Options =
                    [
                        new ApplicationOptionDto { Value = "US-NY", Label = "New York" }
                    ]
                });

            var sut = CreateSut(orchestrator, new MockApplicationGeneratorConfig
            {
                Defaults = CreateDefaults(emailAddress: "global@example.test"),
                Providers = new Dictionary<string, MockApplicationProviderConfig>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Workday"] = new()
                    {
                        Defaults = new MockApplicationValueConfig
                        {
                            EmailAddress = "workday@testcandidate.com",
                            CountryCode = "USA"
                        },
                        Countries = new Dictionary<string, MockApplicationValueConfig>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["USA"] = new()
                            {
                                CountryCode = "USA",
                                PhoneNumber = "+12125550123",
                                AddressLine1 = "123 Main Street",
                                City = "New York",
                                RegionCode = "US-NY",
                                PostCode = "10001"
                            }
                        }
                    }
                }
            });

            var result = await sut.GenerateAsync(
                MockApplicationTestData.CreateWorkdayFormWithContactFields(),
                "en-US",
                MockApplicationFillMode.All,
                overrides: null,
                CancellationToken.None);

            Assert.AreEqual("workday@testcandidate.com", result.Submission.Values.Single(x => x.Name == "emailAddress").Value);
            Assert.AreEqual("+12125550123", result.Submission.Values.Single(x => x.Name == "phoneNumber").Value);
            Assert.AreEqual("123 Main Street", result.Submission.Values.Single(x => x.Name == "addressLine1").Value);
            Assert.AreEqual("New York", result.Submission.Values.Single(x => x.Name == "city").Value);
            Assert.AreEqual("10001", result.Submission.Values.Single(x => x.Name == "postCode").Value);
            Assert.AreEqual("US-NY", result.Submission.Values.Single(x => x.Name == "regionCode").Value);
            Assert.AreEqual("USA", result.Submission.Values.Single(x => x.Name == "country").Value);
            Assert.Contains("regions", result.Summary.LookupSourcesUsed);
        }

        [TestMethod]
        public async Task GenerateAsync_RequestOverridesStillWinOverResolvedConfig()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var sut = CreateSut(orchestrator, new MockApplicationGeneratorConfig
            {
                Defaults = CreateDefaults(cvBase64: Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("default cv")))
            });

            var result = await sut.GenerateAsync(
                MockApplicationTestData.CreateGreenhouseForm(),
                "en-GB",
                MockApplicationFillMode.Required,
                new MockApplicationSubmissionOverrides
                {
                    CvBase64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("override cv")),
                    CvFileName = "override.pdf",
                    CvContentType = "application/pdf"
                },
                CancellationToken.None);

            Assert.AreEqual("override.pdf", result.Submission.Files.Single().FileName);
            Assert.AreEqual("application/pdf", result.Submission.Files.Single().ContentType);
            Assert.AreEqual(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("override cv")), result.Submission.Files.Single().Base64);

            orchestrator.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GenerateAsync_LookupSelectWithoutOptions_DoesNotFallbackToGenericTextByDefault()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.ResolveLookupAsync(
                    "counties",
                    It.IsAny<ApplicationLookupRequest>(),
                    "en-GB",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationLookupResponse
                {
                    SourceKey = "counties",
                    Options = []
                });

            var sut = CreateSut(orchestrator);

            var result = await sut.GenerateAsync(
                CreateLookupSelectForm(),
                "en-GB",
                MockApplicationFillMode.All,
                overrides: null,
                CancellationToken.None);

            Assert.DoesNotContain(x => x.Name == "candidateCounty", result.Submission.Values);
            Assert.Contains(x => x.Contains("Skipped lookup field 'candidateCounty'", StringComparison.OrdinalIgnoreCase), result.Warnings);
        }

        [TestMethod]
        public async Task GenerateAsync_LookupSelectWithoutOptions_CanFallbackToGenericTextWhenConfigured()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.ResolveLookupAsync(
                    "counties",
                    It.IsAny<ApplicationLookupRequest>(),
                    "en-GB",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationLookupResponse
                {
                    SourceKey = "counties",
                    Options = []
                });

            var config = new MockApplicationGeneratorConfig
            {
                RequireLookupValueForSelectFields = false,
                Defaults = CreateDefaults()
            };
            var sut = CreateSut(orchestrator, config);

            var result = await sut.GenerateAsync(
                CreateLookupSelectForm(),
                "en-GB",
                MockApplicationFillMode.All,
                overrides: null,
                CancellationToken.None);

            Assert.AreEqual("Test response", result.Submission.Values.Single(x => x.Name == "candidateCounty").Value);
        }

        [TestMethod]
        public async Task GenerateAsync_FieldValueOverrideWinsBeforeLookup()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var config = new MockApplicationGeneratorConfig
            {
                Defaults = CreateDefaults()
            };
            config.Defaults.FieldValues["candidateCounty"] = "87644";

            var sut = CreateSut(orchestrator, config);

            var result = await sut.GenerateAsync(
                CreateLookupSelectForm(),
                "en-GB",
                MockApplicationFillMode.All,
                overrides: null,
                CancellationToken.None);

            Assert.AreEqual("87644", result.Submission.Values.Single(x => x.Name == "candidateCounty").Value);
            orchestrator.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GenerateAsync_CascadingPicklist_GeneratesParentBeforeChildAndPassesValue()
        {
            // candidateCounty's data source has a queryParam that pulls 'parentCode' from areaOfUK.
            // areaOfUK is declared AFTER candidateCounty in the form (worst case for ordering) and
            // sits in a LATER section. The whole-form topological sort must hoist areaOfUK so it's
            // generated first and its value flows into the candidateCounty lookup.
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.ResolveLookupAsync(
                    "areasOfUk",
                    It.IsAny<ApplicationLookupRequest>(),
                    "en-GB",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationLookupResponse
                {
                    SourceKey = "areasOfUk",
                    Options = [new ApplicationOptionDto { Value = "55612", Label = "North West" }]
                });
            orchestrator
                .Setup(x => x.ResolveLookupAsync(
                    "candidateCounties",
                    It.Is<ApplicationLookupRequest>(r => r.Parameters["parentCode"] == "55612"),
                    "en-GB",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationLookupResponse
                {
                    SourceKey = "candidateCounties",
                    Options = [new ApplicationOptionDto { Value = "87644", Label = "Lancashire" }]
                });

            var sut = CreateSut(orchestrator);

            var result = await sut.GenerateAsync(
                CreateCascadingPicklistForm(),
                "en-GB",
                MockApplicationFillMode.All,
                overrides: null,
                CancellationToken.None);

            Assert.AreEqual("55612", result.Submission.Values.Single(x => x.Name == "areaOfUK").Value);
            Assert.AreEqual("87644", result.Submission.Values.Single(x => x.Name == "candidateCounty").Value);
            Assert.IsEmpty(result.Warnings);
            orchestrator.Verify(
                x => x.ResolveLookupAsync(
                    "candidateCounties",
                    It.Is<ApplicationLookupRequest>(r => r.Parameters["parentCode"] == "55612"),
                    "en-GB",
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [TestMethod]
        public async Task GenerateAsync_CascadingPicklist_SkipsWithCleanWarningWhenParentHasNoValue()
        {
            // areasOfUk returns no options, so areaOfUK has no value. The cascading child
            // candidateCounty must NOT call its lookup with a blank parent — it should skip
            // with one clear "parent has no value" warning instead.
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.ResolveLookupAsync(
                    "areasOfUk",
                    It.IsAny<ApplicationLookupRequest>(),
                    "en-GB",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationLookupResponse
                {
                    SourceKey = "areasOfUk",
                    Options = []
                });

            var sut = CreateSut(orchestrator);

            var result = await sut.GenerateAsync(
                CreateCascadingPicklistForm(),
                "en-GB",
                MockApplicationFillMode.All,
                overrides: null,
                CancellationToken.None);

            Assert.DoesNotContain(x => x.Name == "candidateCounty", result.Submission.Values);
            Assert.Contains(
                "Skipped cascading lookup 'candidateCounties' for field 'candidateCounty' because parent field 'areaOfUK' has no value.",
                result.Warnings);
            orchestrator.Verify(
                x => x.ResolveLookupAsync(
                    "candidateCounties",
                    It.IsAny<ApplicationLookupRequest>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [TestMethod]
        public async Task GenerateAsync_AshbySystemNameField_UsesTestCandidate()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var sut = CreateSut(orchestrator);

            var result = await sut.GenerateAsync(
                CreateAshbySystemNameForm(),
                "en-GB",
                MockApplicationFillMode.Required,
                overrides: null,
                CancellationToken.None);

            Assert.AreEqual("Test Candidate", result.Submission.Values.Single(x => x.Name == "_systemfield_name").Value);
            orchestrator.VerifyNoOtherCalls();
        }

        private static ApplicationMockSubmissionGenerator CreateSut(Mock<IApplicationApiOrchestrator> orchestrator, MockApplicationGeneratorConfig? config = null)
        {
            return new ApplicationMockSubmissionGenerator(
                orchestrator.Object,
                Options.Create(config ?? Config),
                NullLogger<ApplicationMockSubmissionGenerator>.Instance);
        }

        private static MockApplicationValueConfig CreateDefaults(
            string emailAddress = "test.candidate@example.com",
            string countryCode = "GBR",
            string? cvBase64 = null)
        {
            var defaults = MockApplicationValueConfig.CreateDefault();
            defaults.EmailAddress = emailAddress;
            defaults.CountryCode = countryCode;
            defaults.CvBase64 = cvBase64 ?? Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("test cv"));
            defaults.CvFileName = "cv.txt";
            defaults.CvContentType = "text/plain";
            return defaults;
        }

        private static ApplicationFormResponse CreateLookupSelectForm()
        {
            return new ApplicationFormResponse
            {
                FormId = "successfactors-123",
                Provider = "successfactors",
                Locale = "en-GB",
                Job = new ApplicationJobDto
                {
                    JobId = "123",
                    JobReference = "REF-123"
                },
                DataSources = new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase)
                {
                    ["counties"] = new()
                    {
                        SourceMode = "lookup",
                        Mapping = new ApplicationDataSourceMappingDto(),
                        Transport = new ApplicationDataSourceTransportDto
                        {
                            OperationRef = "lookup_counties"
                        }
                    }
                },
                Sections =
                [
                    new ApplicationSectionDto
                    {
                        Id = "candidate",
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "candidateCounty",
                                Name = "candidateCounty",
                                FieldCategory = "extra",
                                ControlType = "select",
                                DataType = "string",
                                Label = "County",
                                Required = true,
                                DataSourceRef = "counties"
                            }
                        ]
                    }
                ]
            };
        }

        /// <summary>
        /// Mirrors the Warburtons SuccessFactors layout where candidateCounty depends on
        /// areaOfUK. Deliberately declares the child first AND in a different section to
        /// stress the whole-form topological sort.
        /// </summary>
        private static ApplicationFormResponse CreateCascadingPicklistForm()
        {
            return new ApplicationFormResponse
            {
                FormId = "successfactors-cascade",
                Provider = "successfactors",
                Locale = "en-GB",
                Job = new ApplicationJobDto
                {
                    JobId = "cascade-123",
                    JobReference = "REF-CASCADE"
                },
                DataSources = new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase)
                {
                    ["areasOfUk"] = new()
                    {
                        SourceMode = "lookup",
                        Mapping = new ApplicationDataSourceMappingDto(),
                        Transport = new ApplicationDataSourceTransportDto
                        {
                            OperationRef = "lookup_areasOfUk"
                        }
                    },
                    ["candidateCounties"] = new()
                    {
                        SourceMode = "lookup",
                        Mapping = new ApplicationDataSourceMappingDto(),
                        Transport = new ApplicationDataSourceTransportDto
                        {
                            OperationRef = "lookup_candidateCounties",
                            QueryParams =
                            [
                                new ApplicationQueryParameterDto
                                {
                                    Name = "parentCode",
                                    Source = "field",
                                    FieldId = "areaOfUK"
                                }
                            ]
                        }
                    }
                },
                Sections =
                [
                    new ApplicationSectionDto
                    {
                        Id = "candidate",
                        Elements =
                        [
                            // Child declared FIRST — whole-form sort must defer it.
                            new ApplicationFieldDto
                            {
                                Id = "candidateCounty",
                                Name = "candidateCounty",
                                FieldCategory = "extra",
                                ControlType = "select",
                                DataType = "string",
                                Label = "County",
                                Required = true,
                                DataSourceRef = "candidateCounties"
                            }
                        ]
                    },
                    new ApplicationSectionDto
                    {
                        Id = "jobApplicationDetails",
                        // Parent in a LATER section — whole-form sort must still hoist it.
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "areaOfUK",
                                Name = "areaOfUK",
                                FieldCategory = "extra",
                                ControlType = "select",
                                DataType = "string",
                                Label = "Area of UK",
                                Required = true,
                                DataSourceRef = "areasOfUk"
                            }
                        ]
                    }
                ]
            };
        }

        private static ApplicationFormResponse CreateAshbySystemNameForm()
        {
            return new ApplicationFormResponse
            {
                FormId = "ashby-123",
                Provider = "ashby",
                Locale = "en-GB",
                Job = new ApplicationJobDto
                {
                    JobId = "123",
                    JobReference = "REF-123"
                },
                Sections =
                [
                    new ApplicationSectionDto
                    {
                        Id = "candidate",
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "name-id",
                                Name = "_systemfield_name",
                                FieldCategory = "system",
                                ControlType = "text",
                                DataType = "string",
                                Label = "Name",
                                Required = true,
                                QuestionMetadata = new ApplicationQuestionMetadataDto
                                {
                                    QuestionKey = "_systemfield_name",
                                    QuestionType = "String"
                                }
                            }
                        ]
                    }
                ]
            };
        }
    }
}
