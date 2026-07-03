using System.Text.Json;
using Ph.Ats.Greenhouse.EasyApply;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.Greenhouse.Tests.Applications
{
    [TestClass]
    public class GreenhouseApplicationSubmissionMapperTests
    {
        [TestMethod]
        public void Map_ConvertsGenericSubmissionIntoGreenhousePayload()
        {
            var mapper = new GreenhouseApplicationSubmissionMapper();

            var request = new ApplicationSubmitRequest
            {
                JobId = "7469391",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "firstName", Value = "Ada" },
                    new ApplicationSubmissionValueDto { Name = "lastName", Value = "Lovelace" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", Value = "ada@example.com" },
                    new ApplicationSubmissionValueDto { Name = "phoneNumber", Value = "01234" },
                    new ApplicationSubmissionValueDto { Name = "applicantSource", Value = "LinkedIn" },
                    new ApplicationSubmissionValueDto { Name = "gdprConsent", Value = true },
                    new ApplicationSubmissionValueDto { Name = "workExperience[0].company", Value = "Ph Creative" },
                    new ApplicationSubmissionValueDto { Name = "workExperience[0].title", Value = "Engineer" },
                    new ApplicationSubmissionValueDto { Name = "workExperience[0].startDate", Value = "2024-01-01" },
                    new ApplicationSubmissionValueDto { Name = "workExperience[0].endDate", Value = "2025-01-01" },
                    new ApplicationSubmissionValueDto { Name = "workExperience[0].current", Value = false },
                    new ApplicationSubmissionValueDto { Name = "educationExperience[0].schoolNameId", Value = "1001" },
                    new ApplicationSubmissionValueDto { Name = "educationExperience[0].degreeId", Value = "2002" },
                    new ApplicationSubmissionValueDto { Name = "educationExperience[0].disciplineId", Value = "3003" },
                    new ApplicationSubmissionValueDto { Name = "educationExperience[0].startDate", Value = "2020-09-01" },
                    new ApplicationSubmissionValueDto { Name = "educationExperience[0].endDate", Value = "2023-06-01" },
                    new ApplicationSubmissionValueDto
                    {
                        Name = "question-62153294",
                        Value = "611720129",
                        QuestionMetadata = new ApplicationQuestionMetadataDto
                        {
                            QuestionKey = "question_62153294",
                            QuestionType = "multi_value_single_select"
                        }
                    },
                    new ApplicationSubmissionValueDto
                    {
                        Name = "question-9001",
                        Value = "1",
                        QuestionMetadata = new ApplicationQuestionMetadataDto
                        {
                            QuestionKey = "question_9001",
                            QuestionSetKey = "9001",
                            QuestionType = "multi_value_single_select"
                        }
                    }
                ],
                Files =
                [
                    new ApplicationSubmissionFileDto
                    {
                        Name = "cvFile",
                        FileName = "cv.pdf",
                        ContentType = "application/pdf",
                        Base64 = "abc123"
                    }
                ]
            };

            var json = mapper.Map(request);
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            Assert.AreEqual("Ada", root.GetProperty("first_name").GetString());
            Assert.AreEqual("LinkedIn", root.GetProperty("mapped_url_token").GetString());
            Assert.AreEqual("cv.pdf", root.GetProperty("resume_content_filename").GetString());
            Assert.AreEqual("Engineer", root.GetProperty("employments")[0].GetProperty("title").GetString());
            Assert.AreEqual(1001L, root.GetProperty("educations")[0].GetProperty("school_name_id").GetInt64());
            Assert.AreEqual("611720129", root.GetProperty("question_62153294").GetString());
            Assert.AreEqual(9001L, root.GetProperty("demographic_answers")[0].GetProperty("question_id").GetInt64());
            Assert.IsTrue(root.GetProperty("data_compliance").GetProperty("gdpr_consent_given").GetBoolean());
        }
    }
}
