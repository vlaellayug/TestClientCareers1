using System.Text.Json;
using Moq;
using Ph.Ats.Ashby.Models;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.Ashby.Tests.Applications
{
    /// <summary>
    /// Helpers for assembling Ashby test fixtures.
    /// </summary>
    internal static class AshbyTestData
    {
        public static AshbyJobForm SampleJobForm() => new()
        {
            Id = "job-1",
            Title = "Senior Engineer",
            JobId = "REQ-100",
            ApplicationFormDefinition = new AshbyApplicationFormDefinition
            {
                Sections =
                [
                    new AshbyFormSection
                    {
                        Title = null,
                        Fields =
                        [
                            FormField("name-id", "_systemfield_name", "String", "Name", isRequired: true),
                            FormField("email-id", "_systemfield_email", "Email", "Email", isRequired: true),
                            FormField("phone-id", "_systemfield_phone", "Phone", "Phone", isRequired: false),
                            FormField("resume-id", "_systemfield_resume", "File", "Resume", isRequired: true),
                            FormField("cover-id", "_systemfield_cover_letter", "File", "Cover letter", isRequired: false),
                            FormField("linkedin-id", "_systemfield_linkedin_url", "SocialLink", "LinkedIn", isRequired: false),
                        ]
                    },
                    new AshbyFormSection
                    {
                        Title = "Screening questions",
                        Fields =
                        [
                            FormField("q-yearsofexperience", "yearsOfExperience", "Number", "Years of experience", isRequired: true),
                            FormField("q-relocate", "willingToRelocate", "Boolean", "Willing to relocate?", isRequired: false),
                            FormField("q-startdate", "startDate", "Date", "Earliest start date", isRequired: false),
                            FormField("q-favouritelang", "favouriteLanguage", "ValueSelect", "Favourite language", isRequired: true,
                                values: [("c-sharp", "C#"), ("typescript", "TypeScript"), ("rust", "Rust")]),
                            FormField("q-techstack", "techStack", "MultiValueSelect", "Tech stack", isRequired: false,
                                values: [("dotnet", ".NET"), ("react", "React"), ("postgres", "Postgres")]),
                            FormField("q-bio", "shortBio", "LongText", "Short bio", isRequired: false),
                            FormField("q-coverletter", "coverLetterRich", "RichText", "Cover note", isRequired: false),
                            FormField("q-confidence", "confidenceLevel", "Score", "Confidence", isRequired: false),
                        ]
                    }
                ]
            },
            SurveyFormDefinitions =
            [
                new AshbySurveyFormDefinition
                {
                    Id = "survey-eeo-id",
                    Title = "Diversity",
                    SurveyType = "Diversity",
                    IsArchived = false,
                    FormDefinition = new AshbyApplicationFormDefinition
                    {
                        Sections =
                        [
                            new AshbyFormSection
                            {
                                Fields =
                                [
                                    FormField("eeo-gender-id", "_eeo_gender", "ValueSelect", "Gender", isRequired: false,
                                        values: [("m", "Male"), ("f", "Female"), ("nb", "Non-binary"), ("decline", "Prefer not to say")])
                                ]
                            }
                        ]
                    }
                },
                new AshbySurveyFormDefinition
                {
                    Id = "survey-archived-id",
                    Title = "Archived survey",
                    SurveyType = "Diversity",
                    IsArchived = true,
                    FormDefinition = new AshbyApplicationFormDefinition()
                }
            ]
        };

        public static ApplicationFormSourceData SourceDataFromForm(AshbyJobForm form) => new()
        {
            Provider = ApplicationFormProvider.Ashby,
            JobId = form.Id,
            OriginalId = form.Id,
            Reference = form.JobId ?? form.Id,
            Title = form.Title,
            LocationDisplay = form.LocationName ?? "London",
            RawQuestionnairePayload = JsonSerializer.Serialize(form),
            PayloadFormat = "ashby-jobform-v1",
            JobAttributes = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["hasSurveyForms"] = (form.SurveyFormDefinitions?.Any(s => !s.IsArchived) == true).ToString()
            }
        };

        public static ApplicationFormContentDto SampleContent() => new();

        public static ICultureDictionaryFactory CreateDictionaryFactory()
        {
            var dictionaryFactory = new Mock<ICultureDictionaryFactory>(MockBehavior.Strict);
            var dictionary = new Mock<ICultureDictionary>(MockBehavior.Strict);

            dictionary.Setup(x => x[It.IsAny<string>()]).Returns((string key) => key);
            dictionaryFactory.Setup(x => x.CreateDictionary()).Returns(dictionary.Object);

            return dictionaryFactory.Object;
        }

        private static AshbyFormField FormField(
            string id,
            string path,
            string type,
            string title,
            bool isRequired,
            IReadOnlyList<(string Value, string Label)>? values = null)
        {
            return new AshbyFormField
            {
                IsRequired = isRequired,
                Field = new AshbyFieldDefinition
                {
                    Id = id,
                    Path = path,
                    Title = title,
                    Type = type,
                    SelectableValues = values?.Select(v => new AshbySelectableValue { Value = v.Value, Label = v.Label }).ToList()
                }
            };
        }
    }
}
