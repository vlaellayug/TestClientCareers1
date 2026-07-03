using Newtonsoft.Json;
using Umbraco.Cms.Core.Models;

namespace Ph.Ats.WorkdayDirect.Models.Test
{
    public static class ApplicationTestData
    {
        public static CandidateApplicationData GetMockApplicationData(bool includeCv = true, 
            bool includeQuestionnaire = false, 
            bool includeExperienceData = false, 
            bool includeEducation = false, 
            bool includeSocialLinks = false, 
            bool includeLanguage = false, 
            string? candidateId = null
            )
        {
            var data = GetMockCandidateData();

            if (includeCv) data.Attachments.Add(GetMockCandidateCvData());

            if (includeQuestionnaire) data.ScreeningQuestionnaires = GetMockCandidateQuestionnaireResponses();

            if (includeExperienceData) data.Candidate.WorkExperience = GetMockCandidateExperienceData();

            if (includeEducation) data.Candidate.EducationExperience = GetMockCandidateEducationData();

            if (includeLanguage) data.Candidate.LanguageExperience = GetMockCandidateLanguageData();

            if (includeSocialLinks)
            {
                data.Candidate.SocialLinks =
                [
                    new CandidateSocialLink
                    {
                        Url = "https://www.linkedin.com/in/harrytesting/"
                    },
                    new CandidateSocialLink
                    {
                        Url = "https://www.facebook.con/harry.testing"
                    }
                ];
            }

            if (!string.IsNullOrWhiteSpace(candidateId))
            {
                data.Candidate.CandidateId = candidateId;
            }

            return data;
        }

        public static CandidateApplicationData GetMockCandidateData()
        {
            CandidateApplicationData data = new()
            {
                JobId = "R-00015",
                Candidate = new CandidateDetails
                {
                    FirstName = "Harry",
                    LastName = "Testing",
                    EmailAddress = "harry.testing@testing.com",
                    PhoneCodeReference = "GBR_44",
                    PhoneNumber = "07870400321",
                    PhoneTypeReference = "d691375437c848aea9d5b0874353bfd7",
                    Location = new CandidateLocation
                    {
                        CountryCode = "GBR",
                        City = "London",
                        PostCode = "EC1A 1BB"
                    },
                    //GenderTypeReference = "d3afbf8074e549ffb070962128e1105a", // male
                    //VeteranStatusReference = "840288a00ca610216c685708e1a50045", // not a veteran
                },
                GdprConsent = new CandidateGdprConsent
                {
                    Given = true
                }
            };

            return data;
        }

        private static CandidateAttachment GetMockCandidateCvData()
        {
            return new CandidateAttachment
            {
                FileContent = GetMockCvContent(),
                FileName = "Test_CV.docx",
                FileType = "CV",
                ContentType = "application/pdf"
            };
        }

        private static List<CandidateQuestionnaire>? GetMockCandidateQuestionnaireResponses()
        {
            // Deserialize the questionnaire JSON
            var jsonQuestionnaires = JsonConvert.DeserializeObject<List<Questionnaire>>(GetMockQuestionnaireJson());

            if (jsonQuestionnaires != null)
            {
                List<CandidateQuestionnaire> candidateQuestionnaireResponses = [];

                foreach (var questionnaire in jsonQuestionnaires)
                {
                    CandidateQuestionnaire response = new()
                    {
                        QuestionnaireId = questionnaire.QuestionnaireId,
                        Answers = []
                    };

                    foreach (var q in questionnaire.Questions)
                    {
                        var answerDatum = new QuestionAnswer()
                        {
                            QuestionId = q.Id,
                            Order = q.Order,
                            Type = q.Type
                        };

                        switch (q.Type)
                        {
                            case "TEXT":
                                answerDatum.Answers = ["I want this job because I love jobs!"];
                                break;

                            case "NUMERIC":
                                answerDatum.Answers = [Random.Shared.Next(1, 10).ToInvariantString()];
                                break;

                            case "MULTIPLE_CHOICE_SINGLE_SELECT":
                                answerDatum.Answers = q.Answers.Take(1).Select(x => x.Id).ToList();
                                break;

                            case "MULTIPLE_CHOICE_MULTI_SELECT":
                                answerDatum.Answers = q.Answers.Select(x => x.Id).ToList();
                                break;

                            default:
                                break;
                        }

                        response.Answers.Add(answerDatum);
                    }

                    candidateQuestionnaireResponses.Add(response);
                }

                return candidateQuestionnaireResponses;
            }

            return null;
        }

