# HD Application Form Schema v2

This document defines the proposed generic JSON contract for rendering application forms in a headless front-end.

The contract is intentionally ATS-agnostic:

- the front-end only understands one stable form schema
- the back-end owns all ATS-specific mapping in both directions
- dynamic questionnaires are normalized into the same section and field model as static fields
- the contract is designed to serialize cleanly from C# DTOs and deserialize cleanly back into C# request models

This is a target architecture, not a compatibility layer for the current `ApplicationApiController` shape.

## Core principles

- stable field `id` and `name` values across ATS integrations
- no ATS-specific section names or lookup names in the wire contract
- preserve dynamic questionnaire identity only where needed through generic metadata
- represent both static and dynamic fields using one shared model
- keep lookups, validation, submission, and status checks generic and capability-based
- keep the contract compact enough that the back-end can assemble it from normal C# objects

## High-level API flow

1. The front-end requests a form definition for a job id.
2. The back-end builds one generic form contract from static fields, content settings, feature flags, and ATS questionnaire data.
3. The front-end resolves any configured lookups or server-side validation operations through named generic endpoints, sending `Accept-Language` with each request.
4. The front-end submits one generic JSON payload, including any files as base64, and sends `Accept-Language` for request culture.
5. The back-end maps that payload into the downstream ATS request model and translates ATS errors back into standard HTTP responses.

## Recommended top-level shape

```json
{
  "schemaVersion": "2.0.0",
  "formType": "jobApplication",
  "formId": "...",
  "provider": "workday|greenhouse|successfactors",
  "locale": "en-GB",
  "job": {},
  "introContent": {},
  "features": {},
  "security": {},
  "operations": {},
  "dataSources": {},
  "sections": []
}
```

`provider` is included for traceability and support diagnostics, not so the front-end can branch on ATS type.

## Top-level properties

### `job`

Contains generic job metadata needed by the renderer.

```json
"job": {
  "jobId": "INT-45892",
  "jobReference": "REF-BE-2026-04",
  "jobTitle": "Senior Backend Developer",
  "locationText": "London / Hybrid",
  "originalId": "JR-20091"
}
```

### `features`

Top-level feature toggles only. These should describe high-level capabilities, not field branching rules.

Suggested flags:

- `cvParsingEnabled`
- `crmCandidateCreationEnabled`
- `saveAndContinueEnabled`
- `useLastApplicationEnabled`
- `checkExistingApplicationEnabled`
- `coverLetterEnabled`

### `security`

Describes how the front-end satisfies anti-forgery or session requirements.

```json
"security": {
  "antiForgery": {
    "required": true,
    "headerName": "RequestVerificationToken",
    "tokenMode": "provided"
  }
}
```

### `operations`

Named operations exposed by the application API. The front-end works against these capabilities rather than ATS-specific routes.

```json
"operations": {
  "getForm": {
    "method": "GET",
    "url": "/jobsapi/v1/application/forms/{jobId}"
  },
  "submit": {
    "method": "POST",
    "url": "/jobsapi/v1/application/submissions"
  },
  "checkStatus": {
    "method": "GET",
    "url": "/jobsapi/v1/application/status",
    "enabled": true
  },
  "parseCv": {
    "method": "POST",
    "url": "/jobsapi/v1/parse/cv",
    "enabled": true
  },
  "parseCvBase64": {
    "method": "POST",
    "url": "/jobsapi/v1/parse/cvbase64",
    "enabled": true
  },
  "createCrmCandidate": {
    "method": "POST",
    "url": "/jobsapi/v1/application/crm/candidates",
    "enabled": false
  }
}
```

### `dataSources`

Represents generic lookup sources. Names should describe the business concept rather than the ATS.

Examples:

- `countries`
- `regions`
- `schools`
- `degrees`
- `screeningOptions`

Suggested source modes:

- `static`
- `list`
- `search`

## Section model

Static fields and ATS questionnaire fields should both be expressed using this same section structure.

```json
{
  "id": "education",
  "heading": "Education",
  "text": "Tell us about your qualifications.",
  "enabled": true,
  "step": {
    "order": 30,
    "optional": false,
    "removeIfEmpty": false
  },
  "visibility": null,
  "groupType": "repeatable",
  "repeatableConfig": {
    "minEntries": 0,
    "maxEntries": 10,
    "atLeastOneRequired": false,
    "addButtonText": "Add education",
    "removeButtonText": "Remove education"
  },
  "elements": []
}
```

## Step optionality vs element requiredness

Section-level optionality and element-level `required` answer two different questions and must not be conflated:

- **Section / step flags** (`step.optional`, `repeatableConfig.atLeastOneRequired`, `repeatableConfig.minEntries`) decide **whether the section must be filled in at all**.
- **Element `required`** decides **whether an entry the candidate has chosen (or been forced) to fill in is complete**.

