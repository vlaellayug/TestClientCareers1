using System.Text.Json;
using System.Text.Json.Serialization;
using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;

namespace Ph.Ats.SuccessFactors.Tests
{
    [TestClass]
    public class CandidateMappingTests
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        [TestMethod]
        public void ToSapCandidate_MapsResumeEducationAndWorkExperience()
        {
            var request = BuildRequest();

            var candidate = request.ToSapCandidate();

            Assert.AreEqual(request.ContactEmail, candidate.PrimaryEmail);
            Assert.AreEqual(request.Address, candidate.Address);
            Assert.IsNotNull(candidate.Resume);
            Assert.AreEqual("John_Smith_CV.docx", candidate.Resume.FileName);
            Assert.AreEqual("CANDIDATE_ID", candidate.Resume.OwnerIdType);
            Assert.IsTrue(candidate.Resume.Viewable.HasValue && candidate.Resume.Viewable.Value);
            Assert.IsNotNull(candidate.Education);
            Assert.IsNotNull(candidate.WorkExperience);
            Assert.AreEqual(2, candidate.Education.Results?.Count);
            Assert.AreEqual(2, candidate.WorkExperience.Results?.Count);
            Assert.AreEqual("University of Manchester", candidate.Education.Results?[0].School);
            Assert.AreEqual("Tech Solutions Ltd", candidate.WorkExperience.Results?[0].Employer);
        }

        [TestMethod]
        public void ToSapJobApplication_MapsSharedDataButLeavesCandidateResumeMetadataUnset()
        {
            var request = BuildRequest();

            var application = request.ToSapJobApplication("4927");

            Assert.AreEqual("4927", application.CandidateId);
            Assert.AreEqual(request.Address, application.Address);
            Assert.IsNotNull(application.Resume);
            Assert.IsNull(application.Resume.OwnerIdType);
            Assert.IsNull(application.Resume.Viewable);
            Assert.IsNotNull(application.Education);
            Assert.IsNotNull(application.WorkExperience);
        }

        [TestMethod]
        public void CandidateSerialisation_OmitsNullDegreeAndMajor()
        {
            var request = BuildRequest();
            request.Education =
            [
                new FeEducation
                {
                    SchoolName = "Eton College",
                    Degree = null,
                    Major = null,
                    From = new DateTime(2011, 9, 1),
                    To = new DateTime(2018, 6, 30)
                }
            ];

            var candidate = request.ToSapCandidate();
            var json = JsonSerializer.Serialize(candidate, JsonOptions);

            Assert.DoesNotContain(json, "\"degree\"");
            Assert.DoesNotContain(json, "\"major\"");
            Assert.Contains("\"education\"", json);
            Assert.Contains("\"resume\"", json);
        }

        [TestMethod]
        public void CandidateSerialisation_OmitsEmptyOptionalCollectionsAndResume()
        {
            var request = BuildRequest();
            request.Education = null;
            request.WorkExperience = [];
            request.ResumeContent = null;
            request.ResumeFileName = null;
            request.Address = null;

            var candidate = request.ToSapCandidate();
            var json = JsonSerializer.Serialize(candidate, JsonOptions);

            Assert.DoesNotContain(json, "\"address\"");
            Assert.DoesNotContain(json, "\"education\"");
            Assert.DoesNotContain(json, "\"outsideWorkExperience\"");
            Assert.DoesNotContain(json, "\"resume\"");
        }

        private static JobApplicationRequest BuildRequest()
        {
            return new JobApplicationRequest
            {
                JobReqId = "3101",
                CandidateId = "1234",
                CountryCode = "GB",
                Salutation = "1645",
                FirstName = "John",
                LastName = "Smith",
                ContactEmail = "john.smith@test.com",
                CellPhone = "07700 900123",
                Address = "10 Downing Street",
                City = "London",
                Zip = "SW1A 1AA",
                State = "20551",
                Education =
                [
                    new FeEducation
                    {
                        SchoolName = "University of Manchester",
                        Degree = "10709",
                        Major = "11909",
                        From = new DateTime(2018, 9, 1),
                        To = new DateTime(2021, 6, 30)
                    },
                    new FeEducation
                    {
                        SchoolName = "Eton College",
                        From = new DateTime(2011, 9, 1),
                        To = new DateTime(2018, 6, 30)
                    }
                ],
                WorkExperience =
                [
                    new FeWork
                    {
                        Company = "Tech Solutions Ltd",
                        JobTitle = "Junior Developer",
                        From = new DateTime(2021, 7, 1),
                        To = new DateTime(2023, 12, 31)
                    },
                    new FeWork
                    {
                        Company = "Innovate Corp",
                        JobTitle = "Intern",
                        From = new DateTime(2020, 6, 1),
                        To = new DateTime(2020, 8, 31)
                    }
                ],
                ResumeContent = "base64-resume",
                ResumeFileName = "John_Smith_CV.docx"
            };
        }
    }
}