        private static List<CandidateWorkExperience> GetMockCandidateExperienceData()
        {
            return
            [
                new CandidateWorkExperience
                {
                    Company = "Tech Innovators Inc.",
                    JobTitle = "Senior Software Engineer",
                    Location = "London, UK",
                    FromDate = "2025-01",
                    ToDate = "",
                    CurrentlyWorkHere = true, // Currently employed here
                    Description = "Developed and maintained scalable web applications using C# and .NET Core. Led a team of 3 junior developers and implemented CI/CD pipelines."
                },
                new CandidateWorkExperience
                {
                    Company = "Digital Solutions Co.",
                    JobTitle = "Software Developer",
                    Location = "Manchester, UK",
                    FromDate = "2023-02",
                    ToDate = "2025-01",
                    Description = "Contributed to the development of enterprise-level software solutions. Involved in full software development life cycle, from design to deployment."
                },
                new CandidateWorkExperience
                {
                    Company = "Local Web Agency",
                    JobTitle = "Junior Developer",
                    Location = "Liverpool, UK",
                    FromDate = "2018-10",
                    ToDate = "2023-01",
                    Description = "Assisted in front-end and back-end development for various client websites. Gained foundational knowledge in web technologies."
                }
            ];
        }

        private static List<CandidateEducationExperience> GetMockCandidateEducationData()
        {
            return
            [
                new CandidateEducationExperience
                {
                    SchoolName = "University of Manchester",
                    DegreeReference = "13aaf6ceb1e2445b9c18923a8539dc23", // BA
                    FieldOfStudyReference = "9dbf2469f1024841b79f29db009f2bc5", // Maths
                    GradeAverage = "First Class Honours"
                },
                new CandidateEducationExperience
                {
                    SchoolName = "Leeds Beckett University",
                    DegreeReference = "8db9b8e5f53c4cbdb7f7a984c6afde28",
                    FieldOfStudyReference = "4dc3d959b8bf4fc4bf49fa7f0eefc606", // Engineeering
                    GradeAverage = "Distinction"
                },
                new CandidateEducationExperience
                {
                    SchoolName = "Local High School",
                    DegreeReference = null,
                    FieldOfStudyReference = null,
                    GradeAverage = "Averages"
                }
            ];
        }

        private static List<CandidateLanguageExperience> GetMockCandidateLanguageData()
        {
            return
            [
                new CandidateLanguageExperience
                {
                    LanguageSpoken = "deff4eab62f646b8904e180693dce877", // English
                    Fluent = true,
                    LanguageProficiency = "d76547fac38d479282925b73b672dad0", // advanced
                },
                new CandidateLanguageExperience
                {
                    LanguageSpoken = "e5c5860c2d964fd49ffdce2637eaee60",  // Spanish
                    Fluent = false,
                    LanguageProficiency = "283bb7753241410a87f50871a2635ca0", // classroom study
                }
            ];
        }

