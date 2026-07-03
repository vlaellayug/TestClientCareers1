using System.Text.Json;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.SuccessFactors.Tests
{
    /// <summary>
    /// Verifies that tenant-configured extra fields flow through the submission mapper into the
    /// SAP OData payload with the correct wrapping (picklist / reference / raw / constant).
    /// </summary>
    [TestClass]
    public class SuccessFactorsExtraFieldsTests
    {
        [TestMethod]
        public void Map_PopulatesExtraFieldDictionariesFromSubmittedValues()
        {
            var extras = new SuccessFactorsExtraFieldsConfig
            {
                Sections =
                {
                    new SuccessFactorsSectionDefinition
                    {
                        Section = SuccessFactorsSectionDefinition.Candidate,
                        Fields =
                        {
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "areaOfUK", SapField = "areaOfUK", Stage = "both",
                                ControlType = "select", Wrap = SuccessFactorsExtraFieldDefinition.WrapPicklist,
                                RequireSapMetadataSupport = false
                            },
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "candidateCounty", SapField = "County", Stage = "candidate",
                                ControlType = "select", Wrap = SuccessFactorsExtraFieldDefinition.WrapPicklist,
                                RequireSapMetadataSupport = false
                            },
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "currentSalary", SapField = "currentSalary", Stage = "candidate",
                                ControlType = "number", Wrap = SuccessFactorsExtraFieldDefinition.WrapNumber,
                                RequireSapMetadataSupport = false
                            },
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "agreeToPrivacy", SapField = "agreeToPrivacy", Stage = "candidate",
                                ControlType = "checkbox", Wrap = SuccessFactorsExtraFieldDefinition.WrapConstant,
                                ConstantValue = "true", RequireSapMetadataSupport = false
                            }
                        }
                    },
                    new SuccessFactorsSectionDefinition
                    {
                        Section = SuccessFactorsSectionDefinition.JobApplicationDetails,
                        Fields =
                        {
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "applicationCounty", SapField = "County", Stage = "jobApplication",
                                ControlType = "select", Wrap = SuccessFactorsExtraFieldDefinition.WrapPicklist,
                                RequireSapMetadataSupport = false
                            },
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "criminalConviction", SapField = "criminalConviction", Stage = "jobApplication",
                                ControlType = "select", Wrap = SuccessFactorsExtraFieldDefinition.WrapPicklist,
                                RequireSapMetadataSupport = false
                            }
                        }
                    }
                }
            };

            var mapper = SubmissionMapperTestFactory.Create(extras);

            var result = mapper.Map(new ApplicationSubmitRequest
            {
                JobId = "JOB-1",
                CandidateId = "CAND-1",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "country", FieldId = "country", Value = "GB" },
                    new ApplicationSubmissionValueDto { Name = "firstName", FieldId = "firstName", Value = "Jane" },
                    new ApplicationSubmissionValueDto { Name = "lastName", FieldId = "lastName", Value = "Doe" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", FieldId = "emailAddress", Value = "jane@example.com" },
                    new ApplicationSubmissionValueDto { Name = "areaOfUK", FieldId = "areaOfUK", Value = "55612" },
                    new ApplicationSubmissionValueDto { Name = "candidateCounty", FieldId = "candidateCounty", Value = "87644" },
                    new ApplicationSubmissionValueDto { Name = "applicationCounty", FieldId = "applicationCounty", Value = "12345" },
                    new ApplicationSubmissionValueDto { Name = "criminalConviction", FieldId = "criminalConviction", Value = "68047" },
                    new ApplicationSubmissionValueDto { Name = "currentSalary", FieldId = "currentSalary", Value = "40000" }
                ]
            });

            // Both stages: areaOfUK present in candidate AND jobApplication maps.
            Assert.IsTrue(result.CandidateExtraFields.ContainsKey("areaOfUK"));
            Assert.IsTrue(result.JobApplicationExtraFields.ContainsKey("areaOfUK"));
            Assert.AreEqual("55612", result.CandidateExtraFields["areaOfUK"].RawValue);

            // Stage-specific picklists with the same SAP target use whichever value matched the stage.
            Assert.AreEqual("87644", result.CandidateExtraFields["County"].RawValue);
            Assert.AreEqual("12345", result.JobApplicationExtraFields["County"].RawValue);

            // Constant: candidate-stage emits regardless of submitted input.
            Assert.AreEqual("true", result.CandidateExtraFields["agreeToPrivacy"].RawValue);

            // Number: passes raw submitted text through, wrap mode coerces at OData time.
            Assert.AreEqual("40000", result.CandidateExtraFields["currentSalary"].RawValue);

            // Job-application stage stayed clear of candidate-only entries.
            Assert.IsFalse(result.JobApplicationExtraFields.ContainsKey("currentSalary"));
            Assert.IsFalse(result.JobApplicationExtraFields.ContainsKey("agreeToPrivacy"));
        }

        [TestMethod]
        public void Map_DropsExtrasWhoseSapFieldCollidesWithStrongTypedProperty()
        {
            var extras = new SuccessFactorsExtraFieldsConfig
            {
                Sections =
                {
                    new SuccessFactorsSectionDefinition
                    {
                        Section = SuccessFactorsSectionDefinition.Candidate,
                        Fields =
                        {
                            // 'firstName' is on the reserved list — should be skipped silently.
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "firstName", SapField = "firstName", Stage = "candidate",
                                Wrap = SuccessFactorsExtraFieldDefinition.WrapRaw, RequireSapMetadataSupport = false
                            }
                        }
                    }
                }
            };

            var mapper = SubmissionMapperTestFactory.Create(extras);

            var result = mapper.Map(new ApplicationSubmitRequest
            {
                JobId = "JOB-1",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "country", FieldId = "country", Value = "GB" },
                    new ApplicationSubmissionValueDto { Name = "firstName", FieldId = "firstName", Value = "Jane" },
                    new ApplicationSubmissionValueDto { Name = "lastName", FieldId = "lastName", Value = "Doe" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", FieldId = "emailAddress", Value = "jane@example.com" }
                ]
            });

            Assert.AreEqual("Jane", result.FirstName);
            Assert.IsFalse(result.CandidateExtraFields.ContainsKey("firstName"));
        }

        [TestMethod]
        public void ToSapCandidate_MergesExtraFieldsIntoOdataExtensionsWithCorrectWrapping()
        {
            var request = BuildRequiredRequest();
            request.CandidateExtraFields["areaOfUK"] = new ExtraFieldValue
            {
                SapField = "areaOfUK",
                Wrap = SuccessFactorsExtraFieldDefinition.WrapPicklist,
                RawValue = "55612"
            };
            request.CandidateExtraFields["currentBenefitsPackage"] = new ExtraFieldValue
            {
                SapField = "currentBenefitsPackage",
                Wrap = SuccessFactorsExtraFieldDefinition.WrapRaw,
                RawValue = "Benefits package"
            };
            request.CandidateExtraFields["currentSalary"] = new ExtraFieldValue
            {
                SapField = "currentSalary",
                Wrap = SuccessFactorsExtraFieldDefinition.WrapNumber,
                RawValue = "40000"
            };

            var candidate = request.ToSapCandidate();
            var json = JsonSerializer.Serialize(candidate);

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            // Picklist wrap → SapNav { __metadata: { type: "SFOData.PicklistOption" }, id: "55612" }.
            // SAP's JobApplication validator only resolves the inline {type, id} form; the URI-link
            // form parses but fails required-field validation as "<field> required for external candidate".
            var areaOfUk = root.GetProperty("areaOfUK");
            Assert.AreEqual(
                "SFOData.PicklistOption",
                areaOfUk.GetProperty("__metadata").GetProperty("type").GetString());
            Assert.AreEqual("55612", areaOfUk.GetProperty("id").GetString());

            // Raw wrap → string passthrough.
            Assert.AreEqual("Benefits package", root.GetProperty("currentBenefitsPackage").GetString());

            // Number wrap → JSON number.
            Assert.AreEqual(JsonValueKind.Number, root.GetProperty("currentSalary").ValueKind);
            Assert.AreEqual(40000, root.GetProperty("currentSalary").GetInt32());
        }

        [TestMethod]
        public void ToSapJobApplication_MergesExtrasOnlyForJobApplicationStage()
        {
            var request = BuildRequiredRequest();
            request.CandidateExtraFields["candidateOnly"] = new ExtraFieldValue
            {
                SapField = "candidateOnly",
                Wrap = SuccessFactorsExtraFieldDefinition.WrapRaw,
                RawValue = "candidate-value"
            };
            request.JobApplicationExtraFields["jobOnly"] = new ExtraFieldValue
            {
                SapField = "jobOnly",
                Wrap = SuccessFactorsExtraFieldDefinition.WrapReference,
                RawValue = "999"
            };

            var application = request.ToSapJobApplication("CAND-1");
            var json = JsonSerializer.Serialize(application);

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            // Job application gets the jobOnly entry, with reference wrapping → { id: "999" }.
            Assert.AreEqual("999", root.GetProperty("jobOnly").GetProperty("id").GetString());

            // candidateOnly should NOT be present on the job application payload.
            Assert.IsFalse(root.TryGetProperty("candidateOnly", out _));
        }

        private static JobApplicationRequest BuildRequiredRequest()
        {
            return new JobApplicationRequest
            {
                JobReqId = "JOB-1",
                CountryCode = "GB",
                FirstName = "Jane",
                LastName = "Doe",
                ContactEmail = "jane@example.com"
            };
        }
    }
}
