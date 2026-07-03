using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;
using Ph.EasyApply.CvParsing;
using Ph.EasyApply.CvParsing.Text;

namespace Ph.EasyApply.CvParsing.OpenAI
{
    /// <summary>
    /// OpenAI-backed parser that returns a normalized candidate contract.
    /// </summary>
    internal sealed class OpenAiCvParser : IApplicationCvParser
    {
        private readonly ChatClient chatClient;
        private readonly ITextExtractionServiceFactory textExtractionServiceFactory;
        private readonly ILogger<OpenAiCvParser> logger;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public OpenAiCvParser(OpenAICvClientFactory clientFactory, ITextExtractionServiceFactory textExtractionServiceFactory, ILogger<OpenAiCvParser> logger)
        {
            this.chatClient = clientFactory.ChatClient;
            this.textExtractionServiceFactory = textExtractionServiceFactory;
            this.logger = logger;
        }

        public async Task<ApplicationCvParseResult> ParseAsync(ApplicationCvParseRequest request, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            List<string> warnings = [];
            string cvText;
            var extension = Path.GetExtension(request.FileName);
            ITextExtractionService textExtractionService;

            try
            {
                textExtractionService = textExtractionServiceFactory.GetRequiredService(request.FileName);
            }
            catch (ArgumentException ex)
            {
                throw new UnsupportedCvFormatException($"Unsupported document type '{extension}'. Use PDF, Word (.docx), plain text (.txt) or RTF (.rtf).", ex);
            }

            if (request.FileStream.CanSeek)
            {
                request.FileStream.Position = 0;
            }

            TextResponse textResponse;

            try
            {
                textResponse = textExtractionService.ExtractText(request.FileStream, compact: true);
            }
            catch (UnsupportedCvFormatException)
            {
                throw;
            }
            catch (CvParsingValidationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new CvParsingValidationException(CreateFileContentMismatchMessage(extension), ex);
            }

            cvText = textResponse.Text;

            if (string.IsNullOrWhiteSpace(cvText))
            {
                warnings.Add("The parser could not extract meaningful text from the uploaded file.");
            }

            ChatCompletionOptions options = new()
            {
                ResponseFormat = GetSchema(request.Provider),
                Temperature = 0
            };

            List<ChatMessage> messages =
            [
                new SystemChatMessage(GetSystemPrompt(request.Provider, request.LanguageCode)),
                new UserChatMessage(cvText)
            ];

            ChatCompletion completion = await chatClient.CompleteChatAsync(messages, options, cancellationToken: ct);

            if (completion.Content.Count == 0)
            {
                warnings.Add("The parser returned no content for this file.");
                return new ApplicationCvParseResult
                {
                    Data = CreateDefaultCandidate(),
                    Warnings = warnings
                };
            }

            try
            {
                string json = completion.Content[0].Text;
                var candidate = JsonSerializer.Deserialize<ParsedCandidateDto>(json, JsonOptions) ?? CreateDefaultCandidate();
                PostProcessCandidate(candidate);

                if (HasMinimalCandidateData(candidate))
                {
                    warnings.Add("Only limited candidate data could be extracted from this CV.");
                }

                return new ApplicationCvParseResult
                {
                    Data = candidate,
                    Warnings = warnings,
                    Provider = request.Provider
                };
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Failed to parse JSON response from the generic CV parser: {Message}", ex.Message);
                throw new InvalidOperationException("An error occurred processing the response from the CV parser.", ex);
            }
        }

        private static ParsedCandidateDto CreateDefaultCandidate()
        {
            return new ParsedCandidateDto
            {
                AvailabilityDate = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            };
        }

        private static string CreateFileContentMismatchMessage(string? extension)
        {
            return extension?.ToLowerInvariant() switch
            {
                ".pdf" => "The file content does not match the .pdf extension.",
                ".docx" => "The file content does not match the .docx extension.",
                ".rtf" => "The file content does not match the .rtf extension.",
                ".txt" => "The file content does not match the .txt extension.",
                _ => "The file content could not be parsed using the supplied file type."
            };
        }

        private static void PostProcessCandidate(ParsedCandidateDto candidate)
        {
            if (string.IsNullOrWhiteSpace(candidate.AvailabilityDate))
            {
                candidate.AvailabilityDate = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            var latestJob = candidate.WorkExperience?
                .OrderByDescending(x => x.Current == true)
                .ThenByDescending(x => x.EndDate)
                .ThenByDescending(x => x.StartDate)
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(candidate.Company))
            {
                candidate.Company = latestJob?.Company;
            }

            if (string.IsNullOrWhiteSpace(candidate.Title))
            {
                candidate.Title = latestJob?.Title;
            }
        }

        private static bool HasMinimalCandidateData(ParsedCandidateDto candidate)
        {
            return string.IsNullOrWhiteSpace(candidate.FirstName)
                && string.IsNullOrWhiteSpace(candidate.LastName)
                && string.IsNullOrWhiteSpace(candidate.EmailAddress)
                && string.IsNullOrWhiteSpace(candidate.PhoneNumber)
                && (candidate.WorkExperience?.Count ?? 0) == 0
                && (candidate.EducationExperience?.Count ?? 0) == 0
                && (candidate.Skills?.Length ?? 0) == 0;
        }

