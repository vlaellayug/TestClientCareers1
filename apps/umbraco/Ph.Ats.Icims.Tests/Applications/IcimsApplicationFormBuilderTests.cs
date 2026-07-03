using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.Icims.Config;
using Ph.Ats.Icims.EasyApply;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.Icims.Tests.Applications
{
    [TestClass]
    public class IcimsApplicationFormBuilderTests
    {
        [TestMethod]
        public async Task BuildAsync_GroupsFieldsBySection_AndUsesUmbracoHeadings()
        {
            var config = BuildConfigWithSections();
            var builder = BuildBuilder(config);

            var content = new ApplicationFormContentDto
            {
                Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                {
                    ["cv"] = new() { Heading = "Upload your CV", DescriptionHtml = "<p>PDF or DOCX.</p>" },
                    ["candidate"] = new() { Heading = "Your details", DescriptionHtml = "<p>About you.</p>" },
                    ["screening"] = new() { Heading = "A few questions", DescriptionHtml = "<p>For eligibility.</p>" },
                    ["voluntaryDisclosures"] = new() { Heading = "Voluntary information", DescriptionHtml = "<p>Optional.</p>" },
                    ["dataProtection"] = new() { Heading = "Privacy", DescriptionHtml = "<p>Consent.</p>" }
                }
            };

            var response = await builder.BuildAsync(
                BuildSourceData(),
                content,
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            // CV comes first
            Assert.AreEqual("cv", response.Sections[0].Id);
            Assert.AreEqual("Upload your CV", response.Sections[0].Heading);

            // Candidate uses Umbraco-sourced heading + only contains candidate fields
            var candidate = response.Sections.Single(s => s.Id == "candidate");
            Assert.AreEqual("Your details", candidate.Heading);
            CollectionAssert.AreEquivalent(
                new[] { "firstName", "lastName", "email" },
                candidate.Elements.Select(e => e.Id).ToArray());

            // Screening lives in its own section
            var screening = response.Sections.Single(s => s.Id == "screening");
            Assert.AreEqual("A few questions", screening.Heading);
            CollectionAssert.AreEquivalent(
                new[] { "workAuth" },
                screening.Elements.Select(e => e.Id).ToArray());

            // Voluntary disclosures gets its own section
            var voluntary = response.Sections.Single(s => s.Id == "voluntaryDisclosures");
            Assert.AreEqual("Voluntary information", voluntary.Heading);
            CollectionAssert.AreEquivalent(
                new[] { "gender" },
                voluntary.Elements.Select(e => e.Id).ToArray());

            // dataProtection contains the config-driven extra + the gdprConsent system field
            var dataProtection = response.Sections.Single(s => s.Id == "dataProtection");
            Assert.AreEqual("Privacy", dataProtection.Heading);
            CollectionAssert.AreEquivalent(
                new[] { "retentionConsent", "gdprConsent" },
                dataProtection.Elements.Select(e => e.Id).ToArray());

            // Section ordering follows the Step.Order contract
            var orders = response.Sections.Select(s => s.Step!.Order).ToArray();
            CollectionAssert.AreEqual(orders.OrderBy(o => o).ToArray(), orders);
        }

        [TestMethod]
        public async Task BuildAsync_ConditionalSection_RendersOwnSection_WhenJobMatches()
        {
            var config = BuildConfigWithSections();
            var builder = BuildBuilder(config);

            var content = new ApplicationFormContentDto
            {
                Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                {
                    ["usVisa"] = new() { Heading = "US Visa", DescriptionHtml = "<p>H-1B / OPT / TN.</p>" }
                }
            };

            var response = await builder.BuildAsync(
                BuildSourceData(jobAttributes: new Dictionary<string, string?>
                {
                    ["primaryCountryCode"] = "US"
                }),
                content,
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            var usVisa = response.Sections.Single(s => s.Id == "usVisa");
            Assert.AreEqual("US Visa", usVisa.Heading);
            CollectionAssert.AreEquivalent(
                new[] { "usSponsorship" },
                usVisa.Elements.Select(e => e.Id).ToArray());

            // usVisa is ordered between screening (30) and voluntaryDisclosures (60)
            var ids = response.Sections.Select(s => s.Id).ToList();
            var usVisaIndex = ids.IndexOf("usVisa");
            var voluntaryIndex = ids.IndexOf("voluntaryDisclosures");
            Assert.IsTrue(usVisaIndex < voluntaryIndex, "usVisa should appear before voluntaryDisclosures");
        }

        [TestMethod]
        public async Task BuildAsync_ConditionalSection_OmittedWhenJobDoesNotMatch()
        {
            var config = BuildConfigWithSections();
            var builder = BuildBuilder(config);

            var response = await builder.BuildAsync(
                BuildSourceData(jobAttributes: new Dictionary<string, string?>
                {
                    ["primaryCountryCode"] = "GB"
                }),
                new ApplicationFormContentDto(),
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            Assert.IsFalse(response.Sections.Any(s => s.Id == "usVisa"));
            Assert.IsFalse(response.Sections.Any(s => s.Elements.Any(e => e.Id == "usSponsorship")));
        }

        [TestMethod]
        public async Task BuildAsync_FallsBackToDefaultHeadings_WhenUmbracoContentMissing()
        {
            var config = BuildConfigWithSections();
            var builder = BuildBuilder(config);

            var response = await builder.BuildAsync(
                BuildSourceData(),
                new ApplicationFormContentDto(),
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            Assert.AreEqual("Your Information", response.Sections.Single(s => s.Id == "candidate").Heading);
            Assert.AreEqual("Application Questions", response.Sections.Single(s => s.Id == "screening").Heading);
            Assert.AreEqual("Voluntary Disclosures", response.Sections.Single(s => s.Id == "voluntaryDisclosures").Heading);
            Assert.AreEqual("Data Protection", response.Sections.Single(s => s.Id == "dataProtection").Heading);
        }

        private static IcimsApplicationFormBuilder BuildBuilder(IcimsEasyApplyConfig config)
        {
            return new IcimsApplicationFormBuilder(
                CreateDictionaryFactory(),
                Options.Create(config),
                Options.Create(new FeaturesConfig { CvParsing = true }),
                NullLogger<IcimsApplicationFormBuilder>.Instance);
        }

        private static IcimsEasyApplyConfig BuildConfigWithSections()
        {
            return IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields = new IcimsExtraFieldsConfig
                {
                    Sections = new List<IcimsSectionDefinition>
                    {
                        new()
                        {
                            Section = "candidate",
                            Fields = new List<IcimsExtraFieldDefinition>
                            {
                                new() { FieldId = "firstName", IcimsField = "firstname", Stage = "person", ControlType = "text", Required = true, Wrap = "raw" },
                                new() { FieldId = "lastName", IcimsField = "lastname", Stage = "person", ControlType = "text", Required = true, Wrap = "raw" },
                                new() { FieldId = "email", IcimsField = "email", Stage = "person", ControlType = "email", Required = true, Wrap = "raw" }
                            }
                        },
                        new()
                        {
                            Section = "screening",
                            Fields = new List<IcimsExtraFieldDefinition>
                            {
                                new() { FieldId = "workAuth", IcimsField = "field29518", Stage = "person", ControlType = "select", Label = "Work auth?", Required = true, Wrap = "raw",
                                    Options = new List<IcimsExtraOptionDefinition>
                                    {
                                        new() { Value = "Yes", Label = "Yes" },
                                        new() { Value = "No", Label = "No" }
                                    } }
                            }
                        },
                        new()
                        {
                            Section = "usVisa",
                            Order = 40,
                            Match = new List<IcimsJobMetadataPredicate>
                            {
                                new() { Attribute = "primaryCountryCode", Operator = "equals", Value = "US" }
                            },
                            Fields = new List<IcimsExtraFieldDefinition>
                            {
                                new() { FieldId = "usSponsorship", IcimsField = "field29489", Stage = "person", ControlType = "select", Label = "US Sponsorship?", Required = true, Wrap = "raw",
                                    Options = new List<IcimsExtraOptionDefinition>
                                    {
                                        new() { Value = "Yes", Label = "Yes" },
                                        new() { Value = "No", Label = "No" }
                                    } }
                            }
                        },
                        new()
                        {
                            Section = "voluntaryDisclosures",
                            Fields = new List<IcimsExtraFieldDefinition>
                            {
                                new() { FieldId = "gender", IcimsField = "gender", Stage = "person", ControlType = "select", Label = "Gender", Required = true, Wrap = "raw",
                                    Options = new List<IcimsExtraOptionDefinition>
                                    {
                                        new() { Value = "Female", Label = "Female" }
                                    } }
                            }
                        },
                        new()
                        {
                            Section = "dataProtection",
                            Fields = new List<IcimsExtraFieldDefinition>
                            {
                                new() { FieldId = "retentionConsent", IcimsField = "field29360", Stage = "person", ControlType = "select", Label = "Retain?", Required = true, Wrap = "raw",
                                    Options = new List<IcimsExtraOptionDefinition>
                                    {
                                        new() { Value = "Yes", Label = "Yes" },
                                        new() { Value = "No", Label = "No" }
                                    } }
                            }
                        }
                    }
                };
            });
        }

        private static ApplicationFormSourceData BuildSourceData(IReadOnlyDictionary<string, string?>? jobAttributes = null)
        {
            return new ApplicationFormSourceData
            {
                JobId = "9994",
                Reference = "REF-9994",
                Title = "Engineer",
                LanguageCode = "en-GB",
                JobAttributes = jobAttributes ?? new Dictionary<string, string?>()
            };
        }

        private static ICultureDictionaryFactory CreateDictionaryFactory()
        {
            var dictionaryFactory = new Mock<ICultureDictionaryFactory>(MockBehavior.Strict);
            var dictionary = new Mock<ICultureDictionary>(MockBehavior.Strict);

            dictionary.Setup(x => x[It.IsAny<string>()]).Returns((string key) => key);
            dictionaryFactory.Setup(x => x.CreateDictionary()).Returns(dictionary.Object);

            return dictionaryFactory.Object;
        }

        public TestContext TestContext { get; set; } = null!;
    }
}
