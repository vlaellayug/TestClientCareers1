using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Text.Json;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.EasyApply;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.SuccessFactors.Tests
{
    [TestClass]
    public class SuccessFactorsApplicationSubmissionMapperTests
    {
        [TestMethod]
        public void Map_ConvertsGenericSubmissionToLegacySuccessFactorsRequest()
        {
            var mapper = SubmissionMapperTestFactory.Create();

            var result = mapper.Map(new ApplicationSubmitRequest
            {
                JobId = "3140",
                CandidateId = "123",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "country", FieldId = "country", Value = "GB" },
                    new ApplicationSubmissionValueDto { Name = "firstName", FieldId = "firstName", Value = "Jane" },
                    new ApplicationSubmissionValueDto { Name = "lastName", FieldId = "lastName", Value = "Doe" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", FieldId = "emailAddress", Value = "jane@example.com" },
                    new ApplicationSubmissionValueDto { Name = "candidateSource", FieldId = "candidateSource", Value = "55" },
                    new ApplicationSubmissionValueDto { Name = "ethnicity", FieldId = "ethnicity", Value = "68047" },
                    new ApplicationSubmissionValueDto { Name = "gender", FieldId = "gender", Value = "Female" },
                    new ApplicationSubmissionValueDto { Name = "convictionResponse", FieldId = "convictionResponse", Value = "123" },
                    new ApplicationSubmissionValueDto { Name = "convictionDetails", FieldId = "convictionDetails", Value = "None" },
                    new ApplicationSubmissionValueDto
                    {
                        Name = "question-10",
                        FieldId = "question-10",
                        Value = "Yes",
                        QuestionMetadata = new ApplicationQuestionMetadataDto
                        {
                            QuestionKey = "10",
                            QuestionOrder = "7",
                            QuestionType = "QUESTION_MULTI_CHOICE"
                        }
                    },
                    new ApplicationSubmissionValueDto
                    {
                        Name = "workExperience",
                        FieldId = "workExperience",
                        Value = JsonDocument.Parse("""[{ "jobTitle":"Driver","company":"Acme","from":"2024-01-01","to":"2024-03-01" }]""").RootElement
                    }
                ],
                Files =
                [
                    new ApplicationSubmissionFileDto
                    {
                        Name = "cvFile",
                        FieldId = "cvFile",
                        FileName = "cv.pdf",
                        ContentType = "application/pdf",
                        Base64 = "ZGF0YQ=="
                    }
                ]
            });

            Assert.AreEqual("3140", result.JobReqId);
            Assert.AreEqual("GB", result.CountryCode);
            Assert.AreEqual("Jane", result.FirstName);
            Assert.AreEqual("55", result.CandidateSource);
            Assert.AreEqual("68047", result.Ethnicity);
            Assert.AreEqual("Female", result.Gender);
            Assert.AreEqual("123", result.ConvictionResponse);
            Assert.AreEqual("None", result.ConvictionDetails);
            Assert.AreEqual("7", result.JobApplicationQuestionResponse!.Single().Order);
            Assert.AreEqual("Yes", result.JobApplicationQuestionResponse?.Single().Answer);
            Assert.AreEqual("cv.pdf", result.ResumeFileName);
            Assert.AreEqual("Driver", result.WorkExperience!.Single().JobTitle);
        }
    }
}