        private static string GetMockCvContent()
        {
            return "UEsDBBQABgAIAAAAIQAykW9XZgEAAKUFAAATAAgCW0NvbnRlbnRfVHlwZXNdLnhtbCCiBAIooAACAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAC0lMtqwzAQRfeF/oPRtthKuiilxMmij2UbaPoBijRORPVCo7z+vuM4MaUkMTTJxiDP3HvPCDGD0dqabAkRtXcl6xc9loGTXmk3K9nX5C1/ZBkm4ZQw3kHJNoBsNLy9GUw2ATAjtcOSzVMKT5yjnIMVWPgAjiqVj1YkOsYZD0J+ixnw+17vgUvvEriUp9qDDQcvUImFSdnrmn43JBEMsuy5aayzSiZCMFqKRHW+dOpPSr5LKEi57cG5DnhHDYwfTKgrxwN2ug+6mqgVZGMR07uw1MVXPiquvFxYUhanbQ5w+qrSElp97Rail4BId25N0Vas0G7Pf5TDLewUIikvD9Jad0Jg2hjAyxM0vt3xkBIJrgGwc+5EWMH082oUv8w7QSrKnYipgctjtNadEInWADTf/tkcW5tTkdQ5jj4grZX4j7H3e6NW5zRwgJj06VfXJpL12fNBvZIUqAPZfLtkhz8AAAD//wMAUEsDBBQABgAIAAAAIQAekRq37wAAAE4CAAALAAgCX3JlbHMvLnJlbHMgogQCKKAAAgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
        }