An element's `required` flag is therefore *conditional*: it only blocks submission once the section — or, for repeatable groups, a specific entry — actually exists. A `required` field inside a skipped optional section is never evaluated.

### Repeatable sections

For `groupType: "repeatable"`, "empty" is well defined (zero entries). The number of entries the candidate is obliged to complete is:

| Section config | Entries required | Candidate experience |
|---|---|---|
| `atLeastOneRequired: true` | `max(minEntries, 1)` | Must add at least one entry; that entry's `required` fields must be completed. |
| `step.optional: false` | `max(minEntries, 1)` | Mandatory step — at least one entry expected, same as above. |
| `step.optional: true` and `atLeastOneRequired: false` | `minEntries` (commonly `0`) | **The whole section can be skipped.** No entries are required, so the entries' `required` fields are never reached. |

Once the candidate **starts an entry**, that entry's `required` fields apply — they must either complete it or remove it (`removeButtonText`). `removeIfEmpty: true` instructs the back-end to drop a section that comes back with no entries rather than submitting an empty section.

**Worked example** — an optional, skippable Work Experience step:

```json
"step": { "optional": true, "removeIfEmpty": true },
"groupType": "repeatable",
"repeatableConfig": { "minEntries": 0, "atLeastOneRequired": false }
```

Correct behaviour: let the candidate submit with zero entries. Only enforce the inner `required` fields on entries the candidate has actually added.

### Standard sections

For `groupType: "standard"` there is no `atLeastOneRequired` equivalent, so an `optional` standard section containing `required` fields is resolved **all-or-nothing**:

- If the candidate enters a value in **any** field in the section, its `required` fields apply.
- If the candidate touches **nothing** in the section, the section is skipped and its `required` fields are not evaluated.

A `required` field in a *non-optional* standard section always applies — there is nothing to skip.

> Reference implementation: the back-end mock submission generator (`ApplicationMockSubmissionGenerator` — `GetRepeatableEntryCount`, `ShouldAttemptRepeatableField`, `ShouldCountRepeatableField`) follows exactly these rules, so front-end and back-end stay in agreement on what counts as a complete submission.

## Field model

Fields should bind by stable `name` and `id` values wherever possible. Most core fields should not need ATS-specific binding metadata.

```json
{
  "id": "firstName",
  "name": "firstName",
  "fieldCategory": "core",
  "controlType": "text",
  "dataType": "string",
  "label": "First name",
  "required": true,
  "defaultValue": "",
  "placeholder": "Enter your first name",
  "maxLength": 100,
  "autocomplete": "given-name",
  "helpText": null,
  "validation": {
    "required": true,
    "pattern": "^[A-Za-z\\-\\'\\s]+$",
    "message": "Enter a valid first name."
  },
  "visibility": null,
  "uiHints": null
}
```

### Dynamic questionnaire metadata

Dynamic ATS questions still need stable identity so the back-end can map the generic submission back to the ATS shape. Use generic metadata for that purpose only.

```json
"questionMetadata": {
  "questionKey": "screening-question-1",
  "questionSetKey": "initial-screening",
  "questionType": "singleSelect",
  "displayOrder": 10
}
```

For options:

```json
{
  "value": "yes",
  "label": "Yes",
  "questionMetadata": {
    "questionKey": "screening-question-1",
    "optionKey": "option-yes"
  }
}
```

This allows questionnaire mapping without leaking ATS-specific section naming into the contract.

## Visibility and branching

Use a small conditional model instead of ATS-specific front-end logic.

```json
"visibility": {
  "all": [
    { "type": "featureFlag", "flag": "coverLetterEnabled" },
    { "type": "fieldValue", "fieldId": "country", "operator": "equals", "value": "GB" }
  ],
  "onHide": "clearAndDisable"
}
```

Supported condition types:

- `featureFlag`
- `fieldValue`
- `fieldHasAnyValue`

Supported operators:

- `equals`
- `notEquals`
- `in`
- `notIn`

## Lookups and cascading data

Use generic source keys and generic transport metadata.

```json
"dataSources": {
  "countries": {
    "sourceMode": "list",
    "transport": {
      "operationRef": "lookupCountries"
    },
    "mapping": {
      "valueField": "value",
      "labelField": "label"
    },
    "cache": true
  },
  "schools": {
    "sourceMode": "search",
    "transport": {
      "operationRef": "lookupSchools",
      "queryParams": [
        { "name": "term", "source": "searchTerm" }
      ]
    },
    "mapping": {
      "valueField": "value",
      "labelField": "label"
    },
    "cache": false,
    "search": {
      "minChars": 2
    }
  }
}
```

For cascading:

```json
"transport": {
  "operationRef": "lookupRegions",
  "queryParams": [
    { "name": "countryCode", "source": "field", "fieldId": "country" }
  ]
}
```

## Validation

Support both client-side and optional server-side validation.

