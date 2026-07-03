# Ph.EasyApply

Generic application orchestration and parsing.

## Purpose

This project coordinates the provider-agnostic application pipeline. It sits between `Ph.EasyApply.Api`, which hosts the HTTP API, `Ph.EasyApply.Abstractions`, which defines the shared contracts, and `Ph.Import.Ats`, which wires up the configured ATS provider.

## Current Flows

- Generic form rendering
  - orchestrator and provider/source resolution in this project
  - content provider from `Ph.Modules`
  - configured provider adapter and source registrations from `Ph.Import.Ats`
- Generic lookup, validation, status, and submission
  - orchestrator in this project
  - provider adapter implementations registered by `Ph.Import.Ats`
- Generic CV parsing
  - parsing service, parser orchestration, and text extraction in this project
  - see [CvParsing/README.md](CvParsing/README.md) for the developer guide (pipeline, provider variants, output/form-field alignment, extension points)

Generic form responses can also include `successPageContent`, sourced from the direct child `ApplicationCompletedPage` under the configured application form page in Umbraco. This gives the frontend the post-submit redirect route without needing to call the content API apply endpoint separately.

## Mock Submissions

In development you can use Postman to call a local API to generate a "mock" generic application form JSON that can then be submitted to the configured ATS via the pipeline.

`POST: https://localhost:44377/jobsapi/v1/application/dev/mock-submissions/{jobId}`

with body

```json
{
    "fillMode": "required",
    "languageCode": "en-US",
    "cvBase64": "UEsDBBQABgAIAAAAAAA==",
    "cvFileName": "John_Doe_Resume.docx",
    "cvContentType": "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
}
```

```bash
# Example for jobId: r0019205
curl -X POST "https://localhost:44377/jobsapi/v1/application/dev/mock-submissions/r0019205" \
  -H "Content-Type: application/json" \
  -d '{
    "fillMode": "required",
    "languageCode": "en-US",
    "cvBase64": "UEsDBBQABgAIAAAAAAA==",
    "cvFileName": "John_Doe_Resume.docx",
    "cvContentType": "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
  }'
```

`fillMode` can be `all` or just `required`.

Then copy the entire response JSON and use it as the JSON body to post to:

`POST: https://localhost:44377/jobsapi/v1/application/dev/mock-submissions/submit`

## Mock Submission Overrides

Development-only mock application payloads can be configured via the `PhCreative:MockApplicationGenerator` section, typically in `Ph.Umbraco.Web/appsettings.Local.json`.

Resolution order is:

- `Defaults`
- `Providers:{ProviderName}:Defaults`
- `Providers:{ProviderName}:Countries:{CountryCode}`

Example Workday override:

```json
"MockApplicationGenerator": {
  "Defaults": {
    "CvFileName": "cv.txt",
    "CvContentType": "text/plain"
  },
  "Providers": {
    "Workday": {
      "Defaults": {
        "EmailAddress": "test.candidate@happydance.dev",
        "CountryCode": "USA"
      },
      "Countries": {
        "USA": {
          "PhoneNumber": "+12125550123",
          "AddressLine1": "123 Main Street",
          "City": "New York",
          "RegionCode": "US-NY",
          "PostCode": "10001"
        }
      }
    }
  }
}
```

Notes:

- Provider keys should match the application provider names, for example `Workday`, `Greenhouse`, `SuccessFactors`, or `Mock`.
- Country keys should match the submitted country code, for example `GBR` or `USA`.
- Only specify the fields you want to override; anything omitted falls back to the lower layer.

## Form Sources

Provider-specific source implementations live with the matching provider wiring in `Ph.Import.Ats`:

- `Ph.Import.Ats/WorkdayDirect/EasyApply/WorkdayAzureApplicationFormSource` — Workday Direct, resolved from Azure Search.
- `Ph.Import.Ats/Greenhouse/EasyApply/GreenhouseDirectApplicationFormSource` — Greenhouse Job Board API, direct.
- `Ph.Import.Ats/SuccessFactors/EasyApply/SuccessFactorsDirectApplicationFormSource` — SAP SuccessFactors, direct.
- `Ph.Import.Ats/FakeAts/EasyApply/MockAzureApplicationFormSource` — Mock / FakeAts, resolved from Azure Search; reads v2-shaped screening questions stored verbatim in `AzureJob.QuestionsRaw`.

## Adding a New ATS

- Add or reuse an `IApplicationFormSource` implementation in the matching `Ph.Import.Ats/{Provider}/EasyApply` folder when the ATS needs Azure-backed or direct ATS form seed data.
- Add the `IApplicationProviderAdapter` implementation in the ATS project, then register it from the matching `IAtsProviderComposer` in `Ph.Import.Ats`.
- Reuse the shared Umbraco content provider rather than reading Umbraco page models directly here.
- Keep ATS-specific prompt/schema hints in the parsing layer only when needed; they do not belong in the generic form pipeline.

## Allowed Here

- orchestration
- provider and source resolution
- generic workflow services
- DI registration for the generic application pipeline
- generic CV parsing services and extraction helpers

## Do Not Put Here

- ATS-specific normalization or submission mapping
- ATS-specific form source implementations
- Umbraco page-model reading logic
- provider-specific helpers that belong in ATS projects

## Litmus Test

- Does this code coordinate multiple providers or sources?
  - If yes, it likely belongs here.
- Does this code know a specific ATS payload or Umbraco content model?
  - If yes, it likely belongs elsewhere.
