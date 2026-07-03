using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.Greenhouse.EasyApply;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.Greenhouse.Tests.Applications
{
    [TestClass]
    public class GreenhouseApplicationFormBuilderTests
    {
        [TestMethod]
        public async Task BuildAsync_NormalizesGreenhouseQuestionsIntoGenericSections()
        {
            var builder = new GreenhouseApplicationFormBuilder(
                Options.Create(new FeaturesConfig
                {
                    CvParsing = true,
                    CrmCandidateCreation = true
                }),
                CreateDictionaryFactory(),
                NullLogger<GreenhouseApplicationFormBuilder>.Instance);

            var result = await builder.BuildAsync(
                GreenhouseTestData.CreateSourceData(),
                GreenhouseTestData.CreateContent(),
                new ApplicationFormRenderOptions(),
                CancellationToken.None);

            var candidateSection = result.Sections.Single(section => section.Id == "candidate");
            var cvSection = result.Sections.Single(section => section.Id == "cv");
            var screeningSection = result.Sections.Single(section => section.Id == "screening");
            var educationSection = result.Sections.Single(section => section.Id == "educationExperience");
            var workSection = result.Sections.Single(section => section.Id == "workExperience");
            var demographicsSection = result.Sections.Single(section => section.Id == "demographics");
            var complianceSection = result.Sections.Single(section => section.Id.StartsWith("compliance-", StringComparison.Ordinal));
            var dataProtectionSection = result.Sections.Single(section => section.Id == "dataProtection");

            Assert.IsTrue(result.Features["dynamicSourceEnabled"]);
            Assert.IsTrue(result.DataSources.ContainsKey("educationSchools"));
            Assert.AreEqual("firstName", candidateSection.Elements.Single(field => field.Id == "firstName").Name);
            Assert.AreEqual("hidden", candidateSection.Elements.Single(field => field.Id == "applicantSource").ControlType);
            Assert.AreEqual("sessionReferrerToken", candidateSection.Elements.Single(field => field.Id == "applicantSource").UiHints?.ValueResolver);
            Assert.AreEqual("cvFile", cvSection.Elements.Single(field => field.Id == "cvFile").Name);
            Assert.DoesNotContain(field => field.Name.Contains("resume_text", StringComparison.OrdinalIgnoreCase), cvSection.Elements);
            Assert.AreEqual("dropdown", screeningSection.Elements.Single(field => field.QuestionMetadata?.QuestionKey == "question_62153294").ControlType);
            Assert.AreEqual("checkboxGroup", screeningSection.Elements.Single(field => field.QuestionMetadata?.QuestionKey == "question_62153297[]").ControlType);
            Assert.AreEqual("<p>Pronouns help us communicate respectfully.</p>", screeningSection.Elements.Single(field => field.QuestionMetadata?.QuestionKey == "question_62153294").DescriptionHtml);
            Assert.AreEqual("repeatable", educationSection.GroupType);
            Assert.AreEqual("repeatable", workSection.GroupType);
            Assert.AreEqual("Demographic Questions", demographicsSection.Heading);
            Assert.AreEqual("Privacy", complianceSection.Heading);
            Assert.AreEqual("I agree to data processing", dataProtectionSection.Elements.Single().Label);
        }

        [TestMethod]
        public async Task BuildAsync_IncludesSuccessPageContentFromGenericContent()
        {
            var builder = new GreenhouseApplicationFormBuilder(
                Options.Create(new FeaturesConfig
                {
                    CvParsing = true,
                    CrmCandidateCreation = true
                }),
                CreateDictionaryFactory(),
                NullLogger<GreenhouseApplicationFormBuilder>.Instance);

            var content = GreenhouseTestData.CreateContent() with
            {
                SuccessPageContent = new ApplicationSuccessPageDto
                {
                    Id = Guid.Parse("4fb9158b-3995-4a3b-9f70-ef2e4ead243a"),
                    Name = "Completed",
                    ContentType = "applicationCompleted",
                    Route = new ApplicationSuccessPageRouteDto
                    {
                        Path = "/en/jobs/apply-greenhouse/completed/"
                    },
                    Cultures = new Dictionary<string, ApplicationSuccessPageCultureDto>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["en-gb"] = new()
                        {
                            Path = "/en/jobs/apply-greenhouse/completed/"
                        }
                    }
                }
            };

            var result = await builder.BuildAsync(
                GreenhouseTestData.CreateSourceData(),
                content,
                new ApplicationFormRenderOptions(),
                CancellationToken.None);

            Assert.IsNotNull(result.SuccessPageContent);
            Assert.AreEqual("Completed", result.SuccessPageContent.Name);
            Assert.AreEqual("/en/jobs/apply-greenhouse/completed/", result.SuccessPageContent.Route?.Path);
            Assert.AreEqual("/en/jobs/apply-greenhouse/completed/", result.SuccessPageContent.Cultures?["en-gb"].Path);
        }

        [TestMethod]
        public async Task BuildAsync_AddsLenientPhoneValidationToGenericPhoneField()
        {
            var builder = new GreenhouseApplicationFormBuilder(
                Options.Create(new FeaturesConfig
                {
                    CvParsing = true,
                    CrmCandidateCreation = true
                }),
                CreateDictionaryFactory(),
                NullLogger<GreenhouseApplicationFormBuilder>.Instance);

            var result = await builder.BuildAsync(
                GreenhouseTestData.CreateSourceData(),
                GreenhouseTestData.CreateContent(),
                new ApplicationFormRenderOptions(),
                CancellationToken.None);

            var phoneField = result.Sections.Single(section => section.Id == "candidate").Elements.Single(field => field.Id == "phoneNumber");

            Assert.AreEqual("tel", phoneField.ControlType);
            Assert.AreEqual(@"^[0-9+\s().-]{5,20}$", phoneField.Validation?.Pattern);
            Assert.AreEqual("Enter a valid phone number.", phoneField.Validation?.Message);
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