```json
"validation": {
  "required": true,
  "maxLength": 20,
  "message": "Enter a valid phone number."
},
"apiValidation": {
  "enabled": true,
  "operationRef": "validatePhoneNumber",
  "mode": "blurAndSubmit",
  "request": {
    "queryParams": [
      { "name": "phoneNumber", "source": "self" },
      { "name": "phoneType", "source": "field", "fieldId": "phoneType" },
      { "name": "countryCode", "source": "field", "fieldId": "phoneCode" }
    ]
  },
  "response": {
    "validField": "isValid",
    "messageField": "message"
  }
}
```

## File fields

Files should remain generic too. The front-end submits base64 for now and the back-end translates that into the ATS upload format.

```json
{
  "id": "cvFile",
  "name": "cvFile",
  "controlType": "file",
  "dataType": "file",
  "label": "CV",
  "required": true,
  "fileSettings": {
    "acceptedExtensions": [".pdf", ".docx"],
    "acceptedMimeTypes": [
      "application/pdf",
      "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    ],
    "maxFileSizeMb": 10,
    "maxFiles": 1,
    "inputMode": "file",
    "parseEnabled": true,
    "saveInDraft": true,
    "saveAsLastUsed": true
  }
}
```

If an integration supports text-or-file, use:

```json
"fileSettings": {
  "inputMode": "fileOrText"
}
```

## Standard control types

Recommended v2 control types:

- `text`
- `textarea`
- `email`
- `url`
- `number`
- `date`
- `month`
- `checkbox`
- `checkboxGroup`
- `radioGroup`
- `dropdown`
- `multiselect`
- `file`
- `hidden`

## Generic submission payload

The front-end should submit one generic request body that can be deserialized into strong C# DTOs.

The request culture is supplied through the `Accept-Language` header, not in the request body.

```json
{
  "formId": "job-app-senior-backend-dev",
  "jobId": "INT-45892",
  "jobReference": "REF-BE-2026-04",
  "candidateId": "cand-12345",
  "submissionId": "subm-001",
  "values": [
    {
      "fieldId": "firstName",
      "name": "firstName",
      "value": "Alex"
    },
    {
      "fieldId": "screeningQuestion1",
      "name": "screeningQuestion1",
      "value": "yes",
      "questionMetadata": {
        "questionKey": "screening-question-1",
        "questionSetKey": "initial-screening",
        "optionKey": "option-yes"
      }
    }
  ],
  "files": [
    {
      "fieldId": "cvFile",
      "name": "cvFile",
      "fileName": "alex-smith-cv.pdf",
      "contentType": "application/pdf",
      "base64": "<base64-content>"
    }
  ],
  "meta": {
    "draftId": "draft-123"
  }
}
```

## Standard response model

Successful submissions should return a simple generic response:

```json
{
  "success": true,
  "applicationId": "app-001",
  "completionHash": "b1f6c7f5c2f8f5b9",
  "submissionId": "subm-001",
  "candidateId": "cand-12345",
  "message": "Application submitted successfully.",
  "nextAction": "showConfirmation"
}
```

`applicationId` and `completionHash` can be passed to the headless apply completion endpoint to retrieve the short-lived thank-you page personalization payload.

Errors should use standard HTTP semantics and `ProblemDetails` so ATS-specific validation and transport failures can be normalized consistently.

The submission API keeps the standard `ProblemDetails` envelope and adds a few stable extensions that the front-end can branch on safely:

```json
{
  "type": "about:blank",
  "title": "Submission failed",
  "status": 409,
  "detail": "Sorry, your application could not be processed as our records show you have already submitted an application for this role. Thank you for your interest.",
  "instance": "/jobsapi/v1/application/submissions",
  "code": "AlreadyApplied"
}
```

Field-level request-shape problems should return `400 Bad Request` with an `errors` object keyed by the generic payload paths:

```json
{
  "type": "about:blank",
  "title": "Invalid request",
  "status": 400,
  "detail": "The application payload is missing required fields or contains invalid file data.",
  "instance": "/jobsapi/v1/application/submissions",
  "code": "InvalidRequest",
  "errors": {
    "jobId": [
      "A jobId is required."
    ],
    "files[0].base64": [
      "The base64 payload is invalid."
    ]
  }
}
```

Where the back end is surfacing a downstream ATS response, it may also include `upstreamStatus`:

```json
{
  "type": "about:blank",
  "title": "Submission failed",
  "status": 502,
  "detail": "The application could not be accepted by Workday.",
  "instance": "/jobsapi/v1/application/submissions",
  "code": "UpstreamSubmitFailed",
  "upstreamStatus": 503
}
```

Expected status mapping for the generic submission API:

- `400 Bad Request`: malformed payloads, missing required generic fields, invalid file metadata or base64, and other client-fixable request issues
- `409 Conflict`: already-applied scenarios
- `422 Unprocessable Entity`: candidate creation or other business-rule failures that the front-end can present without retrying
- `502 Bad Gateway`: ATS submission failures returned by the downstream provider
- `500 Internal Server Error`: unexpected failures
