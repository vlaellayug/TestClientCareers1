using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Ph.Ats.Ashby.Models;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.Ashby.EasyApply
{
    /// <summary>
    /// Maps the generic application submission contract into Ashby payloads.
    /// </summary>
    public sealed partial class AshbyApplicationSubmissionMapper
    {
        /// <summary>
        /// Maps a generic submission into the Ashby <c>applicationForm.submit</c> + <c>surveySubmission.create</c> payloads.
        /// </summary>
        public AshbyApplicationSubmission Map(ApplicationSubmitRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            // Partition values by survey membership. Survey fields carry QuestionSetKey = surveyDefinitionId.
            var applicationValues = new List<ApplicationSubmissionValueDto>();
            var surveyValuesBySurveyId = new Dictionary<string, List<ApplicationSubmissionValueDto>>(StringComparer.Ordinal);

            foreach (var value in request.Values)
            {
                var surveyId = value.QuestionMetadata?.QuestionSetKey;
                if (!string.IsNullOrEmpty(surveyId))
                {
                    if (!surveyValuesBySurveyId.TryGetValue(surveyId, out var list))
                    {
                        list = [];
                        surveyValuesBySurveyId[surveyId] = list;
                    }
                    list.Add(value);
                }
                else
                {
                    applicationValues.Add(value);
                }
            }

            var (applicationFormJson, fileParts) = BuildApplicationForm(request, applicationValues);

            var surveys = surveyValuesBySurveyId
                .Select(kvp => BuildSurveyPayload(kvp.Key, kvp.Value))
                .Where(p => p is not null)
                .ToList()!;

            return new AshbyApplicationSubmission(
                new AshbyApplicationFormPayload(request.JobId, applicationFormJson, fileParts),
                surveys!);
        }

        /// <summary>
        /// Diagnostic JSON used by the raw-payload endpoint. Excludes file bytes — too big.
        /// </summary>
        public string MapToDiagnosticJson(ApplicationSubmitRequest request)
        {
            var submission = Map(request);

            var partsArray = new JsonArray();
            foreach (var part in submission.ApplicationForm.FileParts)
            {
                partsArray.Add(new JsonObject
                {
                    ["partName"] = part.PartName,
                    ["fileName"] = part.FileName,
                    ["contentType"] = part.ContentType,
                    ["size"] = part.Bytes.Length
                });
            }

            var surveysArray = new JsonArray();
            foreach (var survey in submission.Surveys)
            {
                surveysArray.Add(new JsonObject
                {
                    ["surveyFormDefinitionId"] = survey.SurveyFormDefinitionId,
                    ["submittedValues"] = JsonNode.Parse(survey.SubmittedValuesJson)
                });
            }

            return new JsonObject
            {
                ["endpoint"] = "applicationForm.submit",
                ["jobPostingId"] = submission.ApplicationForm.JobPostingId,
                ["applicationForm"] = JsonNode.Parse(submission.ApplicationForm.ApplicationFormJson),
                ["fileParts"] = partsArray,
                ["surveys"] = surveysArray
            }.ToJsonString();
        }

        private (string Json, IReadOnlyList<AshbyFileUploadPart> FileParts) BuildApplicationForm(
            ApplicationSubmitRequest request,
            List<ApplicationSubmissionValueDto> values)
        {
            var fileParts = new List<AshbyFileUploadPart>();
            var fieldSubmissions = new JsonArray();

            // Group siblings of composite Location fields together.
            var locationGroups = values
                .Where(v => v.QuestionMetadata?.QuestionType == "Location")
                .GroupBy(v => v.QuestionMetadata?.QuestionKey ?? v.Name, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

            // Process repeatable EducationHistory entries by their group key.
            var educationGroups = values
                .Where(v => v.QuestionMetadata?.QuestionType == "EducationHistory" || EducationHistoryRowPattern.IsMatch(v.Name))
                .GroupBy(v => StripRepeatableSuffix(v.QuestionMetadata?.QuestionKey ?? v.Name), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

            var processedKeys = new HashSet<string>(StringComparer.Ordinal);

            foreach (var value in values)
            {
                var path = value.QuestionMetadata?.QuestionKey ?? value.Name;
                var type = value.QuestionMetadata?.QuestionType;

                if (string.IsNullOrEmpty(path)) continue;

                if (type == "Location")
                {
                    if (!processedKeys.Add(path)) continue;
                    if (locationGroups.TryGetValue(path, out var group))
                    {
                        var locationObject = BuildLocationObject(group);
                        if (locationObject is not null)
                        {
                            fieldSubmissions.Add(new JsonObject { ["path"] = path, ["value"] = locationObject });
                        }
                    }
                    continue;
                }

                if (type == "EducationHistory")
                {
                    if (!processedKeys.Add(path)) continue;
                    if (educationGroups.TryGetValue(path, out var group))
                    {
                        var array = BuildEducationHistoryArray(value, group);
                        if (array.Count > 0)
                        {
                            fieldSubmissions.Add(new JsonObject { ["path"] = path, ["value"] = array });
                        }
                    }
                    continue;
                }

                if (type == "File")
                {
                    var file = request.Files.FirstOrDefault(f => string.Equals(f.FieldId, value.FieldId, StringComparison.Ordinal));
                    if (file is null) continue;

                    var partName = $"f_{fileParts.Count + 1}";
                    fileParts.Add(new AshbyFileUploadPart(partName, file.FileName, file.ContentType, Convert.FromBase64String(file.Base64)));
                    fieldSubmissions.Add(new JsonObject { ["path"] = path, ["value"] = partName });
                    continue;
                }

                var encoded = EncodeValue(type, value.Value);
                if (encoded is null) continue;

                fieldSubmissions.Add(new JsonObject { ["path"] = path, ["value"] = encoded });
            }

            // Files supplied without a corresponding Value entry — the form definition required a file but the
            // mapper saw no Value-shaped reference. Emit a fieldSubmission for each file using its Name (= path).
            foreach (var file in request.Files)
            {
                if (fileParts.Any(p => p.FileName == file.FileName)) continue;

                var partName = $"f_{fileParts.Count + 1}";
                fileParts.Add(new AshbyFileUploadPart(partName, file.FileName, file.ContentType, Convert.FromBase64String(file.Base64)));
                fieldSubmissions.Add(new JsonObject { ["path"] = file.Name, ["value"] = partName });
            }

            var applicationForm = new JsonObject { ["fieldSubmissions"] = fieldSubmissions };

            var utm = BuildUtmObject(request.Meta);
            if (utm is not null) applicationForm["utmData"] = utm;

            if (request.Meta.TryGetValue("tagIds", out var tagIdsRaw) && !string.IsNullOrWhiteSpace(tagIdsRaw))
            {
                var tagIds = new JsonArray();
                foreach (var tagId in tagIdsRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    tagIds.Add(tagId);
                }
                if (tagIds.Count > 0) applicationForm["tagIds"] = tagIds;
            }

            return (applicationForm.ToJsonString(), fileParts);
        }

        private AshbySurveyPayload? BuildSurveyPayload(string surveyDefinitionId, IReadOnlyList<ApplicationSubmissionValueDto> values)
        {
            var submitted = new JsonObject();
            var any = false;

            foreach (var value in values)
            {
                var fieldId = value.Name ?? value.QuestionMetadata?.QuestionKey;
                var type = value.QuestionMetadata?.QuestionType;
                if (string.IsNullOrEmpty(fieldId)) continue;

                if (type == "File")
                {
                    // Surveys do not accept files.
                    continue;
                }

                var encoded = EncodeValue(type, value.Value);
                if (encoded is null) continue;

                submitted[fieldId] = encoded;
                any = true;
            }

            return any
                ? new AshbySurveyPayload(surveyDefinitionId, submitted.ToJsonString())
                : null;
        }

        private static JsonNode? EncodeValue(string? type, object? value)
        {
            switch (type)
            {
                case "Boolean":
                    {
                        var b = ToBool(value);
                        return b is null ? null : JsonValue.Create(b.Value);
                    }
                case "Number":
                    {
                        var n = ToLong(value);
                        return n is null ? null : JsonValue.Create(n.Value);
                    }
                case "Score":
                    {
                        var n = ToLong(value);
                        return n is null ? null : new JsonObject { ["score"] = n.Value };
                    }
                case "RichText":
                    {
                        var text = ToSingleString(value);
                        if (string.IsNullOrEmpty(text)) return null;
                        return new JsonObject { ["type"] = "PlainText", ["value"] = text };
                    }
                case "MultiValueSelect":
                    {
                        var list = ToStringList(value);
                        if (list.Count == 0) return null;
                        var arr = new JsonArray();
                        foreach (var item in list) arr.Add(item);
                        return arr;
                    }
                case "Date":
                case "ValueSelect":
                case "String":
                case "LongText":
                case "Email":
                case "Phone":
                case "SocialLink":
                default:
                    {
                        var text = ToSingleString(value);
                        return string.IsNullOrEmpty(text) ? null : JsonValue.Create(text);
                    }
            }
        }

        private static JsonObject? BuildLocationObject(IReadOnlyList<ApplicationSubmissionValueDto> group)
        {
            string? country = null, region = null, city = null;
            foreach (var v in group)
            {
                var subKey = v.Name?.Split('.').LastOrDefault()?.ToLowerInvariant();
                var text = ToSingleString(v.Value);
                switch (subKey)
                {
                    case "country": country = text; break;
                    case "region": region = text; break;
                    case "city": city = text; break;
                }
            }

            if (country is null && region is null && city is null) return null;
            var obj = new JsonObject();
            if (country is not null) obj["country"] = country;
            if (city is not null) obj["city"] = city;
            if (region is not null) obj["region"] = region;
            return obj;
        }

        private static readonly Regex EducationHistoryRowPattern = EducationRowRegex();

        private static string StripRepeatableSuffix(string name)
        {
            var match = EducationHistoryRowPattern.Match(name);
            return match.Success ? match.Groups["group"].Value : name;
        }

        private static JsonArray BuildEducationHistoryArray(ApplicationSubmissionValueDto sectionValue, IReadOnlyList<ApplicationSubmissionValueDto> group)
        {
            var rows = ReadRepeatableFromFlat(sectionValue, group, fields => new JsonObject
            {
                ["schoolName"] = fields.GetValueOrDefault("schoolName"),
                ["degree"] = fields.GetValueOrDefault("degree"),
                ["major"] = fields.GetValueOrDefault("major"),
                ["startDate"] = fields.GetValueOrDefault("startDate"),
                ["endDate"] = fields.GetValueOrDefault("endDate"),
                ["isCurrent"] = ToBool(fields.GetValueOrDefault("isCurrent")) ?? false
            });

            // Drop endDate when isCurrent.
            foreach (var row in rows)
            {
                if (row["isCurrent"]?.GetValue<bool>() == true)
                {
                    row.Remove("endDate");
                }
            }

            return new JsonArray(rows.Where(r => r["schoolName"] is not null).Cast<JsonNode?>().ToArray());
        }

        private static List<JsonObject> ReadRepeatableFromFlat(
            ApplicationSubmissionValueDto sectionValue,
            IReadOnlyList<ApplicationSubmissionValueDto> group,
            Func<Dictionary<string, string?>, JsonObject> map)
        {
            // 1. Structured value path: front-end may submit the whole repeatable as a single JSON array.
            if (sectionValue.Value is JsonElement json && json.ValueKind == JsonValueKind.Array)
            {
                return json.EnumerateArray()
                    .Where(element => element.ValueKind == JsonValueKind.Object)
                    .Select(element => element.EnumerateObject()
                        .ToDictionary(p => p.Name, p => (string?)p.Value.ToString(), StringComparer.OrdinalIgnoreCase))
                    .Select(map)
                    .ToList();
            }

            // 2. Flat path: name pattern "<group>[index].<field>" — read the matching siblings.
            return group
                .Select(v => new { Value = v, Match = EducationHistoryRowPattern.Match(v.Name) })
                .Where(x => x.Match.Success)
                .GroupBy(x => x.Match.Groups["index"].Value)
                .OrderBy(g => int.Parse(g.Key, CultureInfo.InvariantCulture))
                .Select(g =>
                {
                    var fields = g.ToDictionary(
                        item => item.Match.Groups["field"].Value,
                        item => ToSingleString(item.Value.Value),
                        StringComparer.OrdinalIgnoreCase);
                    return map(fields);
                })
                .ToList();
        }

        private static JsonObject? BuildUtmObject(IReadOnlyDictionary<string, string?> meta)
        {
            var obj = new JsonObject();
            foreach (var kvp in meta)
            {
                if (!kvp.Key.StartsWith("utm_", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.IsNullOrWhiteSpace(kvp.Value)) continue;
                obj[kvp.Key] = kvp.Value;
            }
            return obj.Count > 0 ? obj : null;
        }

        private static string? ToSingleString(object? value)
        {
            if (value is null) return null;
            if (value is string text) return text;

            if (value is JsonElement json)
            {
                return json.ValueKind switch
                {
                    JsonValueKind.Null or JsonValueKind.Undefined => null,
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
            if (value is null) return [];

            if (value is JsonElement json)
            {
                return json.ValueKind switch
                {
                    JsonValueKind.Array => json.EnumerateArray()
                        .Select(item => item.ValueKind == JsonValueKind.String ? item.GetString() ?? string.Empty : item.ToString())
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .ToList(),
                    JsonValueKind.Null or JsonValueKind.Undefined => [],
                    _ => [json.ToString()]
                };
            }

            if (value is IEnumerable<string> items)
            {
                return items.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            }

            var single = ToSingleString(value);
            return string.IsNullOrWhiteSpace(single) ? [] : [single];
        }

        private static bool? ToBool(object? value)
        {
            var s = ToSingleString(value);
            if (string.IsNullOrWhiteSpace(s)) return null;
            return bool.TryParse(s, out var parsed) ? parsed : null;
        }

        private static long? ToLong(object? value)
        {
            var s = ToSingleString(value);
            if (string.IsNullOrWhiteSpace(s)) return null;
            return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
        }

        [GeneratedRegex(@"^(?<group>.+)\[(?<index>\d+)\]\.(?<field>.+)$", RegexOptions.Compiled)]
        private static partial Regex EducationRowRegex();
    }
}
