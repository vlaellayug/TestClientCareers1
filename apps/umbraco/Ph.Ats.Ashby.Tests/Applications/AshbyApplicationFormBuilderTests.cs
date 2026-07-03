using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Ph.Ats.Ashby.EasyApply;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.Ashby.Tests.Applications
{
    [TestClass]
    public class AshbyApplicationFormBuilderTests
    {
        [TestMethod]
        public async Task BuildAsync_ProducesCvCandidateAndScreeningSections()
        {
            var result = await Build();

            var cv = result.Sections.SingleOrDefault(s => s.Id == "cv");
            var candidate = result.Sections.SingleOrDefault(s => s.Id == "candidate");
            var screening = result.Sections.SingleOrDefault(s => s.Id.StartsWith("custom-", StringComparison.Ordinal));

            Assert.IsNotNull(cv);
            Assert.IsNotNull(candidate);
            Assert.IsNotNull(screening);

            Assert.Contains(e => e.Name == "_systemfield_resume", cv.Elements);
            Assert.Contains(e => e.Name == "_systemfield_cover_letter", cv.Elements);
            Assert.Contains(e => e.Name == "_systemfield_name", candidate.Elements);
            Assert.Contains(e => e.Name == "_systemfield_email", candidate.Elements);
            Assert.AreEqual("Screening questions", screening.Heading);
        }

        [TestMethod]
        public async Task BuildAsync_MapsAshbyTypesToControlAndDataTypes()
        {
            var result = await Build();
            var allFields = result.Sections.SelectMany(s => s.Elements).ToDictionary(e => e.Name, StringComparer.Ordinal);

            (string ControlType, string DataType) Get(string name) => (allFields[name].ControlType, allFields[name].DataType);

            Assert.AreEqual(("text", "string"), Get("_systemfield_name"));
            Assert.AreEqual(("email", "string"), Get("_systemfield_email"));
            Assert.AreEqual(("tel", "string"), Get("_systemfield_phone"));
            Assert.AreEqual(("file", "file"), Get("_systemfield_resume"));
            Assert.AreEqual(("url", "string"), Get("_systemfield_linkedin_url"));
            Assert.AreEqual(("text", "number"), Get("yearsOfExperience"));
            Assert.AreEqual(("checkbox", "boolean"), Get("willingToRelocate"));
            Assert.AreEqual(("date", "date"), Get("startDate"));
            Assert.AreEqual(("dropdown", "string"), Get("favouriteLanguage"));
            Assert.AreEqual(("checkboxGroup", "string[]"), Get("techStack"));
            Assert.AreEqual(("textarea", "string"), Get("shortBio"));
            Assert.AreEqual(("textarea", "string"), Get("coverLetterRich"));
            Assert.AreEqual(("dropdown", "number"), Get("confidenceLevel"));
        }

        [TestMethod]
        public async Task BuildAsync_CarriesRequiredAndQuestionMetadata()
        {
            var result = await Build();
            var allFields = result.Sections.SelectMany(s => s.Elements).ToDictionary(e => e.Name, StringComparer.Ordinal);

            var emailField = allFields["_systemfield_email"];
            Assert.IsTrue(emailField.Required);
            Assert.AreEqual("_systemfield_email", emailField.QuestionMetadata?.QuestionKey);
            Assert.AreEqual("Email", emailField.QuestionMetadata?.QuestionType);
            Assert.IsNull(emailField.QuestionMetadata?.QuestionSetKey);

            var optional = allFields["willingToRelocate"];
            Assert.IsFalse(optional.Required);
        }

        [TestMethod]
        public async Task BuildAsync_PopulatesSelectableValuesAsOptions()
        {
            var result = await Build();
            var lang = result.Sections.SelectMany(s => s.Elements).Single(e => e.Name == "favouriteLanguage");

            Assert.HasCount(3, lang.Options);
            Assert.Contains(o => o.Value == "c-sharp" && o.Label == "C#", lang.Options);
        }

        [TestMethod]
        public async Task BuildAsync_ScoreFieldEmitsOneToFourOptions()
        {
            var result = await Build();
            var score = result.Sections.SelectMany(s => s.Elements).Single(e => e.Name == "confidenceLevel");

            CollectionAssert.AreEquivalent(new[] { "1", "2", "3", "4" }, score.Options.Select(o => o.Value).ToArray());
        }

        [TestMethod]
        public async Task BuildAsync_RendersSurveySectionWithFieldIdAsQuestionKey()
        {
            var result = await Build();
            var survey = result.Sections.SingleOrDefault(s => s.Id == "survey-survey-eeo-id");

            Assert.IsNotNull(survey);
            Assert.AreEqual("Diversity", survey.Heading);
            Assert.IsTrue(survey.Step?.Optional);

            var genderField = survey.Elements.Single();
            Assert.AreEqual("_eeo_gender", genderField.Name);
            // Surveys submit by field id, not path.
            Assert.AreEqual("eeo-gender-id", genderField.QuestionMetadata?.QuestionKey);
            Assert.AreEqual("survey-eeo-id", genderField.QuestionMetadata?.QuestionSetKey);
        }

        [TestMethod]
        public async Task BuildAsync_SkipsArchivedSurveys()
        {
            var result = await Build();
            Assert.DoesNotContain(s => s.Id == "survey-survey-archived-id", result.Sections);
        }

        [TestMethod]
        public async Task BuildAsync_SetsHasSurveyFormsFeatureFlag()
        {
            var result = await Build();
            Assert.IsTrue(result.Features["hasSurveyForms"]);
        }

        [TestMethod]
        public async Task BuildAsync_EmitsAshbyProviderAndFormId()
        {
            var result = await Build();
            Assert.AreEqual("ashby", result.Provider);
            Assert.AreEqual("ashby-job-1", result.FormId);
        }

        private static async Task<ApplicationFormResponse> Build()
        {
            var builder = new AshbyApplicationFormBuilder(
                Options.Create(new FeaturesConfig()),
                AshbyTestData.CreateDictionaryFactory(),
                NullLogger<AshbyApplicationFormBuilder>.Instance);

            var form = AshbyTestData.SampleJobForm();
            return await builder.BuildAsync(
                AshbyTestData.SourceDataFromForm(form),
                AshbyTestData.SampleContent(),
                new ApplicationFormRenderOptions(),
                CancellationToken.None);
        }
    }
}
