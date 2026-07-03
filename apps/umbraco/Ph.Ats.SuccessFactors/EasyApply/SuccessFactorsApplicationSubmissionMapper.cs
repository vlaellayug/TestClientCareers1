using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.Models;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.SuccessFactors.EasyApply
{
    /// <summary>
    /// Maps the generic application submission contract into SuccessFactors request models.
    /// </summary>
    public sealed class SuccessFactorsApplicationSubmissionMapper
    {
        /// <summary>
        /// SAP fields already populated by the strongly-typed mapping path. Tenant-configured
        /// extras whose <c>SapField</c> collides with one of these are dropped (with a logged
        /// warning) so we never produce duplicate JSON keys.
        /// </summary>
        private static readonly HashSet<string> ReservedSapFields = new(StringComparer.OrdinalIgnoreCase)
        {
            "firstName", "lastName", "contactEmail", "primaryEmail", "cellPhone",
            "address", "city", "zip", "state", "country", "countryCode",
            "salutation", "candidateSource", "formerEmployee", "gender",
            "ethnicity", "veteranStatus", "disabilityStatus",
            "conviction_response", "conviction_details",
            "education", "outsideWorkExperience",
            "resume", "coverLetter",
            "jobApplicationQuestionResponse",
            "agreeToPrivacyStatement"
        };

        private readonly SuccessFactorsExtraFieldsConfig extras;
        private readonly ILogger<SuccessFactorsApplicationSubmissionMapper> logger;

        public SuccessFactorsApplicationSubmissionMapper(
            IOptions<SuccessFactorsExtraFieldsConfig> extrasOptions,
            ILogger<SuccessFactorsApplicationSubmissionMapper> logger)
        {
            this.extras = extrasOptions?.Value ?? new SuccessFactorsExtraFieldsConfig();
            this.logger = logger;
        }

        /// <summary>
        /// Maps the generic submission into the legacy SuccessFactors request model used by the existing application service.
        /// </summary>
        public JobApplicationRequest Map(ApplicationSubmitRequest request)
        {
            var scalars = request.Values
                .Where(x => x.QuestionMetadata == null)
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.Last(), StringComparer.OrdinalIgnoreCase);

            var files = request.Files.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
            files.TryGetValue("cvFile", out var cvFile);
            files.TryGetValue("coverLetterFile", out var coverLetterFile);

            var jobApplicationRequest = new JobApplicationRequest
            {
                CandidateId = request.CandidateId,
                JobReqId = request.JobId,
                CountryCode = ReadRequiredString(scalars, "country"),
                Salutation = ReadOptionalString(scalars, "salutation"),
                FirstName = ReadRequiredString(scalars, "firstName"),
                LastName = ReadRequiredString(scalars, "lastName"),
                ContactEmail = ReadRequiredString(scalars, "emailAddress"),
                CellPhone = ReadOptionalString(scalars, "phoneNumber"),
                Address = ReadOptionalString(scalars, "addressLine1"),
                City = ReadOptionalString(scalars, "city"),
                Zip = ReadOptionalString(scalars, "postCode"),
                State = ReadOptionalString(scalars, "regionCode"),
                CandidateSource = ReadOptionalString(scalars, "candidateSource"),
                Gender = ReadOptionalString(scalars, "gender"),
                Ethnicity = ReadOptionalString(scalars, "ethnicity"),
                VeteranStatus = ReadOptionalString(scalars, "veteranStatus"),
                DisabilityStatus = ReadOptionalString(scalars, "disabilityStatus"),
                FormerEmployee = ReadOptionalBool(scalars, "formerEmployee"),
                ConvictionResponse = ReadOptionalString(scalars, "convictionResponse"),
                ConvictionDetails = ReadOptionalString(scalars, "convictionDetails"),
                JobApplicationQuestionResponse = ReadScreeningAnswers(request.Values),
                Education = ReadEducationExperience(request.Values),
                WorkExperience = ReadWorkExperience(request.Values),
                ResumeContent = cvFile?.Base64,
                ResumeFileName = cvFile?.FileName,
                ResumeMimeType = cvFile?.ContentType,
                CoverLetterContent = coverLetterFile?.Base64,
                CoverLetterFileName = coverLetterFile?.FileName,
                CoverLetterMimeType = coverLetterFile?.ContentType
            };

            PopulateExtraFields(jobApplicationRequest, scalars);

            return jobApplicationRequest;
        }

        /// <summary>
        /// Walks the configured extra fields and copies submitted values into the per-stage
        /// extras dictionaries on <see cref="JobApplicationRequest"/>. Constants emit regardless
        /// of whether the front-end submitted a value.
        /// </summary>
        private void PopulateExtraFields(JobApplicationRequest target, IReadOnlyDictionary<string, ApplicationSubmissionValueDto> scalars)
        {
            if (extras.Sections.Count == 0)
            {
                return;
            }

            foreach (var (_, def) in extras.AllFields())
            {
                if (string.IsNullOrWhiteSpace(def.FieldId) || string.IsNullOrWhiteSpace(def.SapField))
                {
                    continue;
                }

                if (ReservedSapFields.Contains(def.SapField))
                {
                    logger?.LogWarning(
                        "Skipping extra field '{FieldId}' because SAP property '{SapField}' is already populated by the strongly-typed mapper.",
                        def.FieldId, def.SapField);
                    continue;
                }

                string? rawValue;
                if (string.Equals(def.Wrap, SuccessFactorsExtraFieldDefinition.WrapConstant, StringComparison.OrdinalIgnoreCase))
                {
                    rawValue = def.ConstantValue;
                }
                else
                {
                    rawValue = ReadOptionalString(scalars, def.FieldId);
                    if (string.IsNullOrEmpty(rawValue))
                    {
                        continue;
                    }
                }

                var value = new ExtraFieldValue
                {
                    SapField = def.SapField,
                    Wrap = def.Wrap,
                    NavEntityName = def.NavEntityName,
                    RawValue = rawValue
                };

                if (string.Equals(def.Stage, SuccessFactorsExtraFieldDefinition.StageCandidate, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(def.Stage, SuccessFactorsExtraFieldDefinition.StageBoth, StringComparison.OrdinalIgnoreCase))
                {
                    target.CandidateExtraFields[def.SapField] = value;
                }

                if (string.Equals(def.Stage, SuccessFactorsExtraFieldDefinition.StageJobApplication, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(def.Stage, SuccessFactorsExtraFieldDefinition.StageBoth, StringComparison.OrdinalIgnoreCase))
                {
                    target.JobApplicationExtraFields[def.SapField] = value;
                }
            }
        }

        private static List<FeQuestion>? ReadScreeningAnswers(IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            var questions = values
                .Where(x => x.QuestionMetadata?.QuestionKey != null)
                .Select(x => new FeQuestion
                {
                    Order = x.QuestionMetadata!.QuestionOrder
                        ?? x.QuestionMetadata.DisplayOrder?.ToString(CultureInfo.InvariantCulture)
                        ?? x.QuestionMetadata.QuestionKey,
                    Answer = ToStringList(x.Value).FirstOrDefault()
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.Order) && !string.IsNullOrWhiteSpace(x.Answer))
                .ToList();

            return questions.Count > 0 ? questions : null;
        }

        private static List<FeEducation>? ReadEducationExperience(IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            var items = ReadRepeatableFromFlat(values, "educationExperience", fields => new FeEducation
            {
                SchoolName = fields.GetValueOrDefault("schoolName"),
                Degree = fields.GetValueOrDefault("degree"),
                Major = fields.GetValueOrDefault("major"),
                From = ParseDate(fields.GetValueOrDefault("from")),
                To = ParseDate(fields.GetValueOrDefault("to"))
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.SchoolName))
            .ToList();

            return items.Count > 0 ? items : null;
        }

        private static List<FeWork>? ReadWorkExperience(IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            var items = ReadRepeatableFromFlat(values, "workExperience", fields =>
            {
                var current = bool.TryParse(fields.GetValueOrDefault("current"), out var parsed) && parsed;
                return new FeWork
                {
                    JobTitle = fields.GetValueOrDefault("jobTitle") ?? fields.GetValueOrDefault("title"),
                    Company = fields.GetValueOrDefault("company"),
                    From = ParseDate(fields.GetValueOrDefault("from") ?? fields.GetValueOrDefault("startDate")),
                    To = current ? null : ParseDate(fields.GetValueOrDefault("to") ?? fields.GetValueOrDefault("endDate")),
                    Current = current
                };
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.JobTitle) || !string.IsNullOrWhiteSpace(x.Company))
            .ToList();

            return items.Count > 0 ? items : null;
        }

        private static List<T> ReadRepeatableFromFlat<T>(IReadOnlyList<ApplicationSubmissionValueDto> values, string sectionName, Func<Dictionary<string, string?>, T> map)
        {
            var structuredValue = values.LastOrDefault(x => x.Name.Equals(sectionName, StringComparison.OrdinalIgnoreCase));
            if (structuredValue?.Value is JsonElement json && json.ValueKind == JsonValueKind.Array)
            {
                return json.EnumerateArray()
                    .Where(x => x.ValueKind == JsonValueKind.Object)
                    .Select(x => x.EnumerateObject().ToDictionary(y => y.Name, y => (string?)y.Value.ToString(), StringComparer.OrdinalIgnoreCase))
                    .Select(map)
                    .ToList();
            }

            var matcher = new Regex($"^{sectionName}\\[(\\d+)\\]\\.(.+)$", RegexOptions.IgnoreCase);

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

        private static DateTime? ParseDate(string? value)
        {
            return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed)
                ? parsed
                : null;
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

        private static bool? ReadOptionalBool(IReadOnlyDictionary<string, ApplicationSubmissionValueDto> values, string name)
        {
            return bool.TryParse(ReadOptionalString(values, name), out var parsed) ? parsed : null;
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
                if (json.ValueKind == JsonValueKind.Array)
                {
                    return json.EnumerateArray()
                        .Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() : x.ToString())
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Select(x => x!)
                        .ToList();
                }

                var singleJson = ToSingleString(json);
                return string.IsNullOrWhiteSpace(singleJson) ? [] : [singleJson];
            }

            if (value is IEnumerable<string> strings)
            {
                return strings.Where(x => !string.IsNullOrWhiteSpace(x)).ToList()!;
            }

            var single = ToSingleString(value);
            return string.IsNullOrWhiteSpace(single) ? [] : [single];
        }
    }
}
