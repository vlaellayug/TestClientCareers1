# CV Parsing

Internal developer guide for the generic Easy Apply CV parser. For the public HTTP API (`/jobsapi/v1/parse/cv`, `/jobsapi/v1/parse/cvbase64`) see [Ph.EasyApply.Api/API.md](../../Ph.EasyApply.Api/API.md). For the candidate DTO shape consumed by the frontend, see [Ph.EasyApply.Abstractions/Models/ApplicationCvParsingContracts.cs](../../Ph.EasyApply.Abstractions/Models/ApplicationCvParsingContracts.cs).

## Purpose

Extract candidate data from an uploaded CV so the frontend can pre-fill the application form rendered from the same Easy Apply contract. The parser output field names are aligned with the form field IDs so the frontend can map values directly without a translation layer.

## When It Runs

CV parsing is feature-gated. It is enabled when:

- `Features:CvParsing` is `true` for the implementation, and
- An OpenAI key is configured (`OpenAI:ApiKey`), and
- The form contract for the current ATS includes the `cvFile` field with `fileSettings.parseEnabled = true`.

The form contract advertises this via the `cvParsingEnabled` feature flag and the `parseCv` / `parseCvBase64` operations. Form builders emit the CV section first (`Step.Order = 10`) so parsed values can populate the later candidate, work experience, and education sections.

## Pipeline

```
upload ──> ApplicationCvParsingService ──> ITextExtractionService ──> OpenAiCvParser ──> ParsedCandidateDto
                  (size + base64                 (per-extension          (LLM call with
                   validation)                    text extraction)        provider schema)
```

### 1. ApplicationCvParsingService

[`ApplicationCvParsingService.cs`](ApplicationCvParsingService.cs) is the entry point used by `Ph.EasyApply.Api` controllers.

- Enforces the 10 MB file size cap (`MaxFileSizeBytes`).
- Validates and decodes base64 payloads for the `parseCvBase64` endpoint, including stripping `data:` URL prefixes.
- Resolves the active `ApplicationFormProvider` (Workday, Greenhouse, SuccessFactors, or generic) and passes it through to the parser so provider-specific prompts and schema hints apply.
- Delegates to `IApplicationCvParser`.

### 2. Text extraction

[`TextExtractionServiceFactory`](TextExtractionServiceFactory.cs) picks an `ITextExtractionService` based on the uploaded file extension. Supported types:

| Extension | Service |
|-----------|---------|
| `.pdf` | [`PdfTextExtractionService`](Text/PdfTextExtractionService.cs) |
| `.docx` | [`WordTextExtractionService`](Text/WordTextExtractionService.cs) |
| `.rtf` | [`RichTextExtractionService`](Text/RichTextExtractionService.cs) |
| `.txt` | plain-text passthrough |

Anything else throws `UnsupportedCvFormatException`, which surfaces to the frontend as a typed validation error. If a file's content does not match its extension (e.g. an HTML file renamed to `.pdf`), the extractor throws `CvParsingValidationException` with a user-friendly message.

Extractors return a `TextResponse` containing the compacted CV text that is sent to the LLM.

### 3. OpenAI parser

[`OpenAiCvParser`](OpenAI/OpenAiCvParser.cs) calls OpenAI Chat Completions with:

- `Temperature = 0` for determinism.
- `ResponseFormat = ChatResponseFormat.CreateJsonSchemaFormat(strict: true)` — the model must return JSON conforming exactly to the supplied schema.
- A provider-specific system prompt plus the CV text as the user message.
- An optional `Accept-Language` hint, forwarded as `languageCode` to bias parsing of multilingual CVs.

The `ChatClient` itself is constructed by [`OpenAICvClientFactory`](OpenAI/OpenAICvClientFactory.cs).

#### Provider variants

Four prompt/schema variants exist, selected from `ApplicationFormProvider`:

