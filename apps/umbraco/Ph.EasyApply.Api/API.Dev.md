# Easy Apply API Dev Endpoints

Development-only helper endpoints for generating and testing Easy Apply payloads.

These routes are intended for local development and debugging. They are not part of the production integration contract.

## Availability

All endpoints in this document live under:

- `/jobsapi/v1/application/dev/mock-submissions/...`

They return `403 Forbidden` outside development environments.

## Swagger

These endpoints are documented in [Swagger here](https://localhost:44377/swagger/index.html?urls.primaryName=HD+Application+API+1.0) under the Mock Submissions section when running the back-end locally.

## Why These Endpoints Exist

They let you:

- fetch a live form contract for a real job
- generate a realistic submission payload from that contract
- submit the generated payload through the same Easy Apply pipeline
- inspect the raw provider payload without actually submitting it

**Note:** the sample payload still might need manual editing to ensure all values pass validation.

This is especially useful when:

- front-end work is blocked on real candidate data
- you need to verify provider mapping without manually filling a long form
- you want to inspect how a generic submission becomes a provider-specific payload

## Get Mock Submission Payload for Job

`POST /jobsapi/v1/application/dev/mock-submissions/{jobId}`

Generates a realistic mock submission payload for a specific job (the `jobId` must exist).

### Request body:

```json
{
  "fillMode": "required",
  "languageCode": "en-US",
  "cvBase64": "UEsDBBQABgAIAAAAAAA=",
  "cvFileName": "John_Doe_Resume.docx",
  "cvContentType": "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
}
```

### Field notes:

- `fillMode`: `required` or `all`
- `languageCode`: optional locale for the generated form/submission
- `cvBase64`, `cvFileName`, `cvContentType`: optional overrides for file fields

### Example request:

```bash
curl "https://{host}/jobsapi/v1/application/dev/mock-submissions/r0019205" \
  -X POST \
  -H "Content-Type: application/json" \
  -d '{
    "fillMode": "required",
    "languageCode": "en-US",
    "cvBase64": "UEsDBBQABgAIAAAAAAA=",
    "cvFileName": "John_Doe_Resume.docx",
    "cvContentType": "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
  }'
```

### Success response excerpt:

```json
{
  "provider": "Workday",
  "jobId": "r0019205",
  "formId": "workday-R0019205",
  "locale": "en-US",
  "warnings": [],
  "submission": {
    "formId": "workday-R0019205",
    "jobId": "r0019205",
    "values": [
      {
        "fieldId": "firstName",
        "name": "firstName",
        "value": "Test"
      }
    ],
    "files": [
      {
        "fieldId": "cvFile",
        "name": "cvFile",
        "fileName": "John_Doe_Resume.docx",
        "contentType": "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "base64": "UEsDBBQABgAIAAAAAAA="
      }
    ],
    "meta": {}
  },
  "summary": {
    "sectionCount": 4,
    "repeatableSectionCount": 1,
    "generatedValueCount": 8,
    "generatedFileCount": 1,
    "requiredFieldCount": 6,
    "generatedRequiredFieldCount": 6,
    "lookupSourcesUsed": [
      "regions"
    ],
    "generatedSectionIds": [
      "candidate",
      "cv"
    ]
  }
}
```

### Common failure cases:

- `400 Bad Request` for blank job id or invalid `fillMode`
- `403 Forbidden` outside development
- `404 Not Found` when the job/form cannot be resolved
- `501 Not Implemented` when the provider capability is unavailable

## Submit Mock Payload

`POST /jobsapi/v1/application/dev/mock-submissions/submit`

Submits a previously generated mock payload.

The request body must be the full JSON returned by the generation endpoint, not just the nested `submission` object.

### Example request:

```bash
curl "https://{host}/jobsapi/v1/application/dev/mock-submissions/submit" \
  -X POST \
  -H "Content-Type: application/json" \
  -d '{ ...full mock generation response... }'
```

### Success response excerpt:

```json
{
  "provider": "Workday",
  "jobId": "r0019205",
  "formId": "workday-R0019205",
  "locale": "en-US",
  "submission": {
    "formId": "workday-R0019205",
    "jobId": "r0019205"
  },
  "result": {
    "success": true,
    "applicationId": "4d997c8659b74d4b91d6f35d9d95e46c",
    "completionHash": "817b85dcf4c84a1d",
    "submissionId": "sub-789",
    "candidateId": "cand-123",
    "message": "Application submitted successfully.",
    "nextAction": "completed"
  }
}
```

### Common failure cases:

- `400 Bad Request` when `submission`, `submission.jobId`, or `submission.formId` is missing
- `403 Forbidden` outside development
- provider submission failures are returned using the same Easy Apply problem contract as the production submission endpoint

## Get Raw ATS Payload

`POST /jobsapi/v1/application/dev/mock-submissions/raw`

Generates the raw outbound provider payload for a previously generated mock submission *without sending it*.

This payload is what is sent *directly* to the ATS. So for Workday it might be an XML SOAP request, but for Greenhouse it would be JSON.

The request body must again be the full JSON returned by the generation endpoint.

### Example request:

```bash
curl "https://{host}/jobsapi/v1/application/dev/mock-submissions/raw" \
  -X POST \
  -H "Content-Type: application/json" \
  -d '{ ...full mock generation response... }'
```

### response:

- response body is raw text or provider-specific structured content
- response `Content-Type` depends on the provider payload format

### Example response body:

```json
{
  "jobId": "r0019205",
  "candidate": {
    "firstName": "Test",
    "lastName": "Candidate"
  }
}
```

### Common failure cases:

- `400 Bad Request` when `submission`, `submission.jobId`, or `submission.formId` is missing
- `403 Forbidden` outside development
- `404 Not Found` or `501 Not Implemented` when the current provider cannot generate a raw payload

## Practical Dev Workflow

1. Call the generation endpoint for a real job id.
2. Inspect the generated `submission.values` and `submission.files`.
3. If needed, adjust the payload manually.
4. Either:
   - call `/submit` to run the full submission flow, or
   - call `/raw` to inspect the ATS provider payload only

## Important Boundary

Do NOT build production front-end integrations against these endpoints. They are intentionally development-only and can be blocked entirely outside local development environments.
