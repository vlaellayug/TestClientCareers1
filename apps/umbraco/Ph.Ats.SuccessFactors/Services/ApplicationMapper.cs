using System.Globalization;
using System.Text.Json;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.Models;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Used to map front-end job application requests to SuccessFactors job application payloads.
    /// </summary>
    public static class ApplicationMapper
    {
        /// <summary>
        /// Converts a <see cref="JobApplicationRequest"/> to a <see cref="CandidateCreate"/> payload for SuccessFactors.
        /// </summary>
        /// <param name="input">The front-end JSON payload</param>
        /// <returns>The SF candidate payload model</returns>
        public static CandidateCreate ToSapCandidate(this JobApplicationRequest input)
        {
            var payload = new CandidateCreate
            {
                PrimaryEmail = input.ContactEmail,
                Salutation = SapRef.FromId(input.Salutation),
                FirstName = input.FirstName,
                LastName = input.LastName,
                ContactEmail = input.ContactEmail,
                CellPhone = input.CellPhone,
                Address = input.Address,
                City = input.City,
                State = SapNav.FromPicklist(input.State),
                Zip = input.Zip,
                Country = input.CountryCode,
                AgreeToPrivacyStatement = "true"
            };

            MapSharedCandidateProfile(input, payload, includeCoverLetter: false);
            MergeExtraFields(input.CandidateExtraFields, payload);

            return payload;
        }

        /// <summary>
        /// Converts a <see cref="JobApplicationRequest"/> to a <see cref="JobApplicationCreate"/> payload for SuccessFactors.
        /// </summary>
        /// <param name="input">The front-end JSON payload</param>
        /// <param name="resolvedCandidateId">The candidate Id the application is associated with</param>
        /// <returns>The SF payload model</returns>
        /// <exception cref="ArgumentException"></exception>
        public static JobApplicationCreate ToSapJobApplication(this JobApplicationRequest input, string resolvedCandidateId)
        {
            var payload = new JobApplicationCreate
            {
                JobReqId = input.JobReqId,
                CandidateId = resolvedCandidateId,
                CountryCode = input.CountryCode,
                FirstName = input.FirstName,
                LastName = input.LastName,
                ContactEmail = input.ContactEmail,
                CellPhone = input.CellPhone,
                Address = input.Address,
                City = input.City,
                Zip = input.Zip,
                Gender = input.Gender,
                FormerEmployee = input.FormerEmployee,
                ConvictionDetails = input.ConvictionDetails,

                // Convert Strings to SapRef Objects
                Salutation = SapRef.FromId(input.Salutation),
                State = SapNav.FromPicklist(input.State),
                Ethnicity = SapNav.FromPicklist(input.Ethnicity),
                VeteranStatus = SapNav.FromPicklist(input.VeteranStatus),
                DisabilityStatus = SapNav.FromPicklist(input.DisabilityStatus),
                CandidateSource = SapRef.FromId(input.CandidateSource),
                ConvictionResponse = SapRef.FromId(input.ConvictionResponse),

                // Map Questions
                Questions = input.JobApplicationQuestionResponse != null && input.JobApplicationQuestionResponse.Count > 0
                    ? input.JobApplicationQuestionResponse
                        .Select(q => new SapQuestionResponse
                        {
                            Order = q.Order ?? "0",
                            Answer = q.Answer ?? ""
                        }).ToList()
                    : null
            };

            MapSharedCandidateProfile(input, payload, includeCoverLetter: true);
            MergeExtraFields(input.JobApplicationExtraFields, payload);

            return payload;
        }

        /// <summary>
        /// Merges tenant-configured extra values into the OData payload's extension data.
        /// Skips entries whose <see cref="ExtraFieldValue.SapField"/> would collide with a property
        /// already populated by the strongly-typed mapping above (System.Text.Json would otherwise
        /// throw on duplicate keys).
        /// </summary>
        private static void MergeExtraFields(IDictionary<string, ExtraFieldValue>? extras, CandidateProfileOData payload)
        {
            if (extras == null || extras.Count == 0)
            {
                return;
            }

            var target = payload.Extensions ??= new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);

            foreach (var (_, extra) in extras)
            {
                if (string.IsNullOrWhiteSpace(extra.SapField) || target.ContainsKey(extra.SapField))
                {
                    continue;
                }

                var element = BuildExtraElement(extra);
                if (element.HasValue)
                {
                    target[extra.SapField] = element.Value;
                }
            }

            if (target.Count == 0)
            {
                payload.Extensions = null;
            }
        }

        private static JsonElement? BuildExtraElement(ExtraFieldValue extra)
        {
            var rawValue = extra.RawValue;

            switch (extra.Wrap)
            {
                case SuccessFactorsExtraFieldDefinition.WrapConstant:
                    // Constant ignores submitted value; the submission mapper feeds the constant in via RawValue.
                    return string.IsNullOrEmpty(rawValue) ? null : JsonSerializer.SerializeToElement(rawValue);

                case SuccessFactorsExtraFieldDefinition.WrapPicklist:
                    {
                        var nav = SapNav.FromPicklist(rawValue);
                        return nav == null ? null : JsonSerializer.SerializeToElement(nav);
                    }

                case SuccessFactorsExtraFieldDefinition.WrapReference:
                    {
                        var reference = SapRef.FromId(rawValue);
                        return reference == null ? null : JsonSerializer.SerializeToElement(reference);
                    }

                case SuccessFactorsExtraFieldDefinition.WrapNavEntity:
                    {
                        if (string.IsNullOrWhiteSpace(extra.NavEntityName))
                        {
                            return null;
                        }
                        var nav = SapNav.FromEntity(extra.NavEntityName!, rawValue);
                        return nav == null ? null : JsonSerializer.SerializeToElement(nav);
                    }

                case SuccessFactorsExtraFieldDefinition.WrapBoolean:
                    if (string.IsNullOrWhiteSpace(rawValue)) return null;
                    return bool.TryParse(rawValue, out var boolValue)
                        ? JsonSerializer.SerializeToElement(boolValue)
                        : null;

                case SuccessFactorsExtraFieldDefinition.WrapNumber:
                    if (string.IsNullOrWhiteSpace(rawValue)) return null;
                    if (long.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var intValue))
                    {
                        return JsonSerializer.SerializeToElement(intValue);
                    }
                    return decimal.TryParse(rawValue, NumberStyles.Number, CultureInfo.InvariantCulture, out var decimalValue)
                        ? JsonSerializer.SerializeToElement(decimalValue)
                        : null;

                case SuccessFactorsExtraFieldDefinition.WrapRaw:
                default:
                    return string.IsNullOrEmpty(rawValue) ? null : JsonSerializer.SerializeToElement(rawValue);
            }
        }

        private static void MapSharedCandidateProfile(JobApplicationRequest input, CandidateProfileOData payload, bool includeCoverLetter)
        {
            payload.Education = BuildEducation(input);
            payload.WorkExperience = BuildWorkExperience(input);
            payload.Resume = BuildResume(input, isCandidateResume: payload is CandidateCreate);

            if (includeCoverLetter && payload is JobApplicationCreate application)
            {
                application.CoverLetter = BuildCoverLetter(input);
            }
        }

        private static SapListWrapper<SapEducation>? BuildEducation(JobApplicationRequest input)
        {
            if (input.Education == null || input.Education.Count == 0)
            {
                return null;
            }

            return new SapListWrapper<SapEducation>
            {
                Results = input.Education.Select(e => new SapEducation
                {
                    School = e.SchoolName,
                    Degree = e.Degree,
                    Major = e.Major,
                    StartDate = e.From,
                    EndDate = e.To
                }).ToList()
            };
        }

        private static SapListWrapper<SapWork>? BuildWorkExperience(JobApplicationRequest input)
        {
            if (input.WorkExperience == null || input.WorkExperience.Count == 0)
            {
                return null;
            }

            return new SapListWrapper<SapWork>
            {
                Results = input.WorkExperience.Select(w => new SapWork
                {
                    Employer = w.Company,
                    StartTitle = w.JobTitle,
                    StartDate = w.From,
                    EndDate = w.To
                }).ToList()
            };
        }

        private static SapAttachment? BuildResume(JobApplicationRequest input, bool isCandidateResume)
        {
            if (string.IsNullOrWhiteSpace(input.ResumeContent))
            {
                return null;
            }

            return new SapAttachment
            {
                FileName = input.ResumeFileName ?? "Resume.pdf",
                FileContent = input.ResumeContent,
                OwnerIdType = isCandidateResume ? "CANDIDATE_ID" : null,
                Viewable = isCandidateResume ? true : null
            };
        }

        private static SapAttachment? BuildCoverLetter(JobApplicationRequest input)
        {
            if (string.IsNullOrWhiteSpace(input.CoverLetterContent))
            {
                return null;
            }

            return new SapAttachment
            {
                FileName = input.CoverLetterFileName ?? "CoverLetter.pdf",
                FileContent = input.CoverLetterContent,
                ModuleCategory = "COVERLETTER"
            };
        }
    }
}