| Provider | Prompt | Schema notes |
|----------|--------|--------------|
| `null` / unknown | `GenericPrompt` | Generic schema, no country format constraint. |
| `Workday` | `WorkdayPrompt` | `location.country` as ISO 3166-1 **alpha-3**, `location.region` as subdivision code. |
| `Greenhouse` | `GreenhousePrompt` | `location.address` may carry a full address string. |
| `SuccessFactors` | `SuccessFactorsPrompt` | `location.country` as ISO 3166-1 **alpha-2**, `location.region` as subdivision code. |

All prompts share the same baseline: dates in `YYYY-MM-DD`, `phoneNumber` digits/spaces only, no fabrication, summarise (not invent) work experience descriptions, use `startDate` / `endDate` inside `workExperience` and `educationExperience`.

#### Post-processing

`PostProcessCandidate` runs after deserialisation and:

- Defaults `availabilityDate` to today when the model returned null.
- Backfills the top-level `company` and `title` from the most recent work experience entry (preferring `current = true`, then latest `endDate`/`startDate`).

A warning is appended when the parser returned no candidate data of substance (no name, email, phone, work, education, or skills).

## Output schema and form alignment

The output is `ParsedCandidateDto`. JSON property names are deliberately aligned with the form field IDs the same backend emits, so frontends can map parser → form without renaming.

| Form field (Easy Apply form contract) | Parser property | Notes |
|--------------------------------------|-----------------|-------|
| `firstName` | `firstName` | |
| `lastName` | `lastName` | |
| `emailAddress` | `emailAddress` | |
| `phoneNumber` | `phoneNumber` | digits + spaces only |
| `country` | `location.country` | format varies by provider (see above) |
| `region` | `location.region` | subdivision code where known |
| `workExperience[].title` | `workExperience[].title` | |
| `workExperience[].company` | `workExperience[].company` | |
| `workExperience[].startDate` | `workExperience[].startDate` | `YYYY-MM-DD` |
| `workExperience[].endDate` | `workExperience[].endDate` | `YYYY-MM-DD` |
| `workExperience[].current` | `workExperience[].current` | |
| `educationExperience[].school` (or `schoolNameId`) | `educationExperience[].school` | for ID-backed dropdowns the FE resolves via the lookup operation |
| `educationExperience[].degree` (or `degreeId`) | `educationExperience[].degree` | |
| `educationExperience[].fieldOfStudy` (or `disciplineId`) | `educationExperience[].fieldOfStudy` | |

Additional parser-only fields (no form counterpart, but available to the FE):

`candidateId`, `company`, `title`, `phoneType`, `phoneCode`, `gender`, `availabilityDate`, `summary`, `socialLinks[].url`, `location.city`, `location.postCode`, `location.address`, `workExperience[].location`, `workExperience[].description`, `educationExperience[].gradeAverage`, `educationExperience[].startDate`/`endDate`, `languageSkills[]`, `skills[]`.

### Example JSON

