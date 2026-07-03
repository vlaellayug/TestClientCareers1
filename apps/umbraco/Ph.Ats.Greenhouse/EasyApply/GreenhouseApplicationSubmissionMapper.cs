using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.Greenhouse.EasyApply
{
    /// <summary>
    /// Maps the generic application submission contract into Greenhouse payloads.
    /// </summary>
    public sealed class GreenhouseApplicationSubmissionMapper
    {
        /// <summary>
        /// Maps a generic submission into the JSON payload expected by the Greenhouse Job Board API.
        /// </summary>
        public string Map(ApplicationSubmitRequest request)
        {
            var scalars = request.Values
                .Where(x => x.QuestionMetadata == null || string.IsNullOrWhiteSpace(x.QuestionMetadata.QuestionKey))
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.Last(), StringComparer.OrdinalIgnoreCase);

            var files = request.Files.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
            var payload = new JsonObject
            {
                ["id"] = request.JobId
            };

            MapScalar(payload, scalars, "firstName", "first_name");
            MapScalar(payload, scalars, "lastName", "last_name");
            MapScalar(payload, scalars, "emailAddress", "email");
            MapScalar(payload, scalars, "phoneNumber", "phone");
            MapScalar(payload, scalars, "applicantSource", "mapped_url_token");

            AddFiles(payload, files);
            AddEmployments(payload, request.Values);
            AddEducations(payload, request.Values);
            AddDynamicQuestions(payload, request.Values);
            AddConsent(payload, scalars);

            return payload.ToJsonString();
        }

        /// <summary>
        /// Adds the CV and cover letter files to the JSON payload.
        /// This method is responsible for mapping specific file types (CV and cover letter)
        /// to their corresponding keys within the <see cref="JsonObject"/> payload,
        /// using predefined keys for each file type.
        /// </summary>
        /// <param name="payload">The <see cref="JsonObject"/> to which the files will be added.</param>
        /// <param name="files">A read-only dictionary containing the files to be processed.
        /// The keys are the internal identifiers for the files, and the values are the
        /// <see cref="ApplicationSubmissionFileDto"/> objects representing the files.</param>
        private static void AddFiles(JsonObject payload, IReadOnlyDictionary<string, ApplicationSubmissionFileDto> files)
        {
            // Add the CV file to the payload.
            // The 'cvFile' key is used internally by the system, and 'resume' is the expected key for the file data.
            AddFile(payload, files, "cvFile", "resume");

            // Add the cover letter file to the payload.
            // The 'coverLetterFile' key is used internally by the system, and 'cover_letter' is the expected key for the file data.
            AddFile(payload, files, "coverLetterFile", "cover_letter");
        }

        /// <summary>
        /// Adds a file to the JSON payload if it exists in the provided dictionary.
        /// This method is used to selectively include files in the submission payload based on a key.
        /// </summary>
        /// <param name="payload">The JsonObject representing the submission payload to which the file will be added.</param>
        /// <param name="files">A read-only dictionary mapping file keys to their corresponding DTOs.</param>
        /// <param name="fileKey">The key used to look up the file in the 'files' dictionary.</param>
        /// <param name="payloadKey">The key under which the file should be added to the 'payload' JsonObject.</param>
        private static void AddFile(JsonObject payload, IReadOnlyDictionary<string, ApplicationSubmissionFileDto> files, string fileKey, string payloadKey)
        {
            // Attempt to retrieve the file from the dictionary using the provided fileKey.
            // This ensures that we only try to add a file if it's actually present.
            if (files.TryGetValue(fileKey, out var file))
            {
                // If the file is found, add it to the payload using the specified payloadKey.
                AddFilePayload(payload, payloadKey, file);
            }
        }

        /// <summary>
        /// Adds file-related payload data to a JsonObject.
        /// This method is used to serialize file information into a structured JSON format,
        /// typically for submission to an external system or API. It appends the file's
        /// base64 encoded content, filename, and MIME type, prefixed with a given key.
        /// </summary>
        /// <param name="payload">The JsonObject to which the file payload data will be added.</param>
        /// <param name="payloadKey">The base key to use for the file payload entries (e.g., "resume"). This will be used to construct keys like "resume_content", "resume_content_filename", etc.</param>
        /// <param name="file">The ApplicationSubmissionFileDto object containing the file's data and metadata.</param>
        private static void AddFilePayload(JsonObject payload, string payloadKey, ApplicationSubmissionFileDto file)
        {
            // Store the base64 encoded content of the file. This is the actual binary data of the file, represented as a string.
            payload[$"{payloadKey}_content"] = file.Base64;

            // Store the original filename of the uploaded file. This is important for identifying the file when it's processed or displayed.
            payload[$"{payloadKey}_content_filename"] = file.FileName;

            // Store the MIME type of the file. This indicates the type of the file (e.g., "application/pdf", "image/jpeg"),
            payload[$"{payloadKey}_content_mimetype"] = file.ContentType;
        }

        private static void AddEmployments(JsonObject payload, IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            var employments = ReadRepeatableFromFlat(values, "workExperience", fields => new JsonObject
            {
                ["company_name"] = fields.GetValueOrDefault("company"),
                ["title"] = fields.GetValueOrDefault("title"),
                ["current"] = ParseBool(fields.GetValueOrDefault("current")),
                ["start_date"] = DateToApiObject(fields.GetValueOrDefault("startDate")),
                ["endDateInput"] = fields.GetValueOrDefault("endDate")
            });

            foreach (var employment in employments.ToList())
            {
                var current = employment["current"]?.GetValue<bool>() == true;
                if (!current)
                {
                    employment["end_date"] = DateToApiObject(employment["endDateInput"]?.GetValue<string>());
                }

                employment.Remove("endDateInput");

                if (employment["company_name"] is null && employment["title"] is null)
                {
                    employments.Remove(employment);
                }
            }

            if (employments.Count > 0)
            {
                payload["employments"] = new JsonArray(employments.ToArray<JsonNode?>());
            }
        }

        private static void AddEducations(JsonObject payload, IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            var educations = ReadRepeatableFromFlat(values, "educationExperience", fields => new JsonObject
            {
                ["school_name_id"] = ParseLong(fields.GetValueOrDefault("schoolNameId")),
                ["degree_id"] = ParseLong(fields.GetValueOrDefault("degreeId")),
                ["discipline_id"] = ParseLong(fields.GetValueOrDefault("disciplineId")),
                ["start_date"] = DateToApiObject(fields.GetValueOrDefault("startDate")),
                ["end_date"] = DateToApiObject(fields.GetValueOrDefault("endDate"))
            });

            educations = educations
                .Where(item => item["school_name_id"] is not null)
                .ToList();

            if (educations.Count > 0)
            {
                payload["educations"] = new JsonArray(educations.ToArray<JsonNode?>());
            }
        }

        private static void AddDynamicQuestions(JsonObject payload, IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            var demographicAnswers = new JsonArray();

            foreach (var value in values.Where(x => x.QuestionMetadata?.QuestionKey != null))
            {
                var questionKey = value.QuestionMetadata!.QuestionKey!;
                var questionSetKey = value.QuestionMetadata.QuestionSetKey;
                var answers = ToStringList(value.Value);

                if (answers.Count == 0)
                {
                    continue;
                }

                if (questionSetKey != null && long.TryParse(questionSetKey, out var demographicQuestionId))
                {
                    demographicAnswers.Add(new JsonObject
                    {
                        ["question_id"] = demographicQuestionId,
                        ["answer_options"] = new JsonArray(answers
                            .Select(answer => (JsonNode?)new JsonObject
                            {
                                ["answer_option_id"] = ParseLong(answer)
                            })
                            .ToArray())
                    });

                    continue;
                }

                payload[questionKey.Replace("[]", string.Empty, StringComparison.Ordinal)] = answers.Count == 1
                    ? JsonValue.Create<object?>(answers[0])
                    : new JsonArray(answers.Select(answer => (JsonNode?)JsonValue.Create(answer)).ToArray());
            }

            if (demographicAnswers.Count > 0)
            {
                payload["demographic_answers"] = demographicAnswers;
            }
        }

        private static void AddConsent(JsonObject payload, IReadOnlyDictionary<string, ApplicationSubmissionValueDto> scalars)
        {
            if (!TryGetBool(scalars, "gdprConsent"))
            {
                return;
            }

            payload["data_compliance"] = new JsonObject
            {
                ["gdpr_consent_given"] = true,
                ["gdpr_processing_consent_given"] = true,
                ["gdpr_retention_consent_given"] = true,
                ["gdpr_demographic_data_consent_given"] = true
            };
        }

        /// <summary>
        /// Maps a scalar value from the source dictionary to the target JSON object.
        /// This method is used for simple string-like values.
        /// </summary>
        /// <param name="payload">The JSON object to which the mapped value will be added.</param>
        /// <param name="scalars">A read-only dictionary containing the source scalar values, keyed by their names.</param>
        /// <param name="sourceName">The key of the scalar value in the <paramref name="scalars"/> dictionary.</param>
        /// <param name="targetName">The key under which the mapped value will be stored in the <paramref name="payload"/> JSON object.</param>
        private static void MapScalar(JsonObject payload, Dictionary<string, ApplicationSubmissionValueDto> scalars, string sourceName, string targetName)
        {
            // Attempt to retrieve the scalar value using its source name.
            if (scalars.TryGetValue(sourceName, out var value))
            {
                // Convert the scalar value to a single string representation.
                // This handles potential complex types by attempting to get a string output.
                var text = ToSingleString(value.Value);

                // Only add the value to the payload if the resulting string is not null or empty.
                // This prevents adding empty fields to the JSON output.
                if (!string.IsNullOrWhiteSpace(text))
                {
                    payload[targetName] = text;
                }
            }
        }

        private static List<JsonObject> ReadRepeatableFromFlat(IReadOnlyList<ApplicationSubmissionValueDto> values, string sectionName, Func<Dictionary<string, string?>, JsonObject> map)
        {
            var structuredValue = values.LastOrDefault(x => x.Name.Equals(sectionName, StringComparison.OrdinalIgnoreCase));
            if (structuredValue?.Value is JsonElement json && json.ValueKind == JsonValueKind.Array)
            {
                return json.EnumerateArray()
                    .Where(element => element.ValueKind == JsonValueKind.Object)
                    .Select(element => element.EnumerateObject()
                        .ToDictionary(property => property.Name, property => (string?)property.Value.ToString(), StringComparer.OrdinalIgnoreCase))
                    .Select(map)
                    .ToList();
            }

            var matcher = new System.Text.RegularExpressions.Regex($"^{sectionName}\\[(\\d+)\\]\\.(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            return values
                .Select(value => new { Value = value, Match = matcher.Match(value.Name) })
                .Where(x => x.Match.Success)
                .GroupBy(x => x.Match.Groups[1].Value)
                .OrderBy(group => int.Parse(group.Key, CultureInfo.InvariantCulture))
                .Select(group =>
                {
                    var fields = group.ToDictionary(
                        item => item.Match.Groups[2].Value,
                        item => ToSingleString(item.Value.Value),
                        StringComparer.OrdinalIgnoreCase);

                    return map(fields);
                })
                .Where(item => item.Count > 0)
                .ToList();
        }

        private static JsonObject? DateToApiObject(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var parts = value.Split('-', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
            {
                return null;
            }

            return new JsonObject
            {
                ["year"] = parts[0],
                ["month"] = int.Parse(parts[1], CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)
            };
        }

        private static long? ParseLong(string? value)
        {
            return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
        }

        private static bool ParseBool(string? value)
        {
            return bool.TryParse(value, out var parsed) && parsed;
        }

        private static bool TryGetBool(IReadOnlyDictionary<string, ApplicationSubmissionValueDto> scalars, string name)
        {
            return scalars.TryGetValue(name, out var value) && ParseBool(ToSingleString(value.Value));
        }

        private static string? ToSingleString(object? value)
        {
            if (value is null)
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
                    _ => json.ToString()
                };
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static List<string> ToStringList(object? value)
        {
            if (value is null)
            {
                return [];
            }

            if (value is JsonElement json)
            {
                return json.ValueKind switch
                {
                    JsonValueKind.Array => json.EnumerateArray()
                        .Select(item => item.ToString())
                        .Where(item => !string.IsNullOrWhiteSpace(item))
                        .ToList(),
                    JsonValueKind.Null => [],
                    _ => [json.ToString()]
                };
            }

            if (value is IEnumerable<string> items)
            {
                return items.Where(item => !string.IsNullOrWhiteSpace(item)).ToList();
            }

            var single = ToSingleString(value);
            return string.IsNullOrWhiteSpace(single) ? [] : [single];
        }
    }
}
