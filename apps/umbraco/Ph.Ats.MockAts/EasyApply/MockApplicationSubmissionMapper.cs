using System.Text.Json;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.MockAts.EasyApply
{
    /// <summary>
    /// Diagnostic mapper for the Mock ATS adapter. The mock has no downstream payload to translate to,
    /// so this just normalises the generic submission into a small "what would have been sent" JSON shape
    /// returned by <c>GenerateRawPayloadAsync</c>.
    /// </summary>
    public sealed class MockApplicationSubmissionMapper
    {
        private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

        public static string ToRawJson(ApplicationSubmitRequest request)
        {
            var values = request.Values
                .Select(v => new
                {
                    fieldId = v.FieldId,
                    name = v.Name,
                    value = v.Value,
                    questionMetadata = v.QuestionMetadata
                })
                .ToList();

            var files = request.Files
                .Select(f => new
                {
                    fieldId = f.FieldId,
                    name = f.Name,
                    fileName = f.FileName,
                    contentType = f.ContentType,
                    bytes = TryGetBase64Length(f.Base64)
                })
                .ToList();

            var payload = new
            {
                provider = "Mock",
                jobId = request.JobId,
                jobReference = request.JobReference,
                candidateId = request.CandidateId,
                submissionId = request.SubmissionId,
                values,
                files,
                meta = request.Meta
            };

            return JsonSerializer.Serialize(payload, SerializerOptions);
        }

        private static int TryGetBase64Length(string base64)
        {
            if (string.IsNullOrEmpty(base64))
            {
                return 0;
            }

            try
            {
                return Convert.FromBase64String(base64).Length;
            }
            catch (FormatException)
            {
                return 0;
            }
        }
    }
}