```json
{
    "success": true,
    "data": {
        "candidateId": "null",
        "firstName": "Joseph",
        "lastName": "Smith",
        "company": "null",
        "title": "null",
        "emailAddress": "jpsmith99@gmail.com",
        "phoneNumber": "07777888999",
        "phoneType": "mobile",
        "phoneCode": "44",
        "gender": "male",
        "availabilityDate": "2023-10-01",
        "summary": "Final-year maths undergraduate with customer service, sales, tutoring, and coordination experience. Keen to train as an energy industry analyst.",
        "socialLinks": [
            {
                "url": "https://www.linkedin.com/josmith"
            }
        ],
        "location": {
            "city": "Manchester",
            "country": null,
            "postCode": "M1 1AD",
            "region": null,
            "address": "Somewhere Street, Manchester, M1 1AD"
        },
        "workExperience": [
            {
                "title": "Customer Service Adviser",
                "company": "Energex UK",
                "location": "call centre",
                "current": false,
                "startDate": "2020-01-01",
                "endDate": "2022-12-31",
                "description": "Helped customers assess energy costs and tariffs, ensured quality and compliance standards, and met sales targets."
            },
            {
                "title": "Maths Tutor",
                "company": "self-employed",
                "location": "null",
                "current": false,
                "startDate": "2019-01-01",
                "endDate": "2020-12-31",
                "description": "Assessed pupils' maths levels, prepared and delivered lessons, achieving 100% pass rate."
            },
            {
                "title": "Maths Club Coordinator",
                "company": "Anytown High School",
                "location": "Anytown",
                "current": false,
                "startDate": "2018-01-01",
                "endDate": "2020-12-31",
                "description": "Coordinated lunchtime maths club, publicised activities, recruited members, and devised weekly programmes."
            }
        ],
        "educationExperience": [
            {
                "school": "University of Birmingham",
                "degree": "BSc (Hons) Mathematics",
                "fieldOfStudy": null,
                "gradeAverage": "Predicted 2:1",
                "startDate": "2020-01-01",
                "endDate": "2023-12-31"
            },
            {
                "school": "Anytown High School",
                "degree": "A-levels and GCSEs",
                "fieldOfStudy": null,
                "gradeAverage": null,
                "startDate": "2013-01-01",
                "endDate": "2020-12-31"
            }
        ],
        "languageSkills": [
            {
                "language": "English",
                "fluent": true,
                "proficiency": "native"
            },
            {
                "language": "Spanish",
                "fluent": false,
                "proficiency": "basic"
            }
        ],
        "skills": [
            "Excel and spreadsheets",
            "Word processing tools",
            "AI tools for maths",
            "Work under pressure",
            "Group leadership and teaching"
        ]
    },
    "message": null,
    "warnings": [],
    "provider": "FakeAts"
}
```

## Error model

The parser throws typed exceptions that the API layer maps to HTTP responses:

| Exception | Meaning | Typical HTTP response |
|-----------|---------|----------------------|
| `UnsupportedCvFormatException` | File extension not in the supported list. | `400 Bad Request` |
| `CvParsingValidationException` | Invalid base64, empty content, extension/content mismatch, or oversized payload. | `400 Bad Request` |
| `InvalidOperationException` | OpenAI returned non-JSON or malformed JSON. | `500 Internal Server Error` |

When extraction succeeds but yields no meaningful candidate data, the response still returns `200 OK` with a populated `warnings` array.

## Configuration

| Setting | Purpose |
|---------|---------|
| `OpenAI:ApiKey` | API key used by `OpenAICvClientFactory`. |
| `OpenAI:Model` | Chat model (must support strict JSON schema response format). |
| `PhCreative:Features:CvParsing` | Master toggle. When `false`, the form contract reports `cvParsingEnabled = false` and the API returns `404` for parse endpoints. |
| `ApplicationFormProvider` | Drives prompt/schema variant selection (see table above). |

## Extending

- **New file type:** add an `ITextExtractionService` implementation under [`Text/`](Text/) and register it in [`TextExtractionServiceFactory`](TextExtractionServiceFactory.cs). Update the accepted-extensions list on the `cvFile` form field in every ATS form builder.
- **New provider variant:** add a `{Provider}Prompt` constant and a `{Provider}Schema` `Lazy<ChatResponseFormat>` in [`OpenAiCvParser`](OpenAI/OpenAiCvParser.cs), then map it in `GetSystemPrompt` / `GetSchema`. Reuse `CreateSchema` with the appropriate country-code hint.
- **New output field:** add the property (with `JsonPropertyName` matching the form field ID it is meant to populate) to `ParsedCandidateDto` in [`ApplicationCvParsingContracts.cs`](../../Ph.EasyApply.Abstractions/Models/ApplicationCvParsingContracts.cs), then add it to the JSON schema and `required` list in `CreateSchema`. If the field is required in the strict schema, every model must return it — use nullable types and `null` to mean "unknown".

## Boundaries

- This folder owns generic CV parsing. ATS-specific submission mapping does **not** belong here — it lives in `Ph.Ats.{Provider}/EasyApply/{Provider}ApplicationSubmissionMapper`.
- Form contract assembly belongs in the ATS form builders, not here. The parser must remain unaware of how the form is rendered; alignment is achieved by keeping field names in sync via the shared abstractions project.
