using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Ph.Ats.Icims.Config;
using Ph.Ats.Icims.EasyApply;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.Icims.Tests.Applications
{
    /// <summary>
    /// Shared builders for iCIMS Easy Apply tests. Mirrors the SuccessFactors
    /// <c>SubmissionMapperTestFactory</c> — produces a mapper / config wired up with sensible
    /// defaults so each test can override just the bit it cares about.
    /// </summary>
    internal static class IcimsTestData
    {
        /// <summary>
        /// Tiny but valid base64-encoded "PDF" payload. The mapper only checks the file extension
        /// and decodes the base64 — it doesn't validate the byte content, so this is enough to get
        /// past the CV validation gate.
        /// </summary>
        public const string SampleCvBase64 = "JVBERi0xLjQK"; // "%PDF-1.4\n"

        public static IcimsEasyApplyConfig BuildConfig(Action<IcimsEasyApplyConfig>? customise = null)
        {
            var config = new IcimsEasyApplyConfig
            {
                CandidateFolderId = "D32007",
                CandidateFolderValue = "Cand:Active",
                WorkflowStatusId = "C2010",
                SourceChannel = "Applied",
                Source = "DiDi Career Website",
                SourceName = "DiDi Career Website",
                ResumeMaxBytes = 10 * 1024 * 1024,
                ExtraFields = new IcimsExtraFieldsConfig
                {
                    Sections = new List<IcimsSectionDefinition>
                    {
                        new()
                        {
                            Section = "candidate",
                            Fields = new List<IcimsExtraFieldDefinition>
                            {
                                new() { FieldId = "firstName", IcimsField = "firstname", Stage = "person", ControlType = "text", Required = true, Wrap = "raw" },
                                new() { FieldId = "lastName", IcimsField = "lastname", Stage = "person", ControlType = "text", Required = true, Wrap = "raw" },
                                new() { FieldId = "email", IcimsField = "email", Stage = "person", ControlType = "email", Required = true, Wrap = "raw" },
                                new() { FieldId = "phone", IcimsField = "phones", Stage = "person", ControlType = "tel", Required = true, Wrap = "phone" }
                            }
                        }
                    }
                }
            };

            customise?.Invoke(config);
            return config;
        }

        public static IcimsApplicationSubmissionMapper BuildMapper(IcimsEasyApplyConfig? config = null)
        {
            return new IcimsApplicationSubmissionMapper(
                Options.Create(config ?? BuildConfig()),
                NullLogger<IcimsApplicationSubmissionMapper>.Instance);
        }

        /// <summary>
        /// Builds a minimum-valid <see cref="ApplicationSubmitRequest"/> — strongly-typed identity
        /// fields plus a placeholder CV — that the mapper will accept. Callers add extra values via
        /// <paramref name="extraValues"/>.
        /// </summary>
        public static ApplicationSubmitRequest BuildRequest(
            string jobId = "9994",
            IEnumerable<ApplicationSubmissionValueDto>? extraValues = null,
            string cvFileName = "candidate.pdf",
            string cvContentType = "application/pdf",
            string cvBase64 = SampleCvBase64)
        {
            var values = new List<ApplicationSubmissionValueDto>
            {
                new() { FieldId = "firstName", Name = "firstName", Value = "Jane" },
                new() { FieldId = "lastName", Name = "lastName", Value = "Doe" },
                new() { FieldId = "email", Name = "email", Value = "jane.doe@example.com" },
                new() { FieldId = "phone", Name = "phone", Value = "+447700900123" }
            };

            if (extraValues is not null)
            {
                values.AddRange(extraValues);
            }

            return new ApplicationSubmitRequest
            {
                FormId = $"icims-{jobId}",
                JobId = jobId,
                Values = values,
                Files =
                [
                    new ApplicationSubmissionFileDto
                    {
                        FieldId = "cvFile",
                        Name = "cvFile",
                        FileName = cvFileName,
                        ContentType = cvContentType,
                        Base64 = cvBase64
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Test-only ergonomic helpers for adding fields and sections without typing the
    /// full Sections-list ceremony every time. Mirrors the old flat <c>Fields.Add</c>
    /// pattern by appending to a synthetic "extras" section.
    /// </summary>
    internal static class IcimsExtraFieldsConfigTestExtensions
    {
        private const string ExtrasSection = "extras";

        /// <summary>
        /// Appends a field to a synthetic "extras" section. Use this when the test
        /// doesn't care which section the field lives in (most submission-mapper tests).
        /// </summary>
        public static IcimsExtraFieldsConfig AddField(this IcimsExtraFieldsConfig extras, IcimsExtraFieldDefinition field)
        {
            var section = extras.Sections.FirstOrDefault(s => string.Equals(s.Section, ExtrasSection, StringComparison.OrdinalIgnoreCase));
            if (section is null)
            {
                section = new IcimsSectionDefinition { Section = ExtrasSection };
                extras.Sections.Add(section);
            }
            section.Fields.Add(field);
            return extras;
        }

        /// <summary>
        /// Appends multiple fields to the synthetic "extras" section.
        /// </summary>
        public static IcimsExtraFieldsConfig AddFields(this IcimsExtraFieldsConfig extras, IEnumerable<IcimsExtraFieldDefinition> fields)
        {
            foreach (var field in fields)
            {
                extras.AddField(field);
            }
            return extras;
        }

        /// <summary>
        /// Adds a conditional section that gates the given field ids. The fields
        /// referenced by <paramref name="fieldIds"/> are MOVED from wherever they
        /// currently live in <paramref name="extras"/> into this new section, so the
        /// condition evaluator picks up the new gating correctly.
        /// </summary>
        public static IcimsExtraFieldsConfig AddConditionalSection(
            this IcimsExtraFieldsConfig extras,
            string sectionId,
            IEnumerable<IcimsJobMetadataPredicate> match,
            IEnumerable<string> fieldIds)
        {
            var idList = fieldIds.ToList();

            // Move the named fields out of any existing section into this new one,
            // preserving definition order.
            var movedFields = new List<IcimsExtraFieldDefinition>();
            foreach (var fieldId in idList)
            {
                foreach (var section in extras.Sections)
                {
                    var index = section.Fields.FindIndex(f => string.Equals(f.FieldId, fieldId, StringComparison.OrdinalIgnoreCase));
                    if (index < 0) continue;

                    movedFields.Add(section.Fields[index]);
                    section.Fields.RemoveAt(index);
                    break;
                }
            }

            extras.Sections.Add(new IcimsSectionDefinition
            {
                Section = sectionId,
                Match = match.ToList(),
                Fields = movedFields
            });

            return extras;
        }
    }
}