        private static string GetSystemPrompt(ApplicationFormProvider? provider, string? languageCode)
        {
            var basePrompt = provider switch
            {
                ApplicationFormProvider.Workday => WorkdayPrompt,
                ApplicationFormProvider.Greenhouse => GreenhousePrompt,
                ApplicationFormProvider.SuccessFactors => SuccessFactorsPrompt,
                _ => GenericPrompt
            };

            return string.IsNullOrWhiteSpace(languageCode)
                ? basePrompt
                : $"{basePrompt}\nThe CV may be written primarily in language '{languageCode}'. Use this only as a hint and rely on the CV text itself.";
        }

        private static ChatResponseFormat GetSchema(ApplicationFormProvider? provider)
        {
            return provider switch
            {
                ApplicationFormProvider.Workday => WorkdaySchema.Value,
                ApplicationFormProvider.Greenhouse => GreenhouseSchema.Value,
                ApplicationFormProvider.SuccessFactors => SuccessFactorsSchema.Value,
                _ => GenericSchema.Value
            };
        }

        private const string GenericPrompt =
            "Your job is to parse CVs uploaded by candidates who are applying for a job.\n" +
            "You will be supplied with the raw text of the CV and must output a single JSON object that conforms EXACTLY to the provided JSON schema. Do not include any extra properties.\n" +
            "Return ONLY valid JSON. If a value is unknown, set it to null or [] for arrays.\n" +
            "Use dates in YYYY-MM-DD format. If only year and month are known, use day 01. If only year is known, use month and day 01.\n" +
            "Inside workExperience and educationExperience, use startDate and endDate for the entry's date range.\n" +
            "phoneNumber must contain only digits and spaces. If multiple numbers are present, return the mobile number when possible.\n" +
            "For work experience descriptions, copy or concisely summarise responsibilities and achievements from the CV text only.\n" +
            "Do not fabricate data. The next user message contains the CV text to parse:";

        private const string WorkdayPrompt =
            "Your job is to parse CVs uploaded by candidates who are applying for a job.\n" +
            "You will be supplied with the raw text of the CV and must output a single JSON object that conforms EXACTLY to the provided JSON schema. Do not include any extra properties.\n" +
            "Return ONLY valid JSON. If a value is unknown, set it to null or [] for arrays.\n" +
            "Use dates in YYYY-MM-DD format. If only year and month are known, use day 01. If only year is known, use month and day 01.\n" +
            "Inside workExperience and educationExperience, use startDate and endDate for the entry's date range.\n" +
            "location.country must be ISO 3166-1 alpha-3 when confidently known.\n" +
            "location.region should be the regional subdivision code when confidently known.\n" +
            "phoneNumber must contain only digits and spaces. If multiple numbers are present, return the mobile number when possible.\n" +
            "For work experience descriptions, copy or concisely summarise responsibilities and achievements from the CV text only.\n" +
            "Do not fabricate data. The next user message contains the CV text to parse:";

        private const string GreenhousePrompt =
            "Your job is to parse CVs uploaded by candidates who are applying for a job.\n" +
            "You will be supplied with the raw text of the CV and must output a single JSON object that conforms EXACTLY to the provided JSON schema. Do not include any extra properties.\n" +
            "Return ONLY valid JSON. If a value is unknown, set it to null or [] for arrays.\n" +
            "Use dates in YYYY-MM-DD format. If only year and month are known, use day 01. If only year is known, use month and day 01.\n" +
            "Inside workExperience and educationExperience, use startDate and endDate for the entry's date range.\n" +
            "location.address may contain the full address or the clearest city and country combination from the CV.\n" +
            "phoneNumber must contain only digits and spaces. If multiple numbers are present, return the mobile number when possible.\n" +
            "For work experience descriptions, copy or concisely summarise responsibilities and achievements from the CV text only.\n" +
            "Do not fabricate data. The next user message contains the CV text to parse:";

        private const string SuccessFactorsPrompt =
            "Your job is to parse CVs uploaded by candidates who are applying for a job.\n" +
            "You will be supplied with the raw text of the CV and must output a single JSON object that conforms EXACTLY to the provided JSON schema. Do not include any extra properties.\n" +
            "Return ONLY valid JSON. If a value is unknown, set it to null or [] for arrays.\n" +
            "Use dates in YYYY-MM-DD format. If only year and month are known, use day 01. If only year is known, use month and day 01.\n" +
            "Inside workExperience and educationExperience, use startDate and endDate for the entry's date range.\n" +
            "location.country should be ISO 3166-1 alpha-2 when confidently known.\n" +
            "location.region should be the regional subdivision code when confidently known.\n" +
            "phoneNumber must contain only digits and spaces. If multiple numbers are present, return the mobile number when possible.\n" +
            "Do not fabricate data. The next user message contains the CV text to parse:";

