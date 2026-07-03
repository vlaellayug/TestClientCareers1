 # Ph.Ats.Ashby

Happydance integration with [Ashby ATS](https://developers.ashbyhq.com/), including the [Easy Apply](../Ph.EasyApply/README.md) generic application pipeline.

## Project layout

| Folder | Purpose |
|---|---|
| `HttpRest/` | `AshbyRestClient` (extends `RestClientBase`) and `AshbyTokenService` (HTTP Basic auth, API key as the username) |
| `Models/` | DTOs for the Ashby API (`AshbyJob`, `AshbyJobPosting`, `AshbyJobForm`, `AshbyApplicationFormDefinition`, `AshbyResponse<T>`, etc.) |
| `Services/` | `AshbyJobBoardService` (job listings + import), `AshbyFormService` (Easy Apply read + write methods), `AshbyEnvelope` (helper to unwrap the `{success, results, errors}` envelope), `AshbyDryRunFormService` (dev-only suppressor for writes) |
| `EasyApply/` | `AshbyApplicationFormBuilder`, `AshbyApplicationSubmissionMapper`, `AshbyApplicationProviderAdapter` — provider-side of the generic Easy Apply contract |

DI lives in `Ph.Import.Ats/Ashby/AshbyComposer.cs`. Tests live in `Ph.Ats.Ashby.Tests`.

## API overview

The Ashby API is RPC-style — endpoints follow the form `/CATEGORY.method` and almost everything is `POST`, even reads. All endpoints use HTTP Basic auth (API key as the username, blank password). Requests are JSON unless documented otherwise (e.g. `applicationForm.submit` accepts multipart). Responses are wrapped in `{ success, results, errors }`. Critically, **the API returns HTTP 200 for most failures** — always inspect `success`, not the status code.

References:
- https://developers.ashbyhq.com/reference/introduction
- https://developers.ashbyhq.com/docs/authentication
- https://developers.ashbyhq.com/docs/creating-a-custom-careers-page

## Config

```json
"PhCreative": {
  "Ashby": {
    "ApiBaseUri": "https://api.ashbyhq.com/",
    "ApiKey": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
    "MaxConcurrentRequests": 5,
    "DryRunSubmissions": false
  }
}
```

- `ApiKey` — long-lived API key. Treat as a secret; do not commit. Local dev usually uses a key with limited scope.
- `MaxConcurrentRequests` — caps the fan-out when fetching `jobPosting.info` for every listed posting.
- `DryRunSubmissions` — see *Dry-run mode* below.

## Fetching Jobs

Ashby first requires you to pull a list of jobs from the `jobPosting.list` endpoint, setting the `"listedOnly": true` flag. You then need to iterate this list and fetch the full job details for each post from the `jobPosting.info` endpoint, passing in the Id.

The `MaxConcurrentRequests` setting governs how many parallel requests can be made at once. Be careful not to flood the API.

## Easy Apply integration

The Easy Apply contract is consumed end-to-end. Three classes do the work:

- **`AshbyApplicationFormBuilder`** turns a fetched `AshbyJobForm` (basic job + `applicationFormDefinition` + `surveyFormDefinitions`) into a generic `ApplicationFormResponse`. Maps every Ashby field type (`String`, `LongText`, `Email`, `Phone`, `Number`, `Boolean`, `Date`, `File`, `ValueSelect`, `MultiValueSelect`, `Location`, `RichText`, `Score`, `EducationHistory`, `SocialLink`) to the matching `controlType`/`dataType` on `ApplicationFieldDto`. CV file uploads are split into a dedicated `cv` section; system fields (`_systemfield_*`) land in the candidate section; everything else groups by Ashby section title. Survey definitions become their own sections, with `questionMetadata.QuestionSetKey = surveyDefinitionId`.
- **`AshbyApplicationSubmissionMapper`** does the reverse: takes a generic `ApplicationSubmitRequest` and produces `AshbyApplicationSubmission { ApplicationForm, Surveys }`. The application-form payload is keyed by Ashby `path`; survey payloads are also submitted by path/name because Ashby's survey endpoint rejects the job-posting form field UUIDs for some survey definitions. Type-specific encoding is handled here — `RichText` becomes `{type:"PlainText", value:"…"}`, `Score` becomes `{score: n}`, `Location` reassembles the country/region/city sub-fields, `EducationHistory` flattens repeatable rows.
- **`AshbyApplicationProviderAdapter`** orchestrates the chain at submission time: `applicationForm.submit` → on success, `application.info` to resolve real `applicationId`/`candidateId` → fan out `surveySubmission.create` per survey. Survey failures are best-effort (logged but don't fail the whole flow).

The form-source side (`Ph.Import.Ats/Ashby/EasyApply/AshbyDirectApplicationFormSource`) calls `IAshbyFormService.GetJobForm` (a single round trip) and serialises the typed `AshbyJobForm` into `RawQuestionnairePayload`. The builder deserialises that back — schema drift surfaces as a deserialization failure rather than ad-hoc JSON walking.

## Submission endpoint choice: `applicationForm.submit`

We use Ashby's [`applicationForm.submit`](https://developers.ashbyhq.com/reference/applicationformsubmit), **not** [`application.create`](https://developers.ashbyhq.com/reference/applicationcreate). The Ashby docs are explicit: *"If you're submitting an application as a job board, use the `applicationForm.submit` endpoint instead."* In practice this matters because:

- `applicationForm.submit` binds 1:1 against the published `applicationFormDefinition` we already render. Field paths/types/required flags align.
- It performs server-side validation (required fields, `ValueSelect` options, format).
- It creates and dedups the candidate atomically from the system-field answers — no separate `candidate.create`.
- It accepts custom screening questions natively in the same `fieldSubmissions` array.
- It accepts resume + cover letter inline via `multipart/form-data` — one round trip, no presigned-URL dance.

`application.create` is the right tool for CRM-style integrations where you already have a `candidateId` — wrong tool for a careers site.

We submit as **`multipart/form-data`** for the standard case. The presigned `file.createFileUploadHandle` path remains available if we hit limits (very large files, async upload UX); not implemented yet.

## Submission flow at runtime

```
applicationForm.submit  → returns { submittedFormInstanceId, blocked? }
  ↓ (only if surveyFormDefinitions returned answers)
application.info        → resolves real applicationId + candidateId from submittedFormInstanceId
  ↓
surveySubmission.create → once per surveyFormDefinition the candidate filled in
                          (keys by path/name, matching applicationForm.submit)
```

Validation errors and "blocked" applications (e.g. duplicate, application limit) come back as `success: false` or `blocked: true` *with HTTP 200*. The adapter maps these to friendly `ApplicationSubmissionException`s with the right error code.

## Dry-run mode

Set `Ashby:DryRunSubmissions = true` in `appsettings.Local.json` to suppress writes during local testing — useful when only a production API key is available and you don't want test applications landing in the live ATS.

```json
"PhCreative": {
  "Ashby": {
    "ApiKey": "...",
    "DryRunSubmissions": true
  }
}
```

When active:

- `GetJobForm` still hits Ashby live, so the form renders against the real published definition.
- `applicationForm.submit`, `application.info`, and `surveySubmission.create` are short-circuited inside `AshbyDryRunFormService`. They return synthetic `dryrun-{guid}` ids and log the would-have-been payloads at `Information` level. A `Warning` fires on first scope to flag that dry-run mode is on.
- The composer **only honours the flag outside production** (`!env.IsProduction()`). A stray `true` committed to a non-local config file cannot suppress real submissions in prod.

The adapter's submit flow is unchanged in dry-run — synthetic ids flow through the survey fan-out the same way real ones would, so dry-run exercises the full code path including the post-submit chain.

## Local testing

1. Configure `Ashby:ApiKey` in `appsettings.Local.json`.
2. Set `Ashby:DryRunSubmissions = true` if you don't want submissions to hit the live ATS.
3. Use the `Ph.EasyApply` dev mock-submission endpoint to generate a candidate payload:
   - `POST /jobsapi/v1/application/dev/mock-submissions/{ashbyJobPostingId}` (see `Ph.EasyApply/README.md`).
   - Returns a generated `ApplicationSubmitRequest` you can post back to `…/dev/mock-submissions/submit`.
4. Watch `umbraco/Logs` (Serilog) — dry-run logs the application-form JSON and survey payloads verbatim.

## Authentication

Use HTTP Basic Auth. API key as the username, password blank:

```bash
curl https://api.ashbyhq.com/application.list \
  -u API_KEY: \
  -H "Accept: application/json; version=1" \
  --request POST \
  --header 'Content-Type: application/json'
```

If your API key is missing the API responds 401; if invalid or deactivated, 403. Everything else is HTTP 200 — check the response body's `success` field.

See https://developers.ashbyhq.com/docs/authentication.

## Fetching all Job Postings

To fetch jobs you first have to fetch all jobs marked as "listed" using:

```bash
POST https://api.ashbyhq.com/jobPosting.list
```
```json
{
  "listedOnly": true
}
```

### Example Response

```json
{
    "results": [
        {
            "applicationDeadline": null,
            "applyLink": "https://jobs.ashbyhq.com/beamery/35668943-1902-4169-a3cc-060587cda813",
            "compensationTierSummary": "£99K – £120K",
            "departmentName": "Engineering",
            "employmentType": "FullTime",
            "externalLink": "https://jobs.ashbyhq.com/beamery/35668943-1902-4169-a3cc-060587cda813",
            "id": "35668943-1902-4169-a3cc-060587cda813",
            "isListed": true,
            "jobId": "16f86198-4043-4899-8a3e-5fcaee55bb4c",
            "locationExternalName": null,
            "locationIds": {
                "primaryLocationId": "9de0d6cb-ea8b-4da1-8f5c-52d2d9823304",
                "secondaryLocationIds": [
                ]
            },
            "locationName": "London, UK",
            "publishedDate": "2026-01-15",
            "shouldDisplayCompensationOnJobBoard": false,
            "teamName": "Engineering",
            "title": "Engineering Manager ",
            "updatedAt": "2026-01-16T10:28:55.250Z",
            "workplaceType": "Hybrid"
        }
    ],
    "success": true
}
```

## Fetching a single Job Posting

To fetch jobs you first have to fetch all jobs marked as "listed" using:

```bash
POST https://api.ashbyhq.com/jobPosting.info
```
```json
{
  "jobPostingId": "12345678-1234-1234-abcd-012345abc123"
}
```

### Example Response

```json
{
    "success": true,
    "results": {
        "id": "35668943-1902-4169-a3cc-060587cda813",
        "title": "Engineering Manager ",
        "descriptionPlain": "plain description",
        "descriptionHtml": "<p>HTML description</p>",
        "descriptionSocial": null,
        "descriptionParts": {
            "descriptionOpening": {
                "html": "<p>xxx</p>",
                "plain": "xxx"
            },
            "descriptionBody": {
                "html": "<p>xxx</p>",
                "plain": "xxx"
            },
            "descriptionClosing": {
                "html": "<p>xxx</p>",
                "plain": "xxx"
            }
        },
        "departmentName": "Engineering",
        "teamName": "Engineering",
        "teamNameHierarchy": [
            "Engineering"
        ],
        "jobId": "16f86198-4043-4899-8a3e-5fcaee55bb4c",
        "locationName": "London, UK",
        "locationIds": {
            "primaryLocationId": "9de0d6cb-ea8b-4da1-8f5c-52d2d9823304",
            "secondaryLocationIds": []
        },
        "workplaceType": "Hybrid",
        "linkedData": {
            "@context": "https://schema.org/",
            "@type": "JobPosting",
            "title": "Engineering Manager ",
            "description": "<p>xxx</p>",
            "directApply": false,
            "identifier": {
                "@type": "PropertyValue",
                "name": "Beamery",
                "value": "35668943-1902-4169-a3cc-060587cda813"
            },
            "datePosted": "2026-01-15",
            "hiringOrganization": {
                "@type": "Organization",
                "name": "Beamery",
                "sameAs": "https://www.beamery.com"
            },
            "jobLocation": {
                "@type": "Place",
                "address": {
                    "@type": "PostalAddress",
                    "addressLocality": "London",
                    "addressRegion": "England",
                    "addressCountry": "United Kingdom"
                }
            },
            "employmentType": "FULL_TIME",
            "baseSalary": {
                "@type": "MonetaryAmount",
                "currency": "GBP",
                "value": {
                    "@type": "QuantitativeValue",
                    "minValue": 99000,
                    "maxValue": 120000,
                    "unitText": "YEAR"
                }
            },
            "jobLocationType": "TELECOMMUTE",
            "applicantLocationRequirements": {
                "@type": "Country",
                "name": "United Kingdom"
            }
        },
        "publishedDate": "2026-01-15",
        "address": {
            "postalAddress": {
                "addressRegion": "England",
                "addressCountry": "United Kingdom",
                "addressLocality": "London"
            }
        },
        "applicationDeadline": null,
        "isRemote": true,
        "employmentType": "FullTime",
        "applicationFormDefinition": {
            "sections": [
                {
                    "fields": [
                        {
                            "isRequired": true,
                            "field": {
                                "id": "08eeea57-b385-4f14-aac3-8cfd021dde3e",
                                "type": "String",
                                "path": "_systemfield_name",
                                "humanReadablePath": "Name",
                                "title": "Full Name",
                                "isNullable": false
                            }
                        },
                        {
                            "isRequired": true,
                            "field": {
                                "id": "851a12c1-7b8b-4ade-b63c-5c2f349987be",
                                "type": "Email",
                                "path": "_systemfield_email",
                                "humanReadablePath": "Email",
                                "title": "Email",
                                "isNullable": false
                            }
                        },
                        {
                            "isRequired": true,
                            "field": {
                                "id": "00c722c6-54ed-4c05-b884-23ffc79d71f7",
                                "type": "Phone",
                                "path": "223fb9ee-349e-42ca-8a19-15ecc836ef27",
                                "humanReadablePath": "",
                                "title": "Contact Number",
                                "isNullable": false
                            }
                        },
                        {
                            "isRequired": true,
                            "field": {
                                "id": "3a7b6189-5ac5-4d5c-bedf-b32af2324fdc",
                                "type": "File",
                                "path": "_systemfield_resume",
                                "humanReadablePath": "Resume",
                                "title": "Profile [Resume or LinkedIn Profile]",
                                "isNullable": false
                            }
                        },
                        {
                            "isRequired": false,
                            "field": {
                                "id": "d96c5395-0890-4683-a3cd-4179e120f40f",
                                "type": "File",
                                "path": "cbfe68c3-9b51-43bb-8193-545dc15ca7ec",
                                "humanReadablePath": "",
                                "title": "Cover Letter",
                                "isNullable": false
                            }
                        },
                        {
                            "isRequired": true,
                            "field": {
                                "id": "c20402fe-9223-4189-a71e-615697c9f6e2",
                                "type": "Location",
                                "path": "_systemfield_location",
                                "humanReadablePath": "Location",
                                "title": "Location",
                                "isNullable": false
                            },
                            "descriptionHtml": "<p>Please list all countries in which you have authority to work <em>without employer sponsorship</em>. </p>",
                            "descriptionPlain": "Please list all countries in which you have authority to work without employer sponsorship."
                        },
                        {
                            "isRequired": true,
                            "field": {
                                "id": "bd1a517f-7742-4410-8cbc-ffe0ba68fc31",
                                "type": "String",
                                "path": "1542767b-edbf-48f5-8479-0a2f0c4e91d2",
                                "humanReadablePath": "",
                                "title": "What is your salary expectation for this role?",
                                "isNullable": false
                            }
                        },
                        {
                            "isRequired": true,
                            "field": {
                                "id": "87edd165-466e-44a4-bf36-202ec2b5ded1",
                                "type": "String",
                                "path": "b8bcd740-c878-4c67-9ab7-793e869e7b77",
                                "humanReadablePath": "",
                                "title": "Do you have the right to work in the UK or do you require employer sponsorship?",
                                "isNullable": false
                            }
                        },
                        {
                            "isRequired": true,
                            "field": {
                                "id": "c7624a99-2128-4048-9cd5-5b298cad4bb0",
                                "type": "String",
                                "path": "32c8f1e4-d615-404d-98cb-dc5ad7caabe6",
                                "humanReadablePath": "",
                                "title": "Are you available to work in Central London 3 days per week?",
                                "isNullable": false
                            },
                            "descriptionHtml": "<p>Please articulate any details here.</p>",
                            "descriptionPlain": "Please articulate any details here."
                        }
                    ]
                },
                {
                    "fields": []
                }
            ]
        },
        "surveyFormDefinitions": [
            {
                "id": "d0920d29-b169-4277-a7b7-f19893f8b9c3",
                "title": "JOB APPLICATION (Diversity Survey) ",
                "isArchived": false,
                "formDefinition": {
                    "sections": [
                        {
                            "title": "Diversity Survey",
                            "descriptionHtml": "<p><em>This optional survey helps us evaluate our diversity and inclusion efforts.  Participation is voluntary and refusal to submit the survey will not affect your job application.  The answers to these questions are not seen on an individualized basis and your submission will only be used to assess our diversity and inclusion efforts.</em></p>",
                            "descriptionPlain": "This optional survey helps us evaluate our diversity and inclusion efforts. Participation is voluntary and refusal to submit the survey will not affect your job application. The answers to these questions are not seen on an individualized basis and your submission will only be used to assess our diversity and inclusion efforts.",
                            "fields": [
                                {
                                    "isRequired": false,
                                    "field": {
                                        "id": "1d1a0be4-8794-4ccb-b010-c155c9d1e547",
                                        "type": "ValueSelect",
                                        "path": "cf0f1bc7-7ce6-4eb3-aebc-b6562141cb68",
                                        "humanReadablePath": "What is your current age?",
                                        "title": "What is your current age?",
                                        "isNullable": false,
                                        "selectableValues": [
                                            {
                                                "label": "Under 21",
                                                "value": "Under 21"
                                            },
                                            {
                                                "label": "22-29",
                                                "value": "22-29"
                                            },
                                            {
                                                "label": "30-39",
                                                "value": "30-39"
                                            },
                                            {
                                                "label": "40-49",
                                                "value": "40-49"
                                            },
                                            {
                                                "label": "50 or older",
                                                "value": "50 or older"
                                            },
                                            {
                                                "label": "I prefer not to answer",
                                                "value": "prefer_not_to_answer"
                                            }
                                        ]
                                    }
                                },
                                {
                                    "isRequired": false,
                                    "field": {
                                        "id": "72ca7bd6-5428-4259-a0a7-2461638bf329",
                                        "type": "ValueSelect",
                                        "path": "8d7dcc65-3a0b-476a-b679-574b869780bb",
                                        "humanReadablePath": "What is your gender identity?",
                                        "title": "What is your gender identity?",
                                        "isNullable": false,
                                        "selectableValues": [
                                            {
                                                "label": "Male",
                                                "value": "Male"
                                            },
                                            {
                                                "label": "Female",
                                                "value": "Female"
                                            },
                                            {
                                                "label": "Non-Binary",
                                                "value": "non_binary"
                                            },
                                            {
                                                "label": "Another Gender Identity",
                                                "value": "another_identity"
                                            },
                                            {
                                                "label": "I prefer not to answer",
                                                "value": "prefer_not_to_answer"
                                            }
                                        ]
                                    }
                                },
                                {
                                    "isRequired": false,
                                    "field": {
                                        "id": "511fc3bc-1121-4dfd-a5f5-acafc4e964c8",
                                        "type": "ValueSelect",
                                        "path": "0a90dc7e-908c-449f-9151-95612d844b10",
                                        "humanReadablePath": "Do you identify as transgender?",
                                        "title": "Do you identify as transgender?",
                                        "isNullable": false,
                                        "selectableValues": [
                                            {
                                                "label": "Yes",
                                                "value": "yes"
                                            },
                                            {
                                                "label": "No",
                                                "value": "no"
                                            },
                                            {
                                                "label": "I prefer not to answer",
                                                "value": "prefer_not_to_answer"
                                            }
                                        ]
                                    }
                                },
                                {
                                    "isRequired": false,
                                    "field": {
                                        "id": "bbd6f56e-2420-4609-84f9-5e5cddc0d738",
                                        "type": "MultiValueSelect",
                                        "path": "a63b6f87-d090-40f0-a462-bf5bb03f5e45",
                                        "humanReadablePath": "How do you identify your sexual orientation? Please select all that apply.",
                                        "title": "How do you identify your sexual orientation? Please select all that apply.",
                                        "isNullable": false,
                                        "selectableValues": [
                                            {
                                                "label": "Bisexual",
                                                "value": "bisexual"
                                            },
                                            {
                                                "label": "Lesbian",
                                                "value": "lesbian"
                                            },
                                            {
                                                "label": "Gay",
                                                "value": "gay"
                                            },
                                            {
                                                "label": "Queer",
                                                "value": "queer"
                                            },
                                            {
                                                "label": "Heterosexual / straight",
                                                "value": "heterosexual"
                                            },
                                            {
                                                "label": "Other",
                                                "value": "other"
                                            },
                                            {
                                                "label": "I prefer not to answer",
                                                "value": "prefer_not_to_answer"
                                            }
                                        ]
                                    }
                                },
                                {
                                    "isRequired": false,
                                    "field": {
                                        "id": "ca19343d-31f2-490b-beea-db41043d1cf2",
                                        "type": "MultiValueSelect",
                                        "path": "a76e67f9-eeb8-4d06-a9a5-b1596a9726e7",
                                        "humanReadablePath": "Which of the following communities do you belong to? Please select all that apply.",
                                        "title": "Which of the following communities do you belong to? Please select all that apply.",
                                        "isNullable": false,
                                        "selectableValues": [
                                            {
                                                "label": "Person with disability",
                                                "value": "disability"
                                            },
                                            {
                                                "label": "Neurodiverse",
                                                "value": "neurodiverse"
                                            },
                                            {
                                                "label": "Veteran",
                                                "value": "veteran"
                                            },
                                            {
                                                "label": "Parent",
                                                "value": "parent"
                                            },
                                            {
                                                "label": "Refugee or immigrant",
                                                "value": "refugee_or_immigrant"
                                            },
                                            {
                                                "label": "None of the above",
                                                "value": "none"
                                            },
                                            {
                                                "label": "I prefer not to answer",
                                                "value": "prefer_not_to_answer"
                                            }
                                        ]
                                    }
                                }
                            ]
                        }
                    ]
                },
                "surveyType": "Diversity"
            },
            {
                "id": "334ed914-321f-412e-ab2d-265bbb591659",
                "title": "Untitled",
                "isArchived": false,
                "formDefinition": {
                    "sections": [
                        {
                            "fields": [
                                {
                                    "isRequired": false,
                                    "field": {
                                        "id": "295d0312-4ed6-42b2-b662-6e4f42817432",
                                        "type": "MultiValueSelect",
                                        "path": "_systemfield_data_consent_ack",
                                        "humanReadablePath": "Future Contact Consent",
                                        "title": "",
                                        "isNullable": false,
                                        "selectableValues": [
                                            {
                                                "label": "I agree",
                                                "value": "data_consent_ack"
                                            }
                                        ]
                                    },
                                    "descriptionHtml": "<p>By clicking the \"I agree\" button, you agree for Beamery to process your data in accordance with the <a target=\"_blank\" rel=\"noopener noreferrer nofollow\" href=\"https://beamery.com/privacy-policy/\">Beamery Privacy Policy</a>.</p><p><em>Note: The consent period lasts for 2 years </em></p>",
                                    "descriptionPlain": "By clicking the \"I agree\" button, you agree for Beamery to process your data in accordance with the Beamery Privacy Policy https://beamery.com/privacy-policy/.\n\nNote: The consent period lasts for 2 years"
                                }
                            ]
                        }
                    ]
                },
                "surveyType": "CandidateDataConsent"
            }
        ],
        "isListed": true,
        "suppressDescriptionOpening": false,
        "suppressDescriptionClosing": false,
        "externalLink": "https://jobs.ashbyhq.com/beamery/35668943-1902-4169-a3cc-060587cda813",
        "applyLink": "https://jobs.ashbyhq.com/beamery/35668943-1902-4169-a3cc-060587cda813",
        "compensation": {
            "compensationTierSummary": "£99K – £120K",
            "summaryComponents": [
                {
                    "compensationType": "Salary",
                    "interval": "1 YEAR",
                    "currencyCode": "GBP",
                    "minValue": 99000,
                    "maxValue": 120000,
                    "summary": "£99K – £120K"
                }
            ],
            "compensationTiers": [
                {
                    "id": "ae5b38e3-6f62-48be-ad03-b1939e5bed73",
                    "tierSummary": "£99K – £120K",
                    "title": "Eng-5-UK",
                    "additionalInformation": null,
                    "components": [
                        {
                            "id": "7c875fe0-d782-4195-bcdf-d0750ed46bb7",
                            "summary": "£99K – £120K",
                            "compensationType": "Salary",
                            "interval": "1 YEAR",
                            "currencyCode": "GBP",
                            "minValue": 99000,
                            "maxValue": 120000
                        }
                    ]
                }
            ],
            "shouldDisplayCompensation": true
        },
        "updatedAt": "2026-01-16T10:28:55.250Z"
    }
}
```

https://developers.ashbyhq.com/reference/jobinfo

## Survey Questions

See https://docs.ashbyhq.com/example-survey-questions

## To Fetch all Jobs

You need to first fetch all job postings and then loop around to fetch the full details. This should be done in an efficient way, in async batches that don't hit API limits.

