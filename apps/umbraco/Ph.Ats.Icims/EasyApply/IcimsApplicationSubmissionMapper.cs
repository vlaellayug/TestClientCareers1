using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Icims.Config;
using Ph.Ats.Icims.Models;
using Ph.Ats.Icims.Services;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.Icims.EasyApply
{
    /// <summary>
    /// Maps the generic <see cref="ApplicationSubmitRequest"/> into the iCIMS payloads
    /// that drive the four-step submission transaction. Same general shape as the
    /// SuccessFactors equivalent, but uses iCIMS' JSON wrap modes (raw / listNode / phone
    /// / link / boolean / number / constant) instead of OData wraps.
    /// </summary>
    public sealed class IcimsApplicationSubmissionMapper
    {
        /// <summary>
        /// iCIMS property names already populated by the strongly-typed person mapping path.
        /// Tenant-configured extras whose <see cref="IcimsExtraFieldDefinition.IcimsField"/>
        /// collides with one of these are routed to the strongly-typed slot instead of being
        /// written into the additional-properties dictionary, to avoid the JsonExtensionData
        /// path overriding the typed setter.
        /// </summary>
        private static readonly HashSet<string> ReservedPersonFields = new(StringComparer.OrdinalIgnoreCase)
        {
            "firstname", "middlename", "lastname", "email", "phones", "folder", "roles", "externalid"
        };

        private readonly IcimsEasyApplyConfig config;
        private readonly ILogger<IcimsApplicationSubmissionMapper> logger;

        public IcimsApplicationSubmissionMapper(
            IOptions<IcimsEasyApplyConfig> configOptions,
            ILogger<IcimsApplicationSubmissionMapper> logger)
        {
            this.config = configOptions?.Value ?? throw new ArgumentNullException(nameof(configOptions));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Build the iCIMS submission bundle. Throws <see cref="ApplicationSubmissionException"/>
        /// for caller-correctable errors (missing CV, missing required identity fields, invalid
        /// job id).
        /// </summary>
        public IcimsApplicationSubmission Map(ApplicationSubmitRequest request, IReadOnlyDictionary<string, string?>? jobAttributes = null)
        {
            ArgumentNullException.ThrowIfNull(request);

            var scalars = request.Values
                .Where(v => v.QuestionMetadata == null)
                .GroupBy(v => v.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);

            var files = request.Files.ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase);

            if (!files.TryGetValue("cvFile", out var cvFile) || cvFile is null)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    "A CV / resume file is required.",
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["cvFile"] = ["A CV / resume file is required."]
                    });
            }

            byte[] cvBytes;
            try
            {
                cvBytes = Convert.FromBase64String(cvFile.Base64);
            }
            catch (FormatException ex)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    "The CV file could not be decoded.",
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["cvFile"] = ["The CV file is not valid base64."]
                    },
                    innerException: ex);
            }

            if (cvBytes.LongLength > config.ResumeMaxBytes)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    $"The CV file exceeds the {config.ResumeMaxBytes / (1024 * 1024)} MB limit.",
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["cvFile"] = ["The CV file is too large."]
                    });
            }

            // Classic .doc (binary Word) is deliberately rejected — Happydance policy is
            // PDF / DOCX only. Keep this list aligned with the FileSettings emitted by
            // IcimsApplicationFormBuilder.BuildCvSection.
            var extension = Path.GetExtension(cvFile.FileName)?.ToLowerInvariant();
            if (extension is not (".pdf" or ".docx"))
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    "The CV file must be a PDF or DOCX.",
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["cvFile"] = ["The CV file must be a PDF or DOCX."]
                    });
            }

            var resume = new IcimsResumeFile
            {
                Bytes = cvBytes,
                FileName = cvFile.FileName,
                ContentType = cvFile.ContentType
            };

            var activeFieldIds = IcimsJobConditionEvaluator.ResolveActiveFieldIds(
                config.ExtraFields,
                jobAttributes ?? new Dictionary<string, string?>());

            var person = BuildPerson(scalars, activeFieldIds);
            var workflow = BuildWorkflow(request);

            return new IcimsApplicationSubmission
            {
                Person = person,
                Resume = resume,
                Workflow = workflow,
                ExistingCandidateLookupEmail = person.Email
            };
        }

        private IcimsPersonPayload BuildPerson(IReadOnlyDictionary<string, ApplicationSubmissionValueDto> scalars, HashSet<string> activeFieldIds)
        {
            // Folder is written by id only — `value` is read-only metadata returned by GETs and
            // gets rejected on writes for some iCIMS tenants. `roles` is omitted entirely; see
            // the note in IcimsPersonPayload for the schema-vs-DiDi.md discrepancy.
            var person = new IcimsPersonPayload
            {
                Folder = new IcimsListNodeRef
                {
                    Id = config.CandidateFolderId
                }
            };

            foreach (var (_, def) in config.ExtraFields.AllFields())
            {
                if (string.IsNullOrWhiteSpace(def.FieldId) || !activeFieldIds.Contains(def.FieldId))
                {
                    continue;
                }

                if (!IsPersonStage(def.Stage))
                {
                    continue;
                }

                ApplyPersonField(person, def, scalars);
            }

            if (string.IsNullOrWhiteSpace(person.FirstName)
                || string.IsNullOrWhiteSpace(person.LastName)
                || string.IsNullOrWhiteSpace(person.Email))
            {
                var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
                if (string.IsNullOrWhiteSpace(person.FirstName)) errors["firstName"] = ["First name is required."];
                if (string.IsNullOrWhiteSpace(person.LastName)) errors["lastName"] = ["Last name is required."];
                if (string.IsNullOrWhiteSpace(person.Email)) errors["email"] = ["Email is required."];

                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    "First name, last name and email are required.",
                    errors);
            }

            return person;
        }

        private void ApplyPersonField(IcimsPersonPayload person, IcimsExtraFieldDefinition def, IReadOnlyDictionary<string, ApplicationSubmissionValueDto> scalars)
        {
            string? rawValue;
            if (string.Equals(def.Wrap, IcimsExtraFieldDefinition.WrapConstant, StringComparison.OrdinalIgnoreCase))
            {
                rawValue = def.ConstantValue;
            }
            else
            {
                rawValue = ReadScalar(scalars, def.FieldId);
                if (string.IsNullOrEmpty(rawValue))
                {
                    return;
                }
            }

            // Reserved iCIMS person properties land on strongly-typed slots so the
            // JsonExtensionData bag never duplicates the JSON keys.
            if (string.Equals(def.IcimsField, "firstname", StringComparison.OrdinalIgnoreCase))
            {
                person.FirstName = rawValue;
                return;
            }
            if (string.Equals(def.IcimsField, "middlename", StringComparison.OrdinalIgnoreCase))
            {
                person.MiddleName = rawValue;
                return;
            }
            if (string.Equals(def.IcimsField, "lastname", StringComparison.OrdinalIgnoreCase))
            {
                person.LastName = rawValue;
                return;
            }
            if (string.Equals(def.IcimsField, "email", StringComparison.OrdinalIgnoreCase))
            {
                person.Email = rawValue;
                return;
            }
            if (string.Equals(def.IcimsField, "phones", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(rawValue))
                {
                    person.Phones = BuildPhones(rawValue);
                }
                return;
            }

            if (ReservedPersonFields.Contains(def.IcimsField))
            {
                logger.LogWarning(
                    "Skipping iCIMS extra field '{FieldId}' because '{IcimsField}' is reserved and isn't routed via the dynamic bag.",
                    def.FieldId, def.IcimsField);
                return;
            }

            var node = WrapValue(def, rawValue);
            if (node != null)
            {
                person.AdditionalProperties[def.IcimsField] = node;
            }
        }

        private static List<IcimsPhonePayload> BuildPhones(string rawValue) =>
        [
            new IcimsPhonePayload
            {
                PhoneType = new IcimsListNodeRef { Value = "Mobile" },
                PhoneNumber = rawValue,
                Primary = true
            }
        ];

        private IcimsWorkflowPayload BuildWorkflow(ApplicationSubmitRequest request)
        {
            if (!long.TryParse(request.JobId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var jobId))
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    "The job id is not valid for the iCIMS adapter.",
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["jobId"] = ["The job id is not a numeric iCIMS requisition id."]
                    });
            }

            return new IcimsWorkflowPayload
            {
                BaseProfile = jobId,
                AssociatedProfile = 0, // filled in by the adapter once the candidate id is resolved
                Status = new IcimsListNodeRef { Id = config.WorkflowStatusId },
                SourceChannel = config.SourceChannel,
                Source = config.Source,
                SourceName = config.SourceName
            };
        }

        private JsonNode? WrapValue(IcimsExtraFieldDefinition def, string? rawValue)
        {
            if (rawValue is null)
            {
                return null;
            }

            var wrap = def.Wrap ?? string.Empty;

            if (wrap.Equals(IcimsExtraFieldDefinition.WrapRaw, StringComparison.OrdinalIgnoreCase)
                || wrap.Equals(IcimsExtraFieldDefinition.WrapConstant, StringComparison.OrdinalIgnoreCase)
                || wrap.Equals(IcimsExtraFieldDefinition.WrapLink, StringComparison.OrdinalIgnoreCase))
            {
                return JsonValue.Create(rawValue);
            }

            if (wrap.Equals(IcimsExtraFieldDefinition.WrapBoolean, StringComparison.OrdinalIgnoreCase))
            {
                return JsonValue.Create(ParseBoolean(rawValue));
            }

            if (wrap.Equals(IcimsExtraFieldDefinition.WrapNumber, StringComparison.OrdinalIgnoreCase))
            {
                if (decimal.TryParse(rawValue, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                {
                    return JsonValue.Create(number);
                }
                logger.LogWarning("iCIMS Easy Apply field '{FieldId}' value '{Value}' could not be parsed as a number — dropping.", def.FieldId, rawValue);
                return null;
            }

            if (wrap.Equals(IcimsExtraFieldDefinition.WrapListNode, StringComparison.OrdinalIgnoreCase))
            {
                return new JsonObject { ["id"] = rawValue };
            }

            if (wrap.Equals(IcimsExtraFieldDefinition.WrapPhone, StringComparison.OrdinalIgnoreCase))
            {
                // Phones are mapped to person.Phones via ApplyPersonField; if a field hits
                // this path with WrapPhone but isn't mapped to phones, treat it as raw.
                return JsonValue.Create(rawValue);
            }

            logger.LogWarning("iCIMS Easy Apply field '{FieldId}' has unsupported Wrap '{Wrap}' — emitting as raw.", def.FieldId, def.Wrap);
            return JsonValue.Create(rawValue);
        }

        private static bool IsPersonStage(string stage) =>
            string.Equals(stage, IcimsExtraFieldDefinition.StagePerson, StringComparison.OrdinalIgnoreCase)
            || string.Equals(stage, IcimsExtraFieldDefinition.StageBoth, StringComparison.OrdinalIgnoreCase);

        private static string? ReadScalar(IReadOnlyDictionary<string, ApplicationSubmissionValueDto> scalars, string name)
        {
            if (!scalars.TryGetValue(name, out var dto))
            {
                return null;
            }

            return dto.Value switch
            {
                null => null,
                string s => s.Trim().Length == 0 ? null : s.Trim(),
                bool b => b ? "true" : "false",
                JsonElement je => je.ValueKind switch
                {
                    JsonValueKind.String => je.GetString(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    JsonValueKind.Number => je.GetRawText(),
                    _ => je.ToString()
                },
                _ => dto.Value.ToString()
            };
        }

        private static bool ParseBoolean(string raw) =>
            raw.Equals("true", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("1", StringComparison.OrdinalIgnoreCase);
    }
}