        private static string GetMockQuestionnaireJson()
        {
            return "[{\"questionnaireId\":\"1832a6cbca1b100bb62fbf63e7a90000\",\"reference\":\"Dan Happydance Questions\",\"name\":\"Dan Happydance Questionnaire\",\"instructions\":\"\\u003Cp\\u003EThis is the Happydance happy questionnaire that you must fill in to get a job. Please answer all questions as best you can. Cheers dears!\\u003C/p\\u003E\",\"questions\":[{\"id\":\"1832a6cbca1b100bb6f2f69bd5f60000\",\"type\":\"TEXT\",\"name\":\"Why do you want this job (text)?\",\"order\":\"a\",\"body\":\"Please explain why you want the job?\",\"required\":true,\"answers\":[]},{\"id\":\"1832a6cbca1b100bb6f2f73584e40000\",\"type\":\"NUMERIC\",\"name\":\"How old are you (number)?\",\"order\":\"b\",\"body\":\"Please enter your age as a number\",\"required\":true,\"answers\":[]},{\"id\":\"1832a6cbca1b100bb6f2f73584e40001\",\"type\":\"MULTIPLE_CHOICE_SINGLE_SELECT\",\"name\":\"Which fruit do you like the best (single select)?\",\"order\":\"c\",\"body\":\"Please select ONE fruit you like the best\",\"required\":true,\"answers\":[{\"id\":\"1832a6cbca1b100bb680dc206d7c0003\",\"name\":\"Orange\"},{\"id\":\"1832a6cbca1b100bb680dc206d7c0001\",\"name\":\"Strawberry\"},{\"id\":\"1832a6cbca1b100bb680db86d4310002\",\"name\":\"Melon\"},{\"id\":\"1832a6cbca1b100bb680db86d4310000\",\"name\":\"Banana\"},{\"id\":\"1832a6cbca1b100bb680da5354560000\",\"name\":\"Apple\"}]},{\"id\":\"1832a6cbca1b100bb6f2f73584e40002\",\"type\":\"MULTIPLE_CHOICE_MULTI_SELECT\",\"name\":\"Which programming languages do you know (multi-select)?\",\"order\":\"d\",\"body\":\"Please select ALL the languages you know\",\"required\":false,\"answers\":[{\"id\":\"1832a6cbca1b100bb6a0d10a9c8b0001\",\"name\":\"C\\u002B\\u002B\"},{\"id\":\"1832a6cbca1b100bb6a0d070c8bc0000\",\"name\":\"Python\"},{\"id\":\"1832a6cbca1b100bb6a0d40bf54c0003\",\"name\":\"Answer with (brackets)\"},{\"id\":\"1832a6cbca1b100bb6a0d40bf54c0001\",\"name\":\"PHP\"},{\"id\":\"1832a6cbca1b100bb6a0d37219ad0001\",\"name\":\"Rust\"},{\"id\":\"1832a6cbca1b100bb6a0d2d86f6e0001\",\"name\":\"TypeScript\"},{\"id\":\"1832a6cbca1b100bb6a0d23e98f70001\",\"name\":\"JavaScript\"},{\"id\":\"1832a6cbca1b100bb6a0d1a4a4940003\",\"name\":\"Java\"},{\"id\":\"1832a6cbca1b100bb6a0d1a4a4940001\",\"name\":\"C#\"}]},{\"id\":\"1832a6cbca1b100bb6f2f7cf21270000\",\"type\":\"DATE\",\"name\":\"What is your favourite date (date)?\",\"order\":\"e\",\"body\":\"Please select a date\",\"required\":false,\"answers\":[]},{\"id\":\"1832a6cbca1b100bb6f2f7cf21270001\",\"type\":\"TEXT\",\"name\":\"Enter some optional text?\",\"order\":\"f\",\"body\":\"This is an optional text question\",\"required\":false,\"answers\":[]},{\"id\":\"1832a6cbca1b100bb6f2f7cf21270002\",\"type\":\"MULTIPLE_CHOICE_SINGLE_SELECT\",\"name\":\"Optional single select\",\"order\":\"g\",\"body\":\"This is an optional single select question\",\"required\":false,\"answers\":[{\"id\":\"1832a6cbca1b100bb6d04801ddd60000\",\"name\":\"I totally agree\"},{\"id\":\"1832a6cbca1b100bb6d049cf24410001\",\"name\":\"I totally disagree!\"},{\"id\":\"1832a6cbca1b100bb6d049354ab40001\",\"name\":\"I disagree\"},{\"id\":\"1832a6cbca1b100bb6d0489b95710002\",\"name\":\"I don\\u0027t agree or disagree\"},{\"id\":\"1832a6cbca1b100bb6d0489b95710000\",\"name\":\"I agree\"}]},{\"id\":\"1832a6cbca1b100bb6f2f868c8640000\",\"type\":\"MULTIPLE_CHOICE_MULTI_SELECT\",\"name\":\"Select some options if you like...\",\"order\":\"h\",\"body\":\"You are totally free to leave this multi-select question. Or you can answer it. Up to you buddy!\",\"required\":false,\"answers\":[{\"id\":\"1832a6cbca1b100bb6f27acfee200001\",\"name\":\"A squashed sausage\"},{\"id\":\"1832a6cbca1b100bb6f27a3645df0001\",\"name\":\"Cheese on toast\"},{\"id\":\"1832a6cbca1b100bb6f2799c97730001\",\"name\":\"Carrots\"},{\"id\":\"1832a6cbca1b100bb6f27902ab260000\",\"name\":\"Fish fingers\"},{\"id\":\"1832a6cbca1b100bb6f27b69bc810002\",\"name\":\"A donkey\\u0027s eye\"},{\"id\":\"1832a6cbca1b100bb6f27b69bc810000\",\"name\":\"A smelly fish (!)\"}]}]},{\"questionnaireId\":\"33c955fcc9800189327530727e0b6022\",\"reference\":\"\",\"name\":\"Additional Candidate Information\",\"instructions\":null,\"questions\":[{\"id\":\"33c955fcc9800126a40932727e0b6222\",\"type\":\"MULTIPLE_CHOICE_SINGLE_SELECT\",\"name\":\"CandidateOtherJobs\",\"order\":\"b\",\"body\":\"Are you actively interviewing for any other opportunities at this time?\",\"required\":false,\"answers\":[{\"id\":\"f2b055847b01109c599a0e8a283b3d61\",\"name\":\"No\"},{\"id\":\"f2b055847b01109c599a0e6c2e593d60\",\"name\":\"Yes\"}]},{\"id\":\"33c955fcc98001e93bef31727e0b6122\",\"type\":\"DATE\",\"name\":\"Availability Date\",\"order\":\"a\",\"body\":\"What is the earliest date you would be available to begin employment?\",\"required\":false,\"answers\":[]}]}]";
        }
    }
}