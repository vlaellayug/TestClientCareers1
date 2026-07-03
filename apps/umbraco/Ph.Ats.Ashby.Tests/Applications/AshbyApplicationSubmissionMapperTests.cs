using System.Text.Json.Nodes;
using Ph.Ats.Ashby.EasyApply;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.Ashby.Tests.Applications
{
    [TestClass]
    public class AshbyApplicationSubmissionMapperTests
    {
        [TestMethod]
        public void Map_BuildsFieldSubmissionsKeyedByPath()
        {
            var mapper = new AshbyApplicationSubmissionMapper();

            var submission = mapper.Map(new ApplicationSubmitRequest
            {
                JobId = "job-1",
                FormId = "ashby-job-1",
                Values =
                [
                    Value("name-id", "_systemfield_name", "String", "Jane Doe"),
                    Value("email-id", "_systemfield_email", "Email", "jane@example.com"),
                    Value("yoe-id", "yearsOfExperience", "Number", "7"),
                    Value("relocate-id", "willingToRelocate", "Boolean", "true"),
                    Value("lang-id", "favouriteLanguage", "ValueSelect", "c-sharp"),
                    Value("stack-id", "techStack", "MultiValueSelect", new[] { "dotnet", "react" }),
                    Value("bio-id", "shortBio", "LongText", "Short bio text"),
                    Value("note-id", "coverLetterRich", "RichText", "Plain text note"),
                    Value("score-id", "confidenceLevel", "Score", "3"),
                    Value("date-id", "startDate", "Date", "2026-06-01")
                ]
            });

            var json = JsonNode.Parse(submission.ApplicationForm.ApplicationFormJson)!.AsObject();
            var fieldSubmissions = json["fieldSubmissions"]!.AsArray();
            var byPath = fieldSubmissions.ToDictionary(node => node!["path"]!.GetValue<string>(), node => node!["value"]);

            Assert.AreEqual("Jane Doe", byPath["_systemfield_name"]!.GetValue<string>());
            Assert.AreEqual("jane@example.com", byPath["_systemfield_email"]!.GetValue<string>());
            Assert.AreEqual(7L, byPath["yearsOfExperience"]!.GetValue<long>());
            Assert.IsTrue(byPath["willingToRelocate"]!.GetValue<bool>());
            Assert.AreEqual("c-sharp", byPath["favouriteLanguage"]!.GetValue<string>());
            CollectionAssert.AreEqual(new[] { "dotnet", "react" }, byPath["techStack"]!.AsArray().Select(n => n!.GetValue<string>()).ToArray());
            Assert.AreEqual("Short bio text", byPath["shortBio"]!.GetValue<string>());
            Assert.AreEqual("2026-06-01", byPath["startDate"]!.GetValue<string>());

            // RichText must be wrapped.
            var richText = byPath["coverLetterRich"]!.AsObject();
            Assert.AreEqual("PlainText", richText["type"]!.GetValue<string>());
            Assert.AreEqual("Plain text note", richText["value"]!.GetValue<string>());

            // Score must be wrapped.
            var score = byPath["confidenceLevel"]!.AsObject();
            Assert.AreEqual(3L, score["score"]!.GetValue<long>());
        }

        [TestMethod]
        public void Map_FilesEmitPartNamePlaceholdersAndCarryBytes()
        {
            var mapper = new AshbyApplicationSubmissionMapper();

            var submission = mapper.Map(new ApplicationSubmitRequest
            {
                JobId = "job-1",
                FormId = "ashby-job-1",
                Values =
                [
                    Value("resume-id", "_systemfield_resume", "File", null)
                ],
                Files =
                [
                    new ApplicationSubmissionFileDto
                    {
                        FieldId = "resume-id",
                        Name = "_systemfield_resume",
                        FileName = "cv.pdf",
                        ContentType = "application/pdf",
                        Base64 = Convert.ToBase64String([0x25, 0x50, 0x44, 0x46])
                    }
                ]
            });

            Assert.HasCount(1, submission.ApplicationForm.FileParts);
            var part = submission.ApplicationForm.FileParts[0];
            Assert.AreEqual("cv.pdf", part.FileName);
            Assert.AreEqual("application/pdf", part.ContentType);
            CollectionAssert.AreEqual(new byte[] { 0x25, 0x50, 0x44, 0x46 }, part.Bytes);

            var json = JsonNode.Parse(submission.ApplicationForm.ApplicationFormJson)!.AsObject();
            var resumeSub = json["fieldSubmissions"]!.AsArray().Single(n => n!["path"]!.GetValue<string>() == "_systemfield_resume");
            Assert.AreEqual(part.PartName, resumeSub?["value"]?.GetValue<string>());
        }

        [TestMethod]
        public void Map_GroupsSurveyValuesByQuestionSetKeyAndKeysByPath()
        {
            var mapper = new AshbyApplicationSubmissionMapper();

            var submission = mapper.Map(new ApplicationSubmitRequest
            {
                JobId = "job-1",
                FormId = "ashby-job-1",
                Values =
                [
                    Value("name-id", "_systemfield_name", "String", "Jane"),
                    SurveyValue("eeo-gender-id", "_eeo_gender", "ValueSelect", "survey-eeo-id", "nb")
                ]
            });

            Assert.HasCount(1, submission.Surveys);
            var survey = submission.Surveys[0];
            Assert.AreEqual("survey-eeo-id", survey.SurveyFormDefinitionId);

            var submitted = JsonNode.Parse(survey.SubmittedValuesJson)!.AsObject();
            Assert.AreEqual("nb", submitted["_eeo_gender"]!.GetValue<string>());
            Assert.IsFalse(submitted.ContainsKey("eeo-gender-id"));
        }

        [TestMethod]
        public void Map_SurveyWithAllEmptyValuesProducesNoPayload()
        {
            var mapper = new AshbyApplicationSubmissionMapper();

            var submission = mapper.Map(new ApplicationSubmitRequest
            {
                JobId = "job-1",
                FormId = "ashby-job-1",
                Values = [SurveyValue("eeo-gender-id", "_eeo_gender", "ValueSelect", "survey-eeo-id", null)]
            });

            Assert.IsEmpty(submission.Surveys);
        }

        [TestMethod]
        public void MapToDiagnosticJson_OmitsFileBytes()
        {
            var mapper = new AshbyApplicationSubmissionMapper();

            var diag = mapper.MapToDiagnosticJson(new ApplicationSubmitRequest
            {
                JobId = "job-1",
                FormId = "ashby-job-1",
                Values = [Value("resume-id", "_systemfield_resume", "File", null)],
                Files =
                [
                    new ApplicationSubmissionFileDto
                    {
                        FieldId = "resume-id",
                        Name = "_systemfield_resume",
                        FileName = "cv.pdf",
                        ContentType = "application/pdf",
                        Base64 = Convert.ToBase64String([0x25, 0x50, 0x44, 0x46])
                    }
                ]
            });

            var node = JsonNode.Parse(diag)!.AsObject();
            var part = node["fileParts"]!.AsArray()[0]!.AsObject();
            Assert.AreEqual("cv.pdf", part["fileName"]!.GetValue<string>());
            Assert.AreEqual(4, part["size"]!.GetValue<int>());
            Assert.IsFalse(part.ContainsKey("bytes"));
            Assert.IsFalse(part.ContainsKey("base64"));
        }

        private static ApplicationSubmissionValueDto Value(string fieldId, string name, string type, object? value)
            => new()
            {
                FieldId = fieldId,
                Name = name,
                Value = value,
                QuestionMetadata = new ApplicationQuestionMetadataDto
                {
                    QuestionKey = name,
                    QuestionType = type
                }
            };

        private static ApplicationSubmissionValueDto SurveyValue(string fieldId, string path, string type, string surveyId, object? value)
            => new()
            {
                FieldId = fieldId,
                Name = path,
                Value = value,
                QuestionMetadata = new ApplicationQuestionMetadataDto
                {
                    QuestionKey = fieldId,
                    QuestionSetKey = surveyId,
                    QuestionType = type
                }
            };
    }
}
