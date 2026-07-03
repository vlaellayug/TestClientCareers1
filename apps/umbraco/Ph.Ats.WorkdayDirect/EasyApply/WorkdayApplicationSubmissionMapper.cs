using System.Globalization;
using System.Text.Json;
using Ph.Ats.WorkdayDirect.Models;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.WorkdayDirect.EasyApply
{
    /// <summary>
    /// Maps the generic application submission contract into Workday models.
    /// </summary>
    public sealed class WorkdayApplicationSubmissionMapper
    {
        /// <summary>
        /// Maps the generic application submission request into a <see cref="CandidateApplicationData"/> instance that can be used for Workday integration.
        /// </summary>
        /// <param name="request">The generic application submission request.</param>
        /// <returns>A <see cref="CandidateApplicationData"/> instance populated with the mapped data.</returns>
        public CandidateApplicationData Map(ApplicationSubmitRequest request)
        {
            var scalars = request.Values
                .Where(x => x.QuestionMetadata == null)
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.Last(), StringComparer.OrdinalIgnoreCase);

            var files = request.Files.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);

            return new CandidateApplicationData
            {
                JobId = request.JobId,
                GdprConsent = new CandidateGdprConsent
                {
                    Given = ReadBoolValue(scalars, "gdprConsent")
                },
                Candidate = new CandidateDetails
                {
                    CandidateId = request.CandidateId,
                    FirstName = ReadRequiredString(scalars, "firstName"),
                    LastName = ReadRequiredString(scalars, "lastName"),
                    PreferredFirstName = ReadOptionalString(scalars, "preferredFirstName"),
                    PreferredLastName = ReadOptionalString(scalars, "preferredLastName"),
                    EmailAddress = ReadRequiredEmailAddress(scalars),
                    PhoneNumber = ReadOptionalString(scalars, "phoneNumber"),
                    PhoneTypeReference = ReadOptionalString(scalars, "phoneType"),
                    PhoneCodeReference = ReadOptionalString(scalars, "phoneCode"),
                    GenderTypeReference = ReadOptionalString(scalars, "gender"),
                    VeteranStatusReference = ReadOptionalString(scalars, "veteranStatus"),
                    EthnicityReference = ReadOptionalString(scalars, "ethnicity"),
                    ApplicantSource = ReadOptionalString(scalars, "applicantSource"),
                    Skills = ReadStringArray(request.Values, "skills"),
                    SocialLinks = ReadRepeatableArray(request.Values, "socialLinks", value => new CandidateSocialLink
                    {
                        Url = value.GetProperty("url").GetString() ?? string.Empty
                    }),
                    WorkExperience = ReadWorkExperience(request.Values),
                    EducationExperience = ReadEducationExperience(request.Values),
                    LanguageExperience = ReadLanguageExperience(request.Values),
                    Location = new CandidateLocation
                    {
                        AddressLine1 = ReadOptionalString(scalars, "addressLine1"),
                        City = ReadOptionalString(scalars, "city"),
                        CountryCode = ReadOptionalString(scalars, "country"),
                        PostCode = ReadOptionalString(scalars, "postCode"),
                        RegionCode = ReadOptionalString(scalars, "regionCode")
                    }
                },
                Attachments = ReadAttachments(files),
                ScreeningQuestionnaires = ReadQuestionnaireAnswers(request.Values)
            };
        }

        private static List<CandidateAttachment> ReadAttachments(Dictionary<string, ApplicationSubmissionFileDto> files)
        {
            var attachments = new List<CandidateAttachment>();

            if (files.TryGetValue("cvFile", out var cvFile))
            {
                attachments.Add(new CandidateAttachment
                {
                    FileName = cvFile.FileName,
                    FileContent = cvFile.Base64,
                    FileType = "Resume",
                    ContentType = cvFile.ContentType
                });
            }

            return attachments;
        }

        private static List<CandidateQuestionnaire> ReadQuestionnaireAnswers(IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            return values
                .Where(x => x.QuestionMetadata?.QuestionKey != null && x.QuestionMetadata.QuestionSetKey != null)
                .GroupBy(x => x.QuestionMetadata!.QuestionSetKey!, StringComparer.OrdinalIgnoreCase)
                .Select(group => new CandidateQuestionnaire
                {
                    QuestionnaireId = group.Key,
                    Answers = group
                        .Select(value => new QuestionAnswer
                        {
                            QuestionId = value.QuestionMetadata!.QuestionKey!,
                            Type = value.QuestionMetadata.QuestionType ?? "TEXT",
                            Order = value.QuestionMetadata.QuestionOrder
                                ?? value.QuestionMetadata.DisplayOrder?.ToString(CultureInfo.InvariantCulture)
                                ?? "0",
                            Answers = ToStringList(value.Value)
                        })
                        .Where(x => x.Answers.Count > 0)
                        .ToList()
                })
                .Where(x => x.Answers.Count > 0)
                .ToList();
        }

        private static List<CandidateWorkExperience> ReadWorkExperience(IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            return ReadRepeatableFromFlat(values, "workExperience", fields => new CandidateWorkExperience
            {
                JobTitle = fields.GetValueOrDefault("jobTitle") ?? string.Empty,
                Company = fields.GetValueOrDefault("company") ?? string.Empty,
                Location = fields.GetValueOrDefault("location"),
                FromDate = fields.GetValueOrDefault("from"),
                ToDate = fields.GetValueOrDefault("to"),
                Description = fields.GetValueOrDefault("description"),
                CurrentlyWorkHere = bool.TryParse(fields.GetValueOrDefault("current"), out var current) && current
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.JobTitle) || !string.IsNullOrWhiteSpace(x.Company))
            .ToList();
        }

        private static List<CandidateEducationExperience> ReadEducationExperience(IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            return ReadRepeatableFromFlat(values, "educationExperience", fields => new CandidateEducationExperience
            {
                SchoolName = fields.GetValueOrDefault("schoolName") ?? string.Empty,
                DegreeReference = fields.GetValueOrDefault("degree"),
                FieldOfStudyReference = fields.GetValueOrDefault("fieldOfStudy"),
                GradeAverage = fields.GetValueOrDefault("gradeAverage")
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.SchoolName))
            .ToList();
        }

        private static List<CandidateLanguageExperience> ReadLanguageExperience(IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            return ReadRepeatableFromFlat(values, "languageSkills", fields => new CandidateLanguageExperience
            {
                LanguageSpoken = fields.GetValueOrDefault("spoken") ?? string.Empty,
                LanguageAbility = fields.GetValueOrDefault("ability") ?? string.Empty,
                LanguageProficiency = fields.GetValueOrDefault("proficiency") ?? string.Empty,
                Fluent = bool.TryParse(fields.GetValueOrDefault("fluent"), out var fluent) && fluent
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.LanguageSpoken))
            .ToList();
        }

        private static List<T> ReadRepeatableArray<T>(IReadOnlyList<ApplicationSubmissionValueDto> values, string name, Func<JsonElement, T> map)
        {
            var structuredValue = values.LastOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

            if (structuredValue?.Value is JsonElement json && json.ValueKind == JsonValueKind.Array)
            {
                return json.EnumerateArray()
                    .Where(x => x.ValueKind == JsonValueKind.Object)
                    .Select(map)
                    .ToList();
            }

            return [];
        }

        private static List<T> ReadRepeatableFromFlat<T>(IReadOnlyList<ApplicationSubmissionValueDto> values, string sectionName, Func<Dictionary<string, string?>, T> map)
        {
            var structured = ReadRepeatableArray(values, sectionName, element =>
            {
                var dictionary = element.EnumerateObject()
                    .ToDictionary(x => x.Name, x => (string?)x.Value.ToString(), StringComparer.OrdinalIgnoreCase);
                return map(dictionary);
            });

            if (structured.Count > 0)
            {
                return structured;
            }

            var matcher = new System.Text.RegularExpressions.Regex($"^{sectionName}\\[(\\d+)\\]\\.(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            return values
                .Select(value => new { Value = value, Match = matcher.Match(value.Name) })
                .Where(x => x.Match.Success)
                .GroupBy(x => x.Match.Groups[1].Value)
                .OrderBy(x => int.Parse(x.Key, CultureInfo.InvariantCulture))
                .Select(group =>
                {
                    var fields = group.ToDictionary(
                        x => x.Match.Groups[2].Value,
                        x => ToSingleString(x.Value.Value),
                        StringComparer.OrdinalIgnoreCase);
                    return map(fields);
                })
                .ToList();
        }

        private static string ReadRequiredEmailAddress(IReadOnlyDictionary<string, ApplicationSubmissionValueDto> values)
        {
            var email = ReadRequiredString(values, "emailAddress");

            var validator = new BlockedEmailAddressAttribute();
            if (!validator.IsValid(email))
            {
                throw new InvalidOperationException("Please use a valid personal email address. Test or placeholder addresses are not accepted.");
            }

            return email;
        }

        private static string ReadRequiredString(IReadOnlyDictionary<string, ApplicationSubmissionValueDto> values, string name)
        {
            var value = ReadOptionalString(values, name);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"A value for '{name}' is required.");
            }

            return value;
        }

        private static string? ReadOptionalString(IReadOnlyDictionary<string, ApplicationSubmissionValueDto> values, string name)
        {
            return values.TryGetValue(name, out var value) ? ToSingleString(value.Value) : null;
        }

        private static bool? ReadBoolValue(IReadOnlyDictionary<string, ApplicationSubmissionValueDto> values, string name)
        {
            var value = ReadOptionalString(values, name);
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return bool.TryParse(value, out var parsed) ? parsed : null;
        }

        private static string[] ReadStringArray(IReadOnlyList<ApplicationSubmissionValueDto> values, string name)
        {
            var value = values.LastOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (value == null)
            {
                return [];
            }

            return ToStringList(value.Value)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToArray();
        }

        private static string? ToSingleString(object? value)
        {
            if (value == null)
            {
                return null;
            }

            if (value is string text)
            {
                return text;
            }

            if (value is JsonElement json)
            {
                return json.ValueKind switch
                {
                    JsonValueKind.Null => null,
                    JsonValueKind.String => json.GetString(),
                    JsonValueKind.True => bool.TrueString,
                    JsonValueKind.False => bool.FalseString,
                    JsonValueKind.Number => json.ToString(),
                    _ => json.ToString()
                };
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static List<string> ToStringList(object? value)
        {
            if (value == null)
            {
                return [];
            }

            if (value is JsonElement json)
            {
                return json.ValueKind switch
                {
                    JsonValueKind.Array => json.EnumerateArray()
                        .Select(x => x.ToString())
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .ToList(),
                    JsonValueKind.Null => [],
                    _ => [json.ToString()]
                };
            }

            if (value is IEnumerable<string> items)
            {
                return items.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
            }

            if (value is IEnumerable<object> objectItems)
            {
                return objectItems
                    .Select(x => Convert.ToString(x, CultureInfo.InvariantCulture))
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Cast<string>()
                    .ToList();
            }

            var single = Convert.ToString(value, CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(single) ? [] : [single];
        }
    }
}
