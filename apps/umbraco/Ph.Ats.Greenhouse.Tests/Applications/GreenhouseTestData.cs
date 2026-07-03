using Ph.Ats.Greenhouse.Models;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.Greenhouse.Tests.Applications
{
    internal static class GreenhouseTestData
    {
        public static GreenhouseJob CreateJob()
        {
            return new GreenhouseJob
            {
                Id = 7469391,
                InternalJobId = 3317200,
                RequisitionId = "R11396",
                Title = "Android Software Engineer, Mobile Experience",
                Location = new Location
                {
                    Name = "Remote - Canada: Select locations"
                },
                Education = "education_required",
                Employment = "employment_required",
                DataCompliance =
                [
                    new DataCompliance
                    {
                        Type = "gdpr",
                        RequiresConsent = true,
                        RequiresProcessingConsent = true
                    }
                ],
                Questions =
                [
                    CreateQuestion("First Name", true, "first_name", "input_text"),
                    CreateQuestion("Last Name", true, "last_name", "input_text"),
                    CreateQuestion("Email", true, "email", "input_text"),
                    CreateQuestion("Phone", true, "phone", "input_text"),
                    new Question
                    {
                        Label = "Resume/CV",
                        Required = true,
                        Fields =
                        [
                            new Field { Name = "resume", Type = "input_file" },
                            new Field { Name = "resume_text", Type = "textarea" }
                        ]
                    },
                    new Question
                    {
                        Label = "Cover Letter",
                        Required = false,
                        Fields =
                        [
                            new Field { Name = "cover_letter", Type = "input_file" },
                            new Field { Name = "cover_letter_text", Type = "textarea" }
                        ]
                    },
                    new Question
                    {
                        Id = 62153294,
                        Label = "What are your personal pronouns?",
                        Required = false,
                        Description = "<p>Pronouns help us communicate respectfully.</p>",
                        Fields =
                        [
                            new Field
                            {
                                Name = "question_62153294",
                                Type = "multi_value_single_select",
                                Values =
                                [
                                    new DataValue { Label = "She / Her / Hers", Value = 611720129L },
                                    new DataValue { Label = "He / Him / His", Value = 611720130L }
                                ]
                            }
                        ]
                    },
                    new Question
                    {
                        Id = 62153297,
                        Label = "How did you hear about this role?",
                        Required = true,
                        Fields =
                        [
                            new Field
                            {
                                Name = "question_62153297[]",
                                Type = "multi_value_multi_select",
                                Values =
                                [
                                    new DataValue { Label = "BuiltIn", Value = 611720217L },
                                    new DataValue { Label = "Contacted by Recruiter", Value = 611720218L }
                                ]
                            }
                        ]
                    }
                ],
                LocationQuestions =
                [
                    new Question
                    {
                        Id = 7001,
                        Label = "Current Location",
                        Required = true,
                        Fields =
                        [
                            new Field
                            {
                                Name = "question_7001",
                                Type = "multi_value_single_select",
                                Values =
                                [
                                    new DataValue { Label = "Canada - Alberta", Value = 611720137L },
                                    new DataValue { Label = "Australia", Value = 611720136L }
                                ]
                            }
                        ]
                    }
                ],
                DemographicQuestions = new DemographicQuestions
                {
                    Header = "Demographic Questions",
                    Description = "<p>Optional demographic questions.</p>",
                    Questions =
                    [
                        new Question
                        {
                            Id = 9001,
                            Label = "Gender Identity",
                            Required = false,
                            Fields =
                            [
                                new Field
                                {
                                    Name = "question_9001",
                                    Type = "multi_value_single_select",
                                    Values =
                                    [
                                        new DataValue { Label = "Woman", Value = 1L },
                                        new DataValue { Label = "Man", Value = 2L }
                                    ]
                                }
                            ]
                        }
                    ]
                },
                Compliance =
                [
                    new Compliance
                    {
                        Type = "privacy",
                        Description = "<p>Privacy compliance questions.</p>",
                        Questions =
                        [
                            CreateQuestion("Can we contact you?", true, "question_8801", "multi_value_single_select", new[]
                            {
                                new DataValue { Label = "Yes", Value = 1L },
                                new DataValue { Label = "No", Value = 0L }
                            })
                        ]
                    }
                ]
            };
        }

        public static ApplicationFormContentDto CreateContent()
        {
            return new ApplicationFormContentDto
            {
                Source = "Happydance",
                DynamicSourceEnabled = true,
                CrmConsentMessageHtml = "<p>Join our CRM talent pool.</p>",
                DataProtectionConsentLabel = "I agree to data processing",
                Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                {
                    ["candidate"] = new ApplicationSectionContentDto { Heading = "Candidate" },
                    ["cv"] = new ApplicationSectionContentDto { Heading = "CV" },
                    ["screening"] = new ApplicationSectionContentDto { Heading = "Application Questions" },
                    ["workExperience"] = new ApplicationSectionContentDto { Heading = "Work Experience" },
                    ["educationExperience"] = new ApplicationSectionContentDto { Heading = "Education" },
                    ["dataProtection"] = new ApplicationSectionContentDto { Heading = "Data Protection" },
                    ["voluntaryDisclosures"] = new ApplicationSectionContentDto { Heading = "Voluntary Disclosures" }
                }
            };
        }

        public static ApplicationFormSourceData CreateSourceData(GreenhouseJob? job = null)
        {
            job ??= CreateJob();

            return new ApplicationFormSourceData
            {
                Provider = Ph.BasePackage.Configuration.ApplicationFormProvider.Greenhouse,
                SourceKind = "direct",
                LanguageCode = "en-GB",
                JobId = job.Id.ToString(),
                OriginalId = job.InternalJobId?.ToString() ?? job.Id.ToString(),
                Reference = job.RequisitionId,
                Title = job.Title,
                LocationDisplay = job.LocationFormatted(),
                RawQuestionnairePayload = System.Text.Json.JsonSerializer.Serialize(job),
                PayloadFormat = "greenhouse-job-board-job-v1",
                JobAttributes = new Dictionary<string, string?>
                {
                    ["educationRequired"] = "true",
                    ["employmentRequired"] = "true"
                }
            };
        }

        private static Question CreateQuestion(string label, bool required, string fieldName, string fieldType, IEnumerable<DataValue>? values = null)
        {
            return new Question
            {
                Label = label,
                Required = required,
                Fields =
                [
                    new Field
                    {
                        Name = fieldName,
                        Type = fieldType,
                        Values = values?.ToList() ?? []
                    }
                ]
            };
        }
    }
}