        private static readonly Lazy<ChatResponseFormat> GenericSchema = new(() => CreateSchema("cvparser-generic", allowCountryAlpha3Hint: false, allowCountryAlpha2Hint: false));
        private static readonly Lazy<ChatResponseFormat> WorkdaySchema = new(() => CreateSchema("cvparser-workday", allowCountryAlpha3Hint: true, allowCountryAlpha2Hint: false));
        private static readonly Lazy<ChatResponseFormat> GreenhouseSchema = new(() => CreateSchema("cvparser-greenhouse", allowCountryAlpha3Hint: false, allowCountryAlpha2Hint: false));
        private static readonly Lazy<ChatResponseFormat> SuccessFactorsSchema = new(() => CreateSchema("cvparser-successfactors", allowCountryAlpha3Hint: false, allowCountryAlpha2Hint: true));

        private static ChatResponseFormat CreateSchema(string schemaName, bool allowCountryAlpha3Hint, bool allowCountryAlpha2Hint)
        {
            var countryDescription = allowCountryAlpha3Hint
                ? "ISO 3166-1 alpha-3 country code when known."
                : allowCountryAlpha2Hint
                    ? "ISO 3166-1 alpha-2 country code when known."
                    : "Country or country code when confidently known.";

            var schemaBytes = BinaryData.FromString("""
            {
              "type": "object",
              "additionalProperties": false,
              "properties": {
                "candidateId": { "type": ["string", "null"] },
                "firstName": { "type": ["string", "null"] },
                "lastName": { "type": ["string", "null"] },
                "company": { "type": ["string", "null"] },
                "title": { "type": ["string", "null"] },
                "emailAddress": { "type": ["string", "null"] },
                "phoneNumber": { "type": ["string", "null"] },
                "phoneType": { "type": ["string", "null"] },
                "phoneCode": { "type": ["string", "null"] },
                "gender": { "type": ["string", "null"] },
                "availabilityDate": { "type": ["string", "null"] },
                "summary": { "type": ["string", "null"] },
                "location": {
                  "type": ["object", "null"],
                  "additionalProperties": false,
                  "properties": {
                    "city": { "type": ["string", "null"] },
                    "country": { "type": ["string", "null"], "description": "__COUNTRY_DESCRIPTION__" },
                    "postCode": { "type": ["string", "null"] },
                    "region": { "type": ["string", "null"] },
                    "address": { "type": ["string", "null"] }
                  },
                  "required": ["city", "country", "postCode", "region", "address"]
                },
                "socialLinks": {
                  "type": ["array", "null"],
                  "items": {
                    "type": "object",
                    "additionalProperties": false,
                    "properties": {
                      "url": { "type": ["string", "null"] }
                    },
                    "required": ["url"]
                  }
                },
                "workExperience": {
                  "type": ["array", "null"],
                  "items": {
                    "type": "object",
                    "additionalProperties": false,
                    "properties": {
                      "title": { "type": ["string", "null"] },
                      "company": { "type": ["string", "null"] },
                      "location": { "type": ["string", "null"] },
                      "current": { "type": ["boolean", "null"] },
                      "startDate": { "type": ["string", "null"] },
                      "endDate": { "type": ["string", "null"] },
                      "description": { "type": ["string", "null"] }
                    },
                    "required": ["title", "company", "location", "current", "startDate", "endDate", "description"]
                  }
                },
                "educationExperience": {
                  "type": ["array", "null"],
                  "items": {
                    "type": "object",
                    "additionalProperties": false,
                    "properties": {
                      "school": { "type": ["string", "null"] },
                      "degree": { "type": ["string", "null"] },
                      "fieldOfStudy": { "type": ["string", "null"] },
                      "gradeAverage": { "type": ["string", "null"] },
                      "startDate": { "type": ["string", "null"] },
                      "endDate": { "type": ["string", "null"] }
                    },
                    "required": ["school", "degree", "fieldOfStudy", "gradeAverage", "startDate", "endDate"]
                  }
                },
                "languageSkills": {
                  "type": ["array", "null"],
                  "items": {
                    "type": "object",
                    "additionalProperties": false,
                    "properties": {
                      "language": { "type": ["string", "null"] },
                      "fluent": { "type": ["boolean", "null"] },
                      "proficiency": { "type": ["string", "null"] }
                    },
                    "required": ["language", "fluent", "proficiency"]
                  }
                },
                "skills": {
                  "type": ["array", "null"],
                  "items": { "type": "string" }
                }
              },
              "required": [
                "candidateId", "firstName", "lastName", "company", "title",
                "emailAddress", "phoneNumber", "phoneType", "phoneCode",
                "gender", "availabilityDate", "summary", "location",
                "socialLinks", "workExperience", "educationExperience",
                "languageSkills", "skills"
              ]
            }
            """.Replace("__COUNTRY_DESCRIPTION__", countryDescription));

            return ChatResponseFormat.CreateJsonSchemaFormat(
                jsonSchemaFormatName: schemaName,
                jsonSchema: schemaBytes,
                jsonSchemaIsStrict: true);
        }
    }
}
