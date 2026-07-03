using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Helpers;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Soap.Models.Apply;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Service to generate SOAP requests for candidate applications to Workday.
    /// </summary>
    public sealed class ApplicationRequestCreator : IApplicationRequestCreator
    {
        private readonly WorkdayConfig config;
        private readonly IWorkdayIntegrationsService integrationsService;
        private readonly IApplicantSourceService applicantSourceService;
        private static readonly string[] expectedDateFormats = ["yyyy-MM", "yyyy-MM-dd"];

        public ApplicationRequestCreator(IOptions<WorkdayConfig> config, IWorkdayIntegrationsService integrationsService, IApplicantSourceService applicantSourceService)
        {
            this.config = config.Value;
            this.integrationsService = integrationsService;
            this.applicantSourceService = applicantSourceService;
        }

        /// <summary>
        /// Generates a SOAP request XML string for the given candidate application data.
        /// </summary>
        /// <param name="app">The application data</param>
        /// <param name="languageCode">The language code for context</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>An XML string</returns>
        public async Task<string> GenerateSoapRequestXmlAsync(CandidateApplicationData app, string? languageCode = null, CancellationToken ct = default)
        {
            var envelope = await GenerateSoapRequestAsync(app, languageCode, ct);

            // Serialize the envelope to XML
            var xml = SerializeSoapEnvelopeAsXml(envelope);

            return xml;
        }

        /// <summary>
        /// Generates a CandidateRequestSoapEnvelope object populated with the candidate application data.
        /// </summary>
        /// <param name="app">The application data</param>
        /// <param name="languageCode">The language code for context</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>A candidate request object</returns>
        public async Task<CandidateRequestSoapEnvelope> GenerateSoapRequestAsync(CandidateApplicationData app, string? languageCode = null, CancellationToken ct = default)
        {
            // Create the initial SOAP envelope
            var envelope = await CreateSoapEnvelope(app, languageCode, ct);

            // Map CV attachment if available
            MapCvAttachment(envelope, app);

            // Map all ResumeData sections
            MapQuestionnaireResponses(envelope, app);
            MapCandidateSkills(envelope, app);
            MapCandidateExperience(envelope, app);
            MapCandidateEducation(envelope, app);

            // Pass languageCode to get localized default language ability if needed
            var defaultLanguageAbilityType = await integrationsService.GetDefaultLanguageAbilityTypeAsync(languageCode, ct);

            // Map candidate languages
            MapCandidateLanguages(envelope, app, defaultLanguageAbilityType);

            return envelope;
        }

        /// <summary>
        /// Serializes the SoapEnvelope object into an XML string.
        /// </summary>
        /// <param name="envelope">The SoapEnvelope object to serialize.</param>
        /// <returns>The XML string representation of the SoapEnvelope.</returns>
        public string SerializeSoapEnvelopeAsXml(CandidateRequestSoapEnvelope envelope)
        {
            var serializer = new XmlSerializer(typeof(CandidateRequestSoapEnvelope));

            using (var ms = new MemoryStream())
            {
                var settings = new XmlWriterSettings
                {
                    Encoding = Encoding.UTF8,
                    Indent = true,
                    OmitXmlDeclaration = false
                };

                using (var xw = XmlWriter.Create(ms, settings))
                {
                    var ns = new XmlSerializerNamespaces();
                    ns.Add("env", XmlNamespaces.SoapEnv);
                    ns.Add("bsvc", XmlNamespaces.WorkdayBsvc);
                    serializer.Serialize(xw, envelope, ns);
                }

                ms.Position = 0;
                using (var reader = new StreamReader(ms, Encoding.UTF8))
                {
                    return reader.ReadToEnd().Trim();
                }
            }
        }

        /// <summary>
        /// Creates and populates the initial SoapEnvelope object with core candidate and job application details.
        /// </summary>
        /// <param name="app">The candidate application data.</param>
        /// <param name="languageCode">The language code context.</param>
        /// <returns>A populated SoapEnvelope object.</returns>
        private async Task<CandidateRequestSoapEnvelope> CreateSoapEnvelope(CandidateApplicationData app, string? languageCode, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(app.RecruitingStage))
            {
                var defaultStage = await integrationsService.GetDefaultRecruitingStageAsync(languageCode, ct);

                if (defaultStage != null)
                {
                    app.RecruitingStage = defaultStage.Reference.Id;
                }
            }

            if (string.IsNullOrWhiteSpace(app.RecruitingStage))
            {
                var configuredStage = config.Apply.InitialRecruitingStage;
                throw new InvalidOperationException(
                    $"Unable to resolve Workday recruiting stage '{configuredStage}'. Check the Workday Apply configuration and ensure the configured stage matches a valid Workday recruiting stage.");
            }

            // Get the source using the language context (critical for localized source names)
            var source = await applicantSourceService.GetApplicantSourceOrDefault(app.Candidate.ApplicantSource, languageCode, ct);

            var envelope = new CandidateRequestSoapEnvelope
            {
                Body = new SoapBody
                {
                    PutCandidateRequest = new PutCandidateRequest
                    {
                        CandidateData = new CandidateData
                        {
                            NameData = new NameData
                            {
                                LegalName = new LegalName
                                {
                                    NameDetail = new NameDetailData
                                    {
                                        FirstName = app.Candidate.FirstName,
                                        LastName = app.Candidate.LastName,
                                    }
                                }
                            },
                            ContactData = new ContactData
                            {
                                EmailAddress = app.Candidate.EmailAddress,
                                LocationData = app.Candidate.Location == null
                                    ? null
                                    : new LocationData
                                    {
                                        // Address_Line_1 is only sent when the tenant supports it (CollectStreetAddress).
                                        // Workday validates address components per country and rejects the whole request
                                        // if Address_Line_1 is not valid for the resolved country, so it is omitted when off.
                                        AddressLine1 = config.Apply.CollectStreetAddress ? app.Candidate.Location.AddressLine1 : null,
                                        City = app.Candidate.Location.City,
                                        CountryReference = new CountryReference(app.Candidate.Location.CountryCode),
                                        PostalCode = app.Candidate.Location.PostCode,
                                        CountryRegionReference = !string.IsNullOrEmpty(app.Candidate.Location.RegionCode) && app.Candidate.Location.RegionCode.Length == 2 ? new CountryRegionReference(app.Candidate.Location.RegionCode) : null
                                    },
                                PhoneDeviceTypeReference = new PhoneDeviceTypeReference { ID = new WorkdayId(app.Candidate.PhoneTypeReference) },
                                CountryPhoneCodeReference = new CountryPhoneCodeReference(app.Candidate.PhoneCodeReference),
                                PhoneNumber = app.Candidate.PhoneNumber
                            },
                            JobApplicationData = new JobApplicationData
                            {
                                JobAppliedToData = new JobAppliedToData
                                {
                                    JobRequisitionReference = new JobRequisitionReference(app.JobId),
                                    StageReference = new StageReference(app.RecruitingStage)
                                }
                            }
                        }
                    }
                }
            };

            // Preferred name is only sent when the tenant supports it (CollectPreferredName) and the candidate
            // actually supplied at least one preferred component. When omitted, Workday falls back to the legal
            // name as the preferred name. Sending Preferred_Name while the tenant's "Collect Preferred Names"
            // setting is off rejects the request.
            //
            // When present, Preferred_Name uses the same Name_Detail_Data as legal name, so First_Name and
            // Last_Name are both required by Workday. Candidates commonly supply only a preferred first name
            // (e.g. "Kaz"), so any preferred component the candidate leaves blank falls back to the legal value.
            if (config.Apply.CollectPreferredName
                && (!string.IsNullOrWhiteSpace(app.Candidate.PreferredFirstName) || !string.IsNullOrWhiteSpace(app.Candidate.PreferredLastName)))
            {
                envelope.Body.PutCandidateRequest.CandidateData.NameData.PreferredName = new PreferredName
                {
                    NameDetail = new NameDetailData
                    {
                        FirstName = string.IsNullOrWhiteSpace(app.Candidate.PreferredFirstName)
                            ? app.Candidate.FirstName
                            : app.Candidate.PreferredFirstName,
                        LastName = string.IsNullOrWhiteSpace(app.Candidate.PreferredLastName)
                            ? app.Candidate.LastName
                            : app.Candidate.PreferredLastName,
                    }
                };
            }

            // If we have what looks like a current Workday candidate ID, set it in the request
            if (ValidationHelper.LooksLikeWorkdayWid(app.Candidate.CandidateId))
            {
                envelope.Body.PutCandidateRequest.CandidateReference = new CandidateReference(app.Candidate.CandidateId);
            }

            // If we have a source reference, set it in the request
            if (source != null)
            {
                envelope.Body.PutCandidateRequest.CandidateData.JobApplicationData.JobAppliedToData.SourceReference = source;
            }

            // personal info (voluntary disclosures)
            // currently this is only for US located jobs and is optional
            if (!string.IsNullOrEmpty(app.Candidate.GenderTypeReference) || !string.IsNullOrEmpty(app.Candidate.VeteranStatusReference) || !string.IsNullOrEmpty(app.Candidate.EthnicityReference))
            {
                envelope.Body.PutCandidateRequest.CandidateData.JobApplicationData.JobAppliedToData.PersonalInformationData = new PersonalInformationData
                {
                    GenderReference = !string.IsNullOrEmpty(app.Candidate.GenderTypeReference) ? new GenderReference(app.Candidate.GenderTypeReference) : null,
                    VeteransStatusReference = !string.IsNullOrEmpty(app.Candidate.VeteranStatusReference) ? new VeteransStatusReference(app.Candidate.VeteranStatusReference) : null,
                    EthnicityReference = !string.IsNullOrEmpty(app.Candidate.EthnicityReference) ? new EthnicityReference(app.Candidate.EthnicityReference) : null,
                };
            }

            // social web links
            if (app.Candidate.SocialLinks != null && app.Candidate.SocialLinks.Where(x => !string.IsNullOrWhiteSpace(x.Url)).Any())
            {
                envelope.Body.PutCandidateRequest.CandidateData.ContactData.WebsiteData = new WebsiteData()
                {
                    UrlAddress = app.Candidate.SocialLinks.Select(link => link.Url).ToList()
                };
            }

            return envelope;
        }

        /// <summary>
        /// Ensures the nested ResumeData object exists on the envelope and returns it.
        /// This avoids repetitive null-checking in each mapping method.
        /// </summary>
        /// <param name="envelope">The main SOAP envelope.</param>
        /// <returns>The existing or newly created ResumeData object.</returns>
        private static ResumeData EnsureResumeDataExists(CandidateRequestSoapEnvelope envelope)
        {
            if (envelope.Body.PutCandidateRequest.CandidateData.JobApplicationData == null)
            {
                envelope.Body.PutCandidateRequest.CandidateData.JobApplicationData = new JobApplicationData();
            }

            if (envelope.Body.PutCandidateRequest.CandidateData.JobApplicationData.ResumeData == null)
            {
                envelope.Body.PutCandidateRequest.CandidateData.JobApplicationData.ResumeData = new ResumeData();
            }

            return envelope.Body.PutCandidateRequest.CandidateData.JobApplicationData.ResumeData;
        }

        private static void MapCandidateSkills(CandidateRequestSoapEnvelope envelope, CandidateApplicationData app)
        {
            if (app.Candidate.Skills == null || app.Candidate.Skills.Length == 0)
            {
                return;
            }
            var resumeData = EnsureResumeDataExists(envelope);
            resumeData.SkillData = app.Candidate.Skills.Select(skillName => new SkillData
            {
                SkillName = skillName
            }).ToList();
        }

        private static void MapCandidateExperience(CandidateRequestSoapEnvelope envelope, CandidateApplicationData app)
        {
            if (app.Candidate.WorkExperience == null || app.Candidate.WorkExperience.Count == 0)
            {
                return;
            }
            var resumeData = EnsureResumeDataExists(envelope);
            resumeData.ExperienceData = app.Candidate.WorkExperience.Select(exp => new ExperienceData()
            {
                CompanyName = exp.Company,
                CurrentlyWorkHere = exp.CurrentlyWorkHere,
                Description = exp.Description,
                Location = exp.Location,
                Title = exp.JobTitle,
                StartMonth = ParseMonth(exp.FromDate).ToString(),
                StartYear = ParseYear(exp.FromDate).ToString(),
                EndMonth = ParseMonth(exp.ToDate).ToString(),
                EndYear = ParseYear(exp.ToDate).ToString()
            }).ToList();
        }

        private static void MapCandidateEducation(CandidateRequestSoapEnvelope envelope, CandidateApplicationData app)
        {
            if (app.Candidate.EducationExperience == null || app.Candidate.EducationExperience.Count == 0)
            {
                return;
            }
            var resumeData = EnsureResumeDataExists(envelope);
            resumeData.EducationData = app.Candidate.EducationExperience.Select(ed => new EducationData()
            {
                DegreeReference = !string.IsNullOrEmpty(ed.DegreeReference) ? new DegreeReference(ed.DegreeReference) : null,
                FieldOfStudyReference = !string.IsNullOrEmpty(ed.FieldOfStudyReference) ? new FieldOfStudyReference(ed.FieldOfStudyReference) : null,
                GradeAverage = ed.GradeAverage,
                SchoolName = ed.SchoolName,
            }).ToList();
        }

        private static void MapCandidateLanguages(CandidateRequestSoapEnvelope envelope, CandidateApplicationData app, WorkdayReference? defaultLanguageAbilityTypeRef)
        {
            if (app.Candidate.LanguageExperience == null || app.Candidate.LanguageExperience.Count == 0 || defaultLanguageAbilityTypeRef == null)
            {
                return;
            }
            var resumeData = EnsureResumeDataExists(envelope);
            resumeData.LanguageData = app.Candidate.LanguageExperience.Where(x => x.LanguageSpoken != null).Select(lang => new LanguageData()
            {
                LanguageReference = new LanguageReference(lang.LanguageSpoken),
                Language = new Language()
                {
                    Native = lang.Fluent,
                    LanguageAbility = new LanguageAbility()
                    {
                        LanguageAbilityData = new LanguageAbilityData
                        {
                            // Language_Proficiency_Reference is optional in the Workday schema and is only sent when the
                            // candidate supplied one. The lookup offered to candidates is restricted to the tenant's
                            // enabled Language Proficiency Levels via WorkdayLookupFilters; without that allowlist the
                            // global list contains values Workday rejects on Put_Candidate, so leave it empty/off.
                            LanguageProficiencyReference = !string.IsNullOrWhiteSpace(lang.LanguageProficiency)
                                ? new LanguageProficiencyReference(lang.LanguageProficiency)
                                : null,
                            // Prefer the candidate's selected ability type; fall back to the filtered default when empty.
                            LanguageAbilityTypeReference = new LanguageAbilityTypeReference(
                                !string.IsNullOrWhiteSpace(lang.LanguageAbility)
                                    ? lang.LanguageAbility
                                    : defaultLanguageAbilityTypeRef.Reference.Id)
                        }
                    }
                }
            }).ToList();
        }

        /// <summary>
        /// Maps CV attachment data to the SoapEnvelope if available.
        /// </summary>
        /// <param name="envelope">The SoapEnvelope to update.</param>
        /// <param name="app">The candidate application data.</param>
        private static void MapCvAttachment(CandidateRequestSoapEnvelope envelope, CandidateApplicationData app)
        {
            if (app.Attachments != null && app.Attachments.Count > 0)
            {
                var cv = app.Attachments.FirstOrDefault(a =>
                    a.FileType.InvariantEquals("cv")
                    || a.FileType.InvariantEquals("resume")) ?? app.Attachments.First();

                if (cv == null)
                {
                    return; // No CV attachment found
                }

                if (envelope.Body.PutCandidateRequest.CandidateData.JobApplicationData == null)
                {
                    envelope.Body.PutCandidateRequest.CandidateData.JobApplicationData = new JobApplicationData();
                }

                var resumeAttachment = new ResumeAttachmentData
                {
                    Filename = cv.FileName,
                    FileContent = cv.FileContent
                };

                // Populate the MIME (content) type so Workday shows the correct file icon and
                // renders the resume inline for recruiters rather than forcing a download.
                // Workday expects the reference ID typed as Content_Type_ID (e.g. "application/pdf"),
                // not a WID. See ResumeAttachmentData in Put_Candidate_Request.
                if (!string.IsNullOrWhiteSpace(cv.ContentType))
                {
                    resumeAttachment.MimeTypeReference = new MimeTypeReference
                    {
                        ID = new WorkdayId("Content_Type_ID", cv.ContentType)
                    };
                }

                envelope.Body.PutCandidateRequest.CandidateData.JobApplicationData.ResumeAttachmentData =
                    resumeAttachment;
            }
        }

        /// <summary>
        /// Maps questionnaire responses to the SoapEnvelope if available.
        /// </summary>
        /// <param name="envelope">The SoapEnvelope to update.</param>
        /// <param name="app">The candidate application data.</param>
        private static void MapQuestionnaireResponses(CandidateRequestSoapEnvelope envelope, CandidateApplicationData app)
        {
            // 1. Early exit if there is no questionnaire data to process.
            if (app.ScreeningQuestionnaires == null || app.ScreeningQuestionnaires.Count == 0)
            {
                return;
            }

            // 2. Get or create the ResumeData object using the helper method.
            var resumeData = EnsureResumeDataExists(envelope);

            // 3. Map the questionnaire data and assign it ONLY to the relevant property.
            //    This leaves other properties like SkillData, ExperienceData, etc., untouched.
            resumeData.QuestionnaireResponseData =
                app.ScreeningQuestionnaires.Select(q => new QuestionnaireResponseData
                {
                    ResponseData = new ResponseData
                    {
                        QuestionnaireReference = new QuestionnaireReference(q.QuestionnaireId),
                        QuestionnaireAnswerData = MapToQuestionnaireAnswerData(q)
                    },
                }).ToList();
        }

        private static int? ParseYear(string? dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString))
                return null;

            // Try exact parse with multiple formats
            if (DateTime.TryParseExact(dateString, expectedDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var dt))
            {
                return dt.Year;
            }

            return null;
        }

        /// <summary>
        /// Parses the month component from a "yyyy-MM" or "yyyy-MM-dd" string.
        /// Returns null if the input is null/empty, not in one of the exact formats, or out of range [1..12].
        /// </summary>
        private static int? ParseMonth(string? dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString))
                return null;

            // Try exact parse with multiple formats
            if (DateTime.TryParseExact(dateString, expectedDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var dt))
            {
                return dt.Month; // 1..12
            }

            return null;
        }

        /// <summary>
        /// Maps the candidate questionnaire data to a list of QuestionnaireAnswerData that can be used in the SOAP request.
        /// </summary>
        /// <param name="source">The source questionnaire</param>
        /// <returns>A list of QuestionnaireAnswerData</returns>
        private static List<QuestionnaireAnswerData> MapToQuestionnaireAnswerData(CandidateQuestionnaire source)
        {
            var targetList = new List<QuestionnaireAnswerData>();

            foreach (var answer in source.Answers)
            {
                if (answer.Answers == null || answer.Answers.Count == 0)
                {
                    continue;
                }

                var questionnaireAnswer = new QuestionnaireAnswerData
                {
                    QuestionOrder = answer.Order,
                    MultipleChoiceAnswerData = [],
                    AttachmentAnswerData = []
                };

                switch (answer.Type.ToUpperInvariant())
                {
                    case "TEXT":
                        questionnaireAnswer.AnswerText = answer.Answers.FirstOrDefault();
                        break;

                    case "NUMERIC":
                        questionnaireAnswer.AnswerNumeric = answer.Answers.FirstOrDefault();
                        break;

                    case "DATE":
                        questionnaireAnswer.AnswerDate = answer.Answers.FirstOrDefault();
                        break;

                    case "MULTIPLE_CHOICE_SINGLE_SELECT":
                    case "MULTIPLE_CHOICE_MULTI_SELECT":
                        foreach (var mcAnswer in answer.Answers)
                        {
                            questionnaireAnswer.MultipleChoiceAnswerData.Add(new MultipleChoiceAnswerData()
                            {
                                MultipleChoiceAnswerReference = new MultipleChoiceAnswerReference(mcAnswer)
                            });
                        }
                        break;

                    default:
                        break;
                }
                targetList.Add(questionnaireAnswer);
            }

            return targetList;
        }
    }
}
