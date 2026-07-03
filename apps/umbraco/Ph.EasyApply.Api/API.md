# Easy Apply API

Front-end integration guide for the Easy Apply API.

This document is written for front-end developers consuming the API from a careers site front end. It is framework-agnostic by default, with a few small notes for `Next.js` where request headers, cookies, or file handling commonly trip people up.

## Scope

- Production-facing Easy Apply endpoints under `/jobsapi/v1/application/...`
- Production-facing CV parsing endpoints under `/jobsapi/v1/parse/...`
- The optional CRM candidate endpoint
- Front-end behavior implied by the returned form contract

Development-only mock endpoints are documented separately in [API.Dev.md](./API.Dev.md).

## Base URLs

Easy Apply exposes two public route roots:

- Application routes: `/jobsapi/v1/application`
- CV parsing routes: `/jobsapi/v1/parse`

Examples in this document use `https://{host}` as the site origin.

## Swagger

Swagger documentation is available when [running the backend project locally](https://localhost:44377/swagger/index.html?urls.primaryName=HD+Application+API+1.0). Select "HD Application API" from the definition dropdown.

## Recommended Front-End Flow

The typical integration order is:

1. Call `GET /jobsapi/v1/application/antiforgerytoken` if the form contract says antiforgery is required.
2. Call `GET /jobsapi/v1/application/forms/{jobId}` to fetch the full form contract for the selected job.
3. Use the form contract to render fields, sections, visibility rules, steps, and lookup-backed inputs.
4. Call lookup and validation endpoints only when the returned form metadata tells you to.
5. Optionally call a CV parsing endpoint if the implementation has `Features:CVParsing` enabled.
6. Submit the candidate payload to `POST /jobsapi/v1/application/submissions`.
7. Optionally call `POST /jobsapi/v1/application/crm/candidates` if your implementation uses the CRM flow.
8. Use the submission response plus `successPageContent` to drive the thank-you experience.

## Form Rendering Overview

At a high level, front ends should treat the form response as a runtime rendering contract rather than as a loose data source for a hardcoded UI.

The main rendering steps are:

1. Fetch the latest form contract for the job and keep the returned `formId`, `job`, `introContent`, `security`, `operations`, `dataSources`, and `sections`.
2. Build the visible section list from `sections[]`, filtering out anything that is not `enabled` or is hidden by current `visibility` rules.
3. If sections include `step` metadata, sort them by `step.order` and use that to build the step flow instead of hardcoding page order.
4. For each visible section, render its `elements[]` using each field’s `controlType`, `dataType`, labels, defaults, validation, and visibility rules.
5. For repeatable sections, use `groupType` and `repeatableConfig` to let the candidate add or remove rows while keeping the same field schema for each row.
6. For select-like fields, render inline `options` when present and resolve `dataSourceRef` through `dataSources` and `operations` when options are lookup-backed.
7. Re-evaluate visibility, dependent lookups, and API validation whenever relevant field values change so the rendered form stays in sync with the contract.
8. Keep client state keyed by the contract’s stable field and section names so submission can preserve `fieldId`, `name`, `questionMetadata`, and repeatable structure correctly.
9. On submit, serialize only the active rendered values/files into the generic submission payload and use `successPageContent` plus the submit response to drive the completion experience.

Practical rule:

- the front end should not assume a fixed section list, fixed question set, fixed lookup endpoint, or fixed step order for a provider; those should all come from the live form contract

## Headers, Cookies, and Localization

### `Accept-Language`

Several Easy Apply endpoints accept `Accept-Language` and may return localized labels, help text, or provider-backed values.

Use the same locale consistently for:

- form retrieval
- lookups
- validation
- status checks
- submissions
- CV parsing when language hints matter

Example:

```http
Accept-Language: en-GB
```

`Next.js` note:

- If the API call is made from a route handler or server action, forward the incoming request locale rather than hardcoding one.
- If you render on the server and later continue on the client, keep the same locale to avoid a mismatch between rendered labels and live lookup results.

### Antiforgery

Protected POST endpoints can require antiforgery validation at runtime. These use the standard [Microsoft ASP.NET anitforgery tokens](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-8.0). These are designed to prevent cross-site forgery (XSRF/CSRF) attacks and to validate that submissions originated from the client that requested the form.

The source of truth is the form contract:

```json
{
  "security": {
    "antiForgery": {
      "required": true,
      "headerName": "RequestVerificationToken",
      "tokenMode": "provided"
    }
  }
}
```

When `required` is `true`:

1. Call `GET /jobsapi/v1/application/antiforgerytoken`
2. Preserve the response cookie set by the server
3. Send the returned token in the configured header on protected requests

Example header:

```http
RequestVerificationToken: {token}
```

`Next.js` note:

- If you call the API from the browser, `fetch(..., { credentials: "include" })` is usually required so the antiforgery cookie is stored and sent back.
- If you call it from a server-side route handler, preserve both the `Set-Cookie` response and the token value, then forward the cookie and header together on later protected calls.
- Read more on [Microsoft Learn - JavaScript, AJAX, and SPAs](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-8.0#javascript-ajax-and-spas).

## Error Contract

Easy Apply uses `ProblemDetails` or `ValidationProblemDetails` for failures.

### Common fields:

```json
{
  "type": "about:blank",
  "title": "Invalid request",
  "status": 400,
  "detail": "The application payload is missing required fields or contains invalid data.",
  "instance": "/jobsapi/v1/application/submissions"
}
```

Submission and validation failures can also include stable extensions:

- `code`: Easy Apply error code such as `InvalidRequest`, `AlreadyApplied`, `CandidateCreationFailed`, or `UpstreamSubmitFailed`
- `errors`: field-level errors keyed by request field name
- `upstreamStatus`: downstream ATS status code where relevant

### Example validation/submission error:

```json
{
  "title": "Submission failed",
  "status": 409,
  "detail": "The candidate has already applied for this job.",
  "instance": "/jobsapi/v1/application/submissions",
  "code": "AlreadyApplied",
  "errors": {
    "candidateId": [
      "A candidateId is required for this provider."
    ]
  },
  "upstreamStatus": 409
}
```

### Job not found:

When `GET /jobsapi/v1/application/forms/{jobId}` cannot resolve the job, the API returns `404 Not Found` with CMS-managed not-found copy from the configured Umbraco application page:

```json
{
  "title": "Not found",
  "status": 404,
  "detail": "The requested job could not be found.",
  "instance": "/jobsapi/v1/application/forms/unknown-job",
  "jobNotFoundContent": {
    "heading": "Job Not Found",
    "messageHtml": "<p>This job is no longer available.</p>"
  }
}
```

When antiforgery validation fails, the API returns:

```json
{
  "title": "Session Expired",
  "status": 400,
  "detail": "Your security session has expired. Please refresh the page and try again."
}
```

## Form Contract Basics

`GET /forms/{jobId}` returns the full contract the front end should render. Important top-level areas are:

- `job`: minimal job display data (just the key fields)
- `successPageContent`: thank-you page route/content metadata when configured
- `introContent`: CMS-managed introductory heading and HTML copy for the form page
- `features`: feature flags exposed to the UI
- `security`: antiforgery instructions
- `operations`: named API operations used by lookups and validation
- `dataSources`: option providers for select-like fields
- `sections`: the rendered form structure

### Example response excerpt:

```json
{
  "schemaVersion": "1.0.0",
  "formType": "jobApplication",
  "formId": "workday-456",
  "provider": "workday",
  "locale": "en-GB",
  "job": {
    "jobId": "456",
    "jobReference": "WD-456",
    "jobTitle": "Engineer",
    "locationText": "London"
  },
  "successPageContent": {
    "id": "7a6a86b7-61b8-476e-bc3b-76bd9cdee8bd",
    "name": "Completed",
    "contentType": "applicationCompleted",
    "route": {
      "path": "/en/jobs/apply-workday/completed/"
    }
  },
  "introContent": {
    "heading": "Apply for this role",
    "contentHtml": "<p>Complete the form below to submit your application.</p>"
  },
  "security": {
    "antiForgery": {
      "required": true,
      "headerName": "RequestVerificationToken",
      "tokenMode": "provided"
    }
  },
  "operations": {
    "lookupRegions": {
      "method": "POST",
      "url": "/jobsapi/v1/application/lookups/regions",
      "enabled": true,
      "description": "Loads region options for the selected country."
    }
  },
  "dataSources": {
    "regions": {
      "sourceMode": "lookup",
      "transport": {
        "operationRef": "lookupRegions",
        "queryParams": [
          {
            "name": "countryCode",
            "source": "field",
            "fieldId": "country"
          }
        ]
      },
      "mapping": {
        "valueField": "value",
        "labelField": "label"
      },
      "cache": false,
      "options": []
    }
  },
  "sections": [
    {
      "id": "candidate",
      "heading": "Candidate",
      "groupType": "standard",
      "elements": [
        {
          "id": "firstName",
          "name": "firstName",
          "controlType": "text",
          "dataType": "string",
          "label": "First name",
          "required": true
        }
      ]
    }
  ]
}
```

## Field Contract Reference

Fields are returned in `sections[].elements[]`. The following example shows the full field shape the front end should expect:

```json
{
  "id": "city",
  "name": "city",
  "fieldCategory": "core",
  "controlType": "text",
  "dataType": "string",
  "label": "City of Residence",
  "required": false,
  "defaultValue": null,
  "placeholder": null,
  "maxLength": 50,
  "autocomplete": "address-level2",
  "helpText": null,
  "descriptionHtml": null,
  "questionMetadata": null,
  "options": [],
  "dataSourceRef": null,
  "validation": {
    "required": false,
    "pattern": null,
    "minLength": null,
    "maxLength": 50,
    "message": null
  },
  "apiValidation": null,
  "visibility": null,
  "uiHints": null,
  "fileSettings": null
}
```

### Field properties

| Property | Meaning |
| --- | --- |
| `id` | Stable field identifier used by rendering, conditional logic, and submission mapping. Preserve it exactly. |
| `name` | Submitted field name. This should be echoed back in `values[]` or `files[]` when the application is submitted. |
| `fieldCategory` | Logical grouping for the field, typically `core`, `system`, or `atsSpecific`. Treat unfamiliar values as provider-defined metadata rather than an error. |
| `controlType` | The UI control to render, such as `text`, `dropdown`, `checkbox`, `radioGroup`, `textarea`, `file`, or `hidden`. |
| `dataType` | The expected value shape, such as `string`, `date`, or `file`. Use it alongside `controlType` when choosing parsing and submission behavior. |
| `label` | Candidate-facing label for the field. It may be null for hidden or purely system-managed inputs. |
| `required` | High-level required flag for the field. Front ends should still respect `validation.required` when validation metadata is present. |
| `defaultValue` | Initial field value when the form should start pre-populated. `null` means no explicit default was supplied. |
| `placeholder` | Placeholder text for empty inputs. `null` means the API is not asking for one. |
| `maxLength` | Convenience copy of the field’s maximum text length when one applies. `null` means no specific text-length cap was exposed here. |
| `autocomplete` | Browser autocomplete hint, for example `given-name`, `email`, or `address-level2`. `null` means no hint was provided. |
| `helpText` | Short helper copy that can be shown near the field. This is plain text rather than rich HTML. |
| `descriptionHtml` | Rich HTML guidance for the field. Treat it as CMS-authored / back-end-authored HTML, not plain text. |
| `questionMetadata` | Provider metadata used to map the generic field back to the original ATS question. Echo it back on submit when present. |
| `options` | Inline selectable options for radio, checkbox-group, dropdown, or multiselect controls. Prefer these values first when this array is populated. |
| `dataSourceRef` | Key into the top-level `dataSources` dictionary for lookup-backed options. Use this when options are loaded dynamically rather than supplied inline. |
| `validation` | Browser-friendly validation rules the client should enforce locally. `null` means no explicit local rule set was provided. |
| `apiValidation` | API-backed validation metadata for fields that must call the back end to validate. `null` means client-side validation is sufficient or no remote validator is configured. |
| `visibility` | Conditional rendering rules for the field. `null` means the field is always eligible to render. |
| `uiHints` | Optional strongly-typed UI rendering hints. `null` when no hints apply. See the UI hints reference below for the fields the contract publishes. The contract intentionally does not carry ATS-side submission state (field ids, payload wraps, payload stages) — that stays private to the back end. |
| `fileSettings` | File-upload rules for `file` controls, including accepted types and limits. `null` for non-file fields is expected. |

## Section Contract Reference

Sections are returned in `sections[]`. Each section tells the front end how to group fields, whether the section is enabled, whether it participates in a step flow, and whether it can repeat.

Example:

```json
{
  "id": "workExperience",
  "heading": "Work experience",
  "text": "Add your recent work history.",
  "enabled": true,
  "step": {
    "order": 30,
    "optional": true,
    "removeIfEmpty": false
  },
  "visibility": null,
  "groupType": "repeatable",
  "repeatableConfig": {
    "minEntries": 0,
    "maxEntries": 20,
    "atLeastOneRequired": false,
    "addButtonText": "Add work experience",
    "removeButtonText": "Remove work experience"
  },
  "elements": []
}
```

| Property | Meaning |
| --- | --- |
| `id` | Stable section identifier. This is also important for repeatable submission naming. |
| `heading` | Candidate-facing section heading. |
| `text` | Optional plain-text intro copy for the section. |
| `descriptionHtml` | Optional rich HTML intro or help content for the section. |
| `enabled` | When `false`, the section should not be rendered. |
| `step` | Optional step-flow metadata. When present, the section participates in ordered multi-step rendering. |
| `visibility` | Optional conditional rendering rules for the whole section. |
| `groupType` | Section rendering mode, typically `standard` or `repeatable`. |
| `repeatableConfig` | Add/remove rules for repeatable sections. `null` is expected for standard sections. |
| `elements` | The fields contained inside the section. |

### Rendering Repeatable Sections

When `groupType` is `repeatable`, the section represents a collection of entries that share the same field schema.

Use `repeatableConfig` as follows:

| Property | Meaning |
| --- | --- |
| `minEntries` | Minimum number of rows the UI should keep available. |
| `maxEntries` | Maximum number of rows the candidate can add. `null` means no explicit maximum was surfaced. |
| `atLeastOneRequired` | Whether the candidate must provide at least one populated row before submission. |
| `addButtonText` | Candidate-facing label for the add-row action. |
| `removeButtonText` | Candidate-facing label for the remove-row action. |

Recommended front-end behavior:

1. Start with `minEntries` rows, or one empty row when your UX needs a visible starting point and the contract implies repeatable entry.
2. Render each row using the same `elements` field schema.
3. Disable or hide the add action when `maxEntries` is reached.
4. When a row is removed, remove its rendered values and reindex the remaining rows before submit if you use indexed flat names.
5. If `atLeastOneRequired` is `true`, block submit when every row is empty or removed.

### Rendering Multi-Step Sections

When `step` is present, front ends can build a step flow from the section metadata rather than from a hardcoded page order.

Use `step` as follows:

| Property | Meaning |
| --- | --- |
| `order` | Sort order for the step sequence. Lower numbers should appear earlier. |
| `optional` | Whether the step can be skipped in the UI. |
| `removeIfEmpty` | Whether an empty step can be omitted from the active step flow when nothing in the section needs to be shown or collected. |

Recommended front-end behavior:

- Build the visible step list from sections that are both `enabled` and currently visible after evaluating `visibility`.
- Sort step-enabled sections by `step.order`.
- If a section becomes hidden, remove it from the active step flow and clear values when `visibility.onHide` requires that.
- Treat `optional` as a UX hint for skip/continue behavior, not as a replacement for field-level validation rules.
- Treat `removeIfEmpty` as permission to collapse steps that have no active rows, no active fields, or no meaningful content after visibility rules are applied.

### Visibility Reevaluation Rules

Visibility should be re-evaluated whenever:

- the form first loads
- a field value changes
- a lookup refresh changes available values that affect dependent fields
- a repeatable row is added or removed
- a feature flag or server-provided section/field state changes after refetching the form

When a field or section becomes hidden:

- do not render it
- do not require it for client-side validation while hidden
- if `onHide` indicates the value should be cleared, remove the current value from client state before submit
- omit hidden file uploads and hidden scalar answers from the final submission payload once cleared

## Operations and Data Sources Reference

The top-level `operations` and `dataSources` dictionaries tell the front end how to call remote endpoints without hardcoding provider-specific URLs or request rules.

### `operations`

Each entry in `operations` is a named callable endpoint.

| Property | Meaning |
| --- | --- |
| `method` | HTTP verb to use when calling the operation. |
| `url` | Endpoint URL to call. Treat this as the runtime source of truth instead of constructing URLs manually. |
| `enabled` | Whether the operation is currently usable. If `false`, the front end should not call it. |
| `description` | Optional human-readable description of what the operation does. |

### `dataSources`

Each entry in `dataSources` describes how a field should obtain selectable options.

| Property | Meaning |
| --- | --- |
| `sourceMode` | High-level source behavior, for example static/list-style options, lookup-backed options, or search-backed options. |
| `transport` | Remote request metadata for sources that must call an API. |
| `mapping` | Response mapping for option value and label fields. |
| `cache` | Whether the source can be reused for the same parameter set during the current form session. |
| `search` | Search behavior such as `minChars` for search-backed sources. |
| `options` | Inline options supplied directly on the data source. |

Practical rule:

- if a field already has inline `options`, render them immediately
- if the source also has remote `transport`, use that to refresh options when the contract implies a lookup/search flow
- if `operations[{operationRef}].enabled` is `false`, do not call the endpoint and treat the source as unavailable

### `queryParams`

`queryParams` entries describe how to build remote lookup or validation requests from current form state.

| Property | Meaning |
| --- | --- |
| `name` | Name of the parameter expected by the remote endpoint. |
| `source` | Where the value should come from, such as the current field, another field, or the active search term. |
| `fieldId` | Referenced field id when `source` depends on another field value. |
| `contextKey` | Optional extra context key when the value should be taken from broader client state rather than a rendered field. |

Common `source` values:

- `field`: read another field value identified by `fieldId`
- `self`: read the current field value that is being validated
- `searchTerm`: read the active free-text lookup term

If a `contextKey` is present:

- treat it as a client-side context lookup key supplied by the current form/session state
- only send it when your application actually has a value for that context
- do not invent fallback values that were not supplied by the user or by the current runtime context

### `validation`

`validation` contains local validation rules the front end can apply without another API call.

| Property | Meaning |
| --- | --- |
| `required` | Whether the field must have a value to pass validation. |
| `pattern` | Regular expression pattern the entered value should match. `null` means no regex rule applies. |
| `minLength` | Minimum allowed text length. `null` means no minimum length was provided. |
| `maxLength` | Maximum allowed text length. `null` means no maximum length was provided in the validation object. |
| `message` | Validation message the UI may display when a local rule fails. `null` means the client should use its default messaging. |

### `questionMetadata`

`questionMetadata` should be treated as submit-time mapping data rather than as UI copy.

| Property | Meaning |
| --- | --- |
| `questionKey` | Provider question identifier used to map the generic answer back to the ATS. |
| `questionSetKey` | Provider question group or set identifier when the ATS organizes questions into collections. |
| `questionType` | Provider question type, such as a single-select or multi-select screening question. |
| `questionOrder` | Provider-defined ordering value when the ATS requires answers to be associated with an original order. |
| `optionKey` | Provider option identifier for a specific answer choice. Most commonly used on `options[].questionMetadata`. |
| `displayOrder` | Numeric ordering value when the provider includes one for questions or options. |

### `options`

Each entry in `options` uses the `ApplicationOptionDto` shape:

| Property | Meaning |
| --- | --- |
| `value` | Submitted value for the option. |
| `label` | Candidate-facing label for the option. |
| `questionMetadata` | Optional provider metadata for that specific option. Echo it back when the selected answer needs ATS-specific mapping. |

### `visibility`

`visibility` controls whether a field or section should render at runtime.

| Property | Meaning |
| --- | --- |
| `all` | Every rule in this collection must pass for the field or section to remain visible. |
| `any` | At least one rule in this collection must pass when the contract uses OR-style visibility logic. |
| `onHide` | Optional client action to apply when the field or section becomes hidden, for example clearing the value. |

Each entry in `all` or `any` uses the following rule shape:

| Property | Meaning |
| --- | --- |
| `type` | Rule type such as `featureFlag`, `fieldValue`, or `fieldHasAnyValue`. |
| `flag` | Feature flag key used by `featureFlag` rules. |
| `fieldId` | Referenced field identifier for field-based visibility rules. |
| `operator` | Comparison operator for value-based rules, such as `equals`, `notEquals`, `in`, or `notIn`. |
| `value` | Single comparison value used by operators such as `equals` or `notEquals`. |
| `values` | Multiple comparison values used by operators such as `in` or `notIn`. |

### `apiValidation`

`apiValidation` describes remote validation the client may need to call during blur, submit, or both.

| Property | Meaning |
| --- | --- |
| `enabled` | Whether API validation is active for this field. |
| `operationRef` | Key into the top-level `operations` dictionary that resolves to the validation endpoint. |
| `mode` | When to trigger validation, for example `submit` or `blurAndSubmit`. Treat unfamiliar values as provider-defined but still operational. |
| `request` | Request-shaping metadata for the validation call. |
| `response` | Response-mapping metadata for reading the validation result. |

`request` uses the following shape:

| Property | Meaning |
| --- | --- |
| `queryParams` | Parameter mappings used to build the validation request from the current field value, related field values, or other contract context. |

`response` uses the following shape:

| Property | Meaning |
| --- | --- |
| `validField` | Name of the response field that contains the validation success flag. |
| `messageField` | Name of the response field that contains the validation message to display. |

### `uiHints`

`uiHints` is an optional strongly-typed bag of client-side UI rendering hints. It is `null` when no hints apply. The contract intentionally keeps ATS-side submission state (field ids, payload wraps, payload stages) off the wire — those are private to the back-end submission mappers.

| Property | Meaning |
| --- | --- |
| `inputMode` | Mobile virtual-keyboard hint, e.g. `numeric`. Maps to the HTML `inputmode` attribute on the rendered input. |
| `isSurveyField` | `true` when the field is part of a survey / voluntary-disclosure block (Ashby EEOC questions). Front ends may render these differently from required core fields. |
| `valueResolver` | Identifies a client-side value resolver. When set, the front end resolves the field value from client state rather than user input. Currently the only published resolver is `sessionReferrerToken` (Greenhouse referrer tracking). |
| `storageType` | For value-resolver fields: where to read the stored value from. Currently only `sessionStorage` is published. |
| `storageKey` | For value-resolver fields: the storage key the client should read. |
| `propertyName` | For value-resolver fields: when the stored value is a JSON object, the property within that object to extract. |
| `fallbackValue` | Default submitted value used when the resolver yields no value, or as the default value for hidden fields. The mock submission generator also reads this for hidden fields during dev autofill. |

### `fileSettings`

`fileSettings` is only populated for file-based fields.

| Property | Meaning |
| --- | --- |
| `acceptedExtensions` | Allowed filename extensions, such as `.pdf` or `.docx`. |
| `acceptedMimeTypes` | Allowed MIME types for upload validation. |
| `maxFileSizeMb` | Maximum allowed file size in megabytes. `null` means no specific file-size cap was surfaced here. |
| `maxFiles` | Maximum number of files the field accepts. `null` means no explicit file-count limit was supplied. |
| `inputMode` | How the field should collect input, for example `file` or `fileOrText`. |
| `parseEnabled` | Whether uploaded files may also participate in CV parsing flows. |
| `saveInDraft` | Whether the field can be preserved in draft state when drafts are supported. |
| `saveAsLastUsed` | Whether the uploaded file can be reused as the candidate’s last-used file for convenience flows. |

Part of the Easy Apply form contract is driven by Umbraco content rather than by the ATS itself. That means some labels, explanatory copy, alerts, and section toggles can change through CMS editing without a code deployment.

In practice, the API response is a merge of:

- provider/ATS-driven structure, questions, and submission rules
- Umbraco-managed presentation content and selected section enable/disable flags

## Umbraco-Managed Content

### What editors can usually change in Umbraco

At the application page level, editors can typically control:

- intro heading and body copy
- job-not-found heading and message
- section headings
- section intro copy / rich text
- already-applied alert and copy
- CRM consent copy
- data protection heading, copy, and consent label
- the child `Application Completed` page used for the success route

Those values are then surfaced in the form contract returned by `GET /jobsapi/v1/application/forms/{jobId}`.

### Common sections with CMS-managed heading/copy

The following section ids are backed by Umbraco-managed content:

- `candidate`
- `cv`
- `screening`
- `socialLinks`
- `voluntaryDisclosures`
- `dataProtection`
- `educationExperience`
- `workExperience`

For Workday implementations, Umbraco can also provide content for:

- `languageSkills`
- `skills`

### How enable/disable flags appear

Some sections also have Umbraco booleans that control whether the section should be enabled in the returned contract. These appear as `enabled` on the section data the front end receives.

Common examples include:

- `socialLinks`
- `dataProtection`
- `educationExperience`
- `workExperience`
- `languageSkills` for Workday
- `skills` for Workday

Example:

```json
{
  "id": "workExperience",
  "heading": "Employment History",
  "descriptionHtml": "<p>Please include your recent experience.</p>",
  "enabled": false
}
```

Front-end guidance:

- Treat `enabled: false` as a signal not to render that section.
- Do not assume a section should appear just because your UI has a component for it.
- Prefer the API response over any hardcoded provider-specific section list.

### How headings and copy surface in the response

Umbraco-managed section content commonly appears via:

- `heading`
- `descriptionHtml`
- `enabled`

Example:

```json
{
  "id": "candidate",
  "heading": "Your Personal Information",
  "descriptionHtml": "<p>Please complete your core contact details.</p>",
  "enabled": true
}
```

`descriptionHtml` is rich text from Umbraco, so front ends should treat it as CMS-authored HTML rather than plain text.

### Success page route from Umbraco

The thank-you route is also CMS-managed.

If the application page has a published child `Application Completed` page, the form response can include:

- `successPageContent.route.path`
- culture-specific routes in `successPageContent.cultures`

This allows the front end to redirect to the correct localized success page without hardcoding that URL.

### Practical rule

Not every field in the form is editor-controlled. ATS adapters still decide many questions, options, and validation rules. The safest front-end approach is:

1. Treat the API response as the runtime source of truth
2. Render only the sections and fields returned
3. Respect `enabled`, `visibility`, and `successPageContent` rather than assuming fixed provider behavior

# Endpoints

All the API endpoints.

## Get Antiforgery Token

`GET /jobsapi/v1/application/antiforgerytoken`

Returns the antiforgery token used by protected POST endpoints.

Use this when:

- the form contract says `security.antiForgery.required` is `true`
- you are about to call `lookups`, `validation`, `submissions`, `parse/cv`, `parse/cvbase64`, or `crm/candidates`

### Request example:

```bash
curl -i "https://{host}/jobsapi/v1/application/antiforgerytoken"
```

### Success response:

```json
{
  "token": "CfDJ8A1..."
}
```

Status behavior:

- `200 OK` on success

## Front-End Lookup Flow

Lookup-backed inputs are driven by three parts of the form contract working together:

- `sections[].elements[].dataSourceRef` tells you that a field gets its options from a top-level data source
- `dataSources[{key}]` tells you how that source behaves and which request parameters it needs
- `operations[{operationRef}]` tells you which API endpoint to call

At runtime, the front end should treat the form contract as the source of truth instead of hardcoding lookup URLs or provider-specific rules.

### When to call a lookup

Call a lookup endpoint when all of the following are true:

- the field has a `dataSourceRef`
- the referenced entry exists in `dataSources`
- the data source exposes a `transport.operationRef`

In practice:

- if `options` on the field are already populated, render those first
- if the data source is lookup-backed, call the configured lookup endpoint to load or refresh options
- if the data source has `search.minChars`, wait until the user has entered enough characters before calling it

### How to resolve the endpoint

Example contract excerpt:

```json
{
  "operations": {
    "lookupRegions": {
      "method": "POST",
      "url": "/jobsapi/v1/application/lookups/regions",
      "enabled": true
    }
  },
  "dataSources": {
    "regions": {
      "sourceMode": "lookup",
      "transport": {
        "operationRef": "lookupRegions",
        "queryParams": [
          {
            "name": "countryCode",
            "source": "field",
            "fieldId": "country"
          }
        ]
      },
      "mapping": {
        "valueField": "value",
        "labelField": "label"
      },
      "cache": false,
      "options": []
    }
  }
}
```

Front-end steps:

1. Read the field’s `dataSourceRef`, for example `regions`.
2. Resolve `dataSources["regions"]`.
3. Read `transport.operationRef`, for example `lookupRegions`.
4. Resolve `operations["lookupRegions"]`.
5. Call the operation’s `url` using the operation’s `method`.

For the public Easy Apply API today, lookups are exposed as:

- `POST /jobsapi/v1/application/lookups/{sourceKey}`

The `sourceKey` in the route should match the key used in the contract’s `dataSources` collection.

### Lookup request body shape

Lookup requests use this body shape:

```json
{
  "jobId": "r0019205",
  "searchTerm": null,
  "parameters": {
    "countryCode": "GB"
  }
}
```

Fields:

| Property | Meaning |
| --- | --- |
| `jobId` | Current job id from the form contract. Include it so provider adapters can resolve job-specific lookup behavior. |
| `searchTerm` | Free-text lookup term for searchable sources, such as school pickers. Use `null` or omit when the lookup is not search-driven. |
| `parameters` | Name/value dictionary built from the data source `queryParams` contract. This is where dependent field values are passed. |

### How to build `parameters` from `queryParams`

Each `queryParams` entry tells the front end where a lookup parameter value should come from.

Common patterns:

- `source: "field"` means read the current value of another field identified by `fieldId`
- `source: "searchTerm"` means pass the user’s typed search term in the request `searchTerm`

Example:

```json
"queryParams": [
  { "name": "countryCode", "source": "field", "fieldId": "country" }
]
```

This means:

- look up the current value of the `country` field
- send it in `parameters.countryCode`

So if the candidate selected `GB`, the request becomes:

```json
{
  "jobId": "r0019205",
  "searchTerm": null,
  "parameters": {
    "countryCode": "GB"
  }
}
```

### Dependent lookups

Dependent lookups are implemented by reading another field’s value through `queryParams`.

Typical example:

- field A = `country`
- field B = `region`
- `region` has `dataSourceRef = "regions"`
- `dataSources["regions"].transport.queryParams` contains a mapping from `country` to `countryCode`

That means the front end should:

1. Render `country`.
2. Render `region` as empty or disabled until the required dependency value exists.
3. When `country` changes, clear the current `region` value.
4. Rebuild the lookup request using the latest `country` value.
5. Call the configured `regions` lookup endpoint.
6. Replace the `region` options with the returned list.
7. Re-enable the control once fresh options are available.

Example request after `country = "GB"`:

```bash
curl "https://{host}/jobsapi/v1/application/lookups/regions" \
  -X POST \
  -H "Content-Type: application/json" \
  -H "Accept-Language: en-GB" \
  -H "RequestVerificationToken: {token}" \
  -d '{
    "jobId": "r0019205",
    "parameters": {
      "countryCode": "GB"
    }
  }'
```

Example response:

```json
{
  "sourceKey": "regions",
  "options": [
    {
      "value": "GB-LND",
      "label": "London"
    },
    {
      "value": "GB-MAN",
      "label": "Manchester"
    }
  ]
}
```

Recommended front-end behavior for dependent lookups:

- clear the child field value whenever a parent dependency changes
- clear the child options while the refresh is in progress
- disable the child control until required dependency values are available
- ignore stale responses if the user changes the parent field again before the earlier request returns
- use the latest contract-driven parameters each time rather than reusing old request bodies

### Search-backed lookups

Some lookups are search-driven rather than loaded from a fixed parent value.

Example contract excerpt:

```json
"schools": {
  "sourceMode": "search",
  "transport": {
    "operationRef": "lookupSchools",
    "queryParams": [
      { "name": "term", "source": "searchTerm" }
    ]
  },
  "search": {
    "minChars": 2
  }
}
```

Front-end behavior:

1. Wait until the user has typed at least `search.minChars`.
2. Send the typed text as `searchTerm`.
3. Optionally debounce calls to avoid flooding the endpoint.
4. Replace the option list with the latest returned results.

Example request:

```json
{
  "jobId": "r0019205",
  "searchTerm": "lon",
  "parameters": {}
}
```

### Lookup response handling

Lookup responses return:

```json
{
  "sourceKey": "countries",
  "options": [
    {
      "value": "GB",
      "label": "United Kingdom"
    }
  ]
}
```

Front-end rules:

- use `options` from the lookup response as the rendered choices for that source
- correlate the response with the field using `sourceKey`
- preserve any returned `questionMetadata` on options, because those values may be needed again during submission
- do not assume labels/values are stable across providers; always render what the API returns

### Caching and refetching

Respect the data source contract when deciding whether to cache:

- `cache: true` means the source is safe to reuse for the same parameter set during the current form session
- `cache: false` means the front end should prefer a fresh request whenever the lookup needs to be re-evaluated

For cache keys, include:

- the `sourceKey`
- the current `jobId`
- the `searchTerm` when applicable
- the full `parameters` set
- the current language if your app varies requests by `Accept-Language`

### Error handling

If a lookup call fails:

- leave the parent field value intact
- clear or keep the child options based on what makes the invalid state most obvious to the user
- show a retryable field-level or form-level error
- do not silently fall back to stale hardcoded options

Common lookup statuses:

- `200 OK` when options are returned successfully
- `400 Bad Request` for invalid request payloads
- `404 Not Found` when the source key is unknown
- `501 Not Implemented` when the configured provider does not support the requested lookup

### Front-end implementation checklist for lookups

- Read lookup behavior from `dataSourceRef`, `dataSources`, and `operations`.
- Include antiforgery headers when `security.antiForgery.required` is `true`.
- Include `Accept-Language` consistently so localized labels stay aligned with the form.
- Build `parameters` from the contract instead of hardcoding field-to-query mappings.
- Refresh dependent dropdowns when any referenced parent field changes.
- Preserve lookup option `value`, `label`, and `questionMetadata` exactly as returned.
- Treat the API response as the runtime source of truth for both initial and refreshed options.

## Get Application Form for Job

`GET /jobsapi/v1/application/forms/{jobId}`

Returns the full form contract for a job.

Use this when:

- the user opens an apply flow for a job
- the front end needs the latest section, field, lookup, and submission metadata

Caching:

- server response cache is enabled for 600 seconds
- cache variation includes `Accept-Language`
- treat the response as short-lived because job/application configuration can change

### Request example:

```bash
curl "https://{host}/jobsapi/v1/application/forms/r0019205" \
  -H "Accept-Language: en-GB"
```

Success response excerpt:

```json
{
  "formId": "workday-R0019205",
  "provider": "workday",
  "locale": "en-GB",
  "job": {
    "jobId": "r0019205",
    "jobReference": "R0019205",
    "jobTitle": "Senior Designer"
  },
  "sections": [
    {
      "id": "candidate",
      "heading": "Candidate",
      "elements": [
        {
          "id": "emailAddress",
          "name": "emailAddress",
          "controlType": "email",
          "dataType": "string",
          "required": true
        }
      ]
    }
  ]
}
```

Status behavior:

- `200 OK` when a form contract exists
- `400 Bad Request` if the route input is invalid
- `404 Not Found` if the job/form cannot be resolved
- `501 Not Implemented` if the provider capability is unavailable

## Check Whether Candidate Has Already Applied

`GET /jobsapi/v1/application/status?candidateId={candidateId}&jobId={jobId}`

Checks whether a candidate has already applied for a job.

Use this when:

- the site has a persisted candidate identifier (returned after a successful submission)
- you want to block duplicate applications before rendering or submitting the form

### Request example:

```bash
curl "https://{host}/jobsapi/v1/application/status?candidateId=cand-123&jobId=r0019205" \
  -H "Accept-Language: en-GB" \
  -H "RequestVerificationToken: {token}"
```

### Success response:

```json
{
  "candidateId": "cand-123",
  "jobId": "r0019205",
  "hasApplied": false,
  "existingCandidateId": null,
  "message": null
}
```

### Status behavior:

- `200 OK` when the check completes
- `400 Bad Request` if query parameters are missing or invalid
- `404 Not Found` if the provider cannot resolve the job or candidate context
- `501 Not Implemented` if the provider does not support status checks

## Resolve Lookup

`POST /jobsapi/v1/application/lookups/{sourceKey}`

Resolves a lookup-backed data source for a field.

Use this when:

- a field has `dataSourceRef`
- the matching `dataSources[{ref}]` entry points to a lookup operation
- the user has supplied any dependent values required by `transport.queryParams`
- typically used to populate dropdown select lists etc.

### Request body:

```json
{
  "jobId": "r0019205",
  "searchTerm": "Lon",
  "parameters": {
    "countryCode": "GBR"
  }
}
```

### Request example:

```bash
curl "https://{host}/jobsapi/v1/application/lookups/regions" \
  -X POST \
  -H "Content-Type: application/json" \
  -H "Accept-Language: en-GB" \
  -H "RequestVerificationToken: {token}" \
  -d '{
    "jobId": "r0019205",
    "searchTerm": "Lon",
    "parameters": {
      "countryCode": "GBR"
    }
  }'
```

### Success response:

```json
{
  "sourceKey": "regions",
  "options": [
    {
      "value": "GB-LND",
      "label": "London"
    }
  ]
}
```

### Lookup error example:

```json
{
  "title": "Not found",
  "status": 404,
  "detail": "No lookup source was registered for 'regions'.",
  "instance": "/jobsapi/v1/application/lookups/regions"
}
```

### Status behavior:

- `200 OK` when options are resolved
- `400 Bad Request` for malformed payloads
- `404 Not Found` when the lookup source does not exist
- `501 Not Implemented` when the current provider does not support the lookup

## Validate a Field

`POST /jobsapi/v1/application/validation/{validatorKey}`

Runs a configured server-side validation rule (e.g. Workday phone number)

Use this when:

- a field exposes `apiValidation.enabled = true`
- the front end needs provider-backed validation beyond simple regex/length checks

### Request body:

```json
{
  "jobId": "r0019205",
  "fieldId": "emailAddress",
  "value": "test@example.com",
  "parameters": {
    "countryCode": "GBR"
  }
}
```

### Request example:

```bash
curl "https://{host}/jobsapi/v1/application/validation/email-address" \
  -X POST \
  -H "Content-Type: application/json" \
  -H "Accept-Language: en-GB" \
  -H "RequestVerificationToken: {token}" \
  -d '{
    "jobId": "r0019205",
    "fieldId": "emailAddress",
    "value": "test@example.com",
    "parameters": {
      "countryCode": "GBR"
    }
  }'
```

### Success response:

```json
{
  "validatorKey": "email-address",
  "isValid": true,
  "message": null,
  "errors": {}
}
```

### Validation failure example:

```json
{
  "validatorKey": "email-address",
  "isValid": false,
  "message": "The supplied email address is not accepted.",
  "errors": {
    "emailAddress": [
      "The supplied email address is not accepted."
    ]
  }
}
```

### Status behavior:

- `200 OK` whether the value passes or fails validation
- `400 Bad Request` for malformed payloads
- `404 Not Found` when the validator does not exist
- `501 Not Implemented` when the validator is unavailable for the current provider

### Front-end validation flow

When a field exposes `apiValidation.enabled = true`, use the field contract to decide when and how to call remote validation:

1. Read `apiValidation.mode`.
2. Build the request body from the current field value plus any `request.queryParams`.
3. Call the operation referenced by `apiValidation.operationRef`.
4. Read the response fields defined by `apiValidation.response`.
5. Show or clear the field error state based on the returned validity.

Recommended behavior:

- run local validation first before calling remote validation
- skip remote validation when required dependent parameters are missing
- debounce blur/change-driven validation when the user is still typing
- ignore stale validation responses if the field value changed after the request was sent
- do not block unrelated fields while one field is being remotely validated

## Parse CV (multipart/form-data)

`POST /jobsapi/v1/parse/cv`

**Note:** This is a configurable feature and may not be enabled.

Uploads a CV as `multipart/form-data` and returns normalized candidate data. Output field names are aligned with the form field IDs returned by the Easy Apply form contract — see [Ph.EasyApply/CvParsing/README.md](../Ph.EasyApply/CvParsing/README.md) for the field-by-field mapping and provider variants.

Use this when:

- the browser is holding a `File` or `Blob`
- you want the server to parse the CV and pre-fill candidate fields

Supported file types:

- `.pdf`
- `.docx`
- `.txt`
- `.rtf`

Max upload size:

- `10 MB`

### Request example:

```bash
curl "https://{host}/jobsapi/v1/parse/cv" \
  -X POST \
  -H "Accept-Language: en-GB" \
  -H "RequestVerificationToken: {token}" \
  -F "file=@./Jane-Doe-CV.pdf;type=application/pdf"
```

### Success response excerpt:

```json
{
  "success": true,
  "data": {
    "first_name": "Jane",
    "last_name": "Doe",
    "email_address": "jane.doe@example.com",
    "phone_number": "+447700900123",
    "location": {
      "city": "London",
      "country": "United Kingdom",
      "post_code": "SW1A 1AA"
    },
    "skills": [
      "Figma",
      "Design Systems"
    ]
  },
  "message": null,
  "warnings": [],
  "provider": "Workday"
}
```

### Error examples:

Unsupported media type:

```json
{
  "title": "Unsupported file type",
  "status": 415,
  "detail": "Unsupported file type - use PDF, Word (.docx), plain text (.txt) or RTF (.rtf)."
}
```

### Feature disabled:

```json
{
  "title": "CV parsing unavailable",
  "status": 503,
  "detail": "CV parsing is currently disabled."
}
```

### Status behavior:

- `200 OK` when parsing succeeds
- `400 Bad Request` for missing file, empty file, or invalid payload
- `415 Unsupported Media Type` for unsupported extension or MIME type
- `503 Service Unavailable` when `Features:CVParsing` is disabled

`Next.js` note:

- Prefer this endpoint when handling a standard browser file upload.
- In route handlers, forward the multipart body rather than re-encoding it yourself unless you have a good reason.

## Parse CV (Base64)

`POST /jobsapi/v1/parse/cvbase64`

Parses a base64-encoded CV payload and returns normalized candidate data.

**Note:** This is a configurable feature and may not be enabled.

Use this when:

- the client already has the file in base64
- the upload passed through another layer before reaching Easy Apply

### Request body:

```json
{
  "base64": "JVBERi0xLjQKJ...",
  "fileName": "Jane-Doe-CV.pdf",
  "contentType": "application/pdf",
  "languageCode": "en-GB",
  "provider": "Workday"
}
```

**Note:** The `provider` field is *optional* and would normally be left blank to use the currently configured provider. Only set this if you wish to override whilst testing. It nust be a valid provider, such as Workday, Greenhouse or SuccessFactors.

### Request example:

```bash
curl "https://{host}/jobsapi/v1/parse/cvbase64" \
  -X POST \
  -H "Content-Type: application/json" \
  -H "Accept-Language: en-GB" \
  -H "RequestVerificationToken: {token}" \
  -d '{
    "base64": "JVBERi0xLjQKJ...",
    "fileName": "Jane-Doe-CV.pdf",
    "contentType": "application/pdf",
    "languageCode": "en-GB"
  }'
```

### Success response:

```json
{
  "success": true,
  "data": {
    "first_name": "Jane",
    "last_name": "Doe",
    "email_address": "jane.doe@example.com"
  },
  "warnings": [],
  "provider": "Workday"
}
```

### Invalid provider example:

```json
{
  "title": "Invalid provider",
  "status": 400,
  "detail": "The specified provider 'UnknownProvider' is not valid."
}
```

### Status behavior:

- `200 OK` when parsing succeeds
- `400 Bad Request` for validation or payload issues
- `415 Unsupported Media Type` for unsupported extension or MIME type
- `503 Service Unavailable` when `Features:CVParsing` is disabled

### `Next.js` note:

- Prefer this endpoint only when you already have base64 data. For normal browser file input, `multipart/form-data` is usually more efficient than converting the file to base64 first.

## Submit Completed Application

`POST /jobsapi/v1/application/submissions`

Submits the final Easy Apply payload to the configured ATS adapter.

The request body should be built from the latest form contract:

- `formId` and `jobId` come from the form response
- `values` contains scalar answers
- `files` contains uploaded file answers as base64
- `questionMetadata` should be echoed back when present on fields/options

*Be careful testing this in Production as it will submit an application to a real client ATS system.*

### Request body example:

```json
{
  "formId": "workday-R0019205",
  "jobId": "r0019205",
  "jobReference": "R0019205",
  "candidateId": "cand-123",
  "submissionId": "draft-456",
  "values": [
    {
      "fieldId": "firstName",
      "name": "firstName",
      "value": "Jane"
    },
    {
      "fieldId": "lastName",
      "name": "lastName",
      "value": "Doe"
    },
    {
      "fieldId": "emailAddress",
      "name": "emailAddress",
      "value": "jane.doe@example.com"
    },
    {
      "fieldId": "question-location",
      "name": "question-location",
      "value": "uk",
      "questionMetadata": {
        "questionKey": "location_question",
        "questionType": "multi_value_single_select"
      }
    }
  ],
  "files": [
    {
      "fieldId": "cvFile",
      "name": "cvFile",
      "fileName": "Jane-Doe-CV.pdf",
      "contentType": "application/pdf",
      "base64": "JVBERi0xLjQKJ..."
    }
  ],
  "meta": {
    "source": "careers-site"
  }
}
```

### Request example:

```bash
curl "https://{host}/jobsapi/v1/application/submissions" \
  -X POST \
  -H "Content-Type: application/json" \
  -H "Accept-Language: en-GB" \
  -H "RequestVerificationToken: {token}" \
  -d '{...}'
```

### Success response:

```json
{
  "success": true,
  "applicationId": "4d997c8659b74d4b91d6f35d9d95e46c",
  "completionHash": "817b85dcf4c84a1d",
  "submissionId": "sub-789",
  "candidateId": "cand-123",
  "message": "Application submitted successfully.",
  "nextAction": "completed"
}
```

### Error examples:

#### Invalid request:

```json
{
  "title": "Invalid request",
  "status": 400,
  "detail": "The application payload is missing required fields or contains invalid data.",
  "instance": "/jobsapi/v1/application/submissions",
  "code": "InvalidRequest",
  "errors": {
    "formId": [
      "A formId is required."
    ]
  }
}
```

#### Already applied:

```json
{
  "title": "Submission failed",
  "status": 409,
  "detail": "The candidate has already applied for this job.",
  "instance": "/jobsapi/v1/application/submissions",
  "code": "AlreadyApplied"
}
```

#### Upstream ATS failure:

```json
{
  "title": "Submission failed",
  "status": 502,
  "detail": "The upstream ATS rejected the submission.",
  "instance": "/jobsapi/v1/application/submissions",
  "code": "UpstreamSubmitFailed",
  "upstreamStatus": 500
}
```

### Status behavior:

- `200 OK` when submission succeeds
- `400 Bad Request` for invalid payloads
- `409 Conflict` for duplicate application scenarios
- `422 Unprocessable Entity` when candidate creation fails
- `502 Bad Gateway` when the downstream ATS fails the submission

## Candidate CRM Integration

`POST /jobsapi/v1/application/crm/candidates`

Sends candidate data to the configured CRM integration (usually Gem).

This endpoint is optional and only available when `Features:CrmCandidateCreation` is enabled. It is also experimental and may not work if not properly configured.

### Request body example:

```json
{
  "first_name": "Jane",
  "last_name": "Doe",
  "email_address": "jane.doe@example.com",
  "phone_number": "+447700900123",
  "location": {
    "city": "London",
    "country": "United Kingdom",
    "post_code": "SW1A 1AA",
    "region_code": "GB-LND",
    "address": "1 Example Street"
  },
  "work_experience": [
    {
      "job_title": "Senior Designer",
      "company": "Example Co",
      "location": "London",
      "current": true,
      "from": "2022-01",
      "to": null,
      "description": "Led end-to-end design work."
    }
  ],
  "skills": [
    "Figma",
    "Design Systems"
  ]
}
```

### Success response:

```json
{
  "success": true,
  "message": "Candidate created successfully.",
  "statusCode": 200,
  "candidateId": "crm-123"
}
```

### Feature disabled example:

```json
{
  "title": "CRM candidate creation disabled",
  "status": 400,
  "detail": "This feature is disabled."
}
```

### Status behavior:

- `200 OK` when the CRM accepts the candidate
- `400 Bad Request` when the feature is disabled or the payload is invalid
- `500 Internal Server Error` for unexpected CRM submission failures

## Completion and Thank-You Page Notes

The Easy Apply submission response can include:

- `applicationId`
- `completionHash`
- `nextAction`
- `successPageContent` in the original form contract

For most front ends, `successPageContent.route.path` is enough to redirect the candidate after a successful submission.

If the thank-you page also needs personalized completion data, that data is exposed by the headless Content API rather than by another Easy Apply route:

- `GET /api/v1/apply/completed?applicationId={applicationId}&h={completionHash}`

That endpoint is owned by `Ph.Modules.ContentApi.Controllers.Apply.ApplyPageApiController`, not by `Ph.EasyApply.Api`, but it is part of the end-to-end completion flow.

### Umbraco `successMessage` placeholders

The Umbraco `Application Completed` page has a `successMessage` field that can include placeholders populated from the retrieved ApplyData.

Supported placeholders are:

- `{{job_title}}` - The name of the job applied for.
- `{{first_name}}` - The candidate's first name.
- `{{last_name}}` - The candidate's last name.

These must be entered exactly as shown above, including the curly brackets.

Example:

```html
<p>Thanks {{first_name}} {{last_name}}. Your application for {{job_title}} has been received.</p>
```

Front-end note:

- if your thank-you page renders CMS-authored success content, expect the final rendered message to depend on both the Umbraco content and the completion data loaded with `applicationId` plus `completionHash`

## Provider Notes

The public contract is ATS-agnostic, but front ends should expect some provider-shaped differences.

### Workday-style forms

- Often use lookup-backed fields such as country and region/state.
- Requires valid phone number and email address based on selected country.
- Can include repeatable sections such as work history and education.
- Screening answers may rely on `questionMetadata` and must be echoed back on submit.
- May have cascading screening questions.
- Can be configured to have Voluntary Disclosures that are dependent on job country.

### Greenhouse-style forms

- Can expose provider screening questions through the same generic `sections` and `elements` model.
- Hidden fallback values may be included in field `uiHints.fallbackValue` (and on dynamic-source fields, alongside `valueResolver` / `storageType` / `storageKey` / `propertyName`).

### SuccessFactors-style forms

- The same generic form contract is used, but lookup and validation behavior may differ by adapter capability.
- Treat `operations`, `dataSources`, and field-level metadata as the runtime source of truth rather than assuming parity with other providers.

## Front-End Implementation Notes

### Rendering rules

- Render fields from `sections[].elements[]`.
- Respect `required`, `validation`, `visibility`, and `step`.
- Use `groupType` plus `repeatableConfig` to render repeatable collections.
- For select-like inputs, use inline `options` first, and use `dataSourceRef` when present.

### Submission mapping

- Preserve `fieldId`, `name`, and `questionMetadata`.
- Send files in `files[]`, not `values[]`.
- Send base64 without a `data:` URL prefix unless your own client layer strips it before submit.

### Submission serialization rules by control type

The submission contract is intentionally generic. The front end should serialize values in a way that preserves the field `name`, keeps provider metadata attached, and matches the actual data shape implied by the control.

| Control type | Submission guidance |
| --- | --- |
| `text`, `textarea`, `email`, `url`, `number`, `date`, `month`, `hidden` | Submit a single `values[]` item with the field’s `fieldId`, `name`, and a scalar `value`. |
| `checkbox` | Submit a single boolean-like value in `values[]`. In practice the back end accepts JSON booleans and string boolean equivalents. |
| `radioGroup`, `dropdown` | Submit a single selected value in `values[]`. Preserve option-level `questionMetadata` when the chosen answer came from ATS-backed options. |
| `checkboxGroup`, `multiselect` | Submit an array-like `value` in a single `values[]` item. The back end accepts JSON arrays and maps them to provider-specific multi-answer formats. |
| `file` | Submit the file in `files[]` with `fieldId`, `name`, `fileName`, `contentType`, and base64 payload. Do not also send the same file in `values[]`. |

Additional rules:

- Preserve the original field `name` exactly, even when labels change.
- Preserve `questionMetadata` on ATS-backed questions and options.
- Omit empty optional fields unless your client architecture intentionally keeps explicit empty values.
- Prefer a single `values[]` item per scalar field name unless the field is repeatable or intentionally array-shaped.

### Repeatable submission formats

The back end currently accepts repeatable section data in either of these formats:

1. Structured array form, where one `values[]` item uses the section name and an array of objects as its `value`
2. Flat indexed form, where each row field is submitted separately using `sectionName[index].fieldName`

Both formats are already handled by the provider submission mappers for repeatable sections such as `workExperience`, `educationExperience`, `languageSkills`, and `socialLinks`.

#### Structured array form

Example:

```json
{
  "fieldId": "workExperience",
  "name": "workExperience",
  "value": [
    {
      "jobTitle": "Designer",
      "company": "Example Co",
      "from": "2024-01",
      "to": "2025-03",
      "current": false
    },
    {
      "jobTitle": "Senior Designer",
      "company": "Example Studio",
      "from": "2025-04",
      "to": null,
      "current": true
    }
  ]
}
```

#### Flat indexed form

Example:

```json
{
  "values": [
    { "fieldId": "jobTitle", "name": "workExperience[0].jobTitle", "value": "Designer" },
    { "fieldId": "company", "name": "workExperience[0].company", "value": "Example Co" },
    { "fieldId": "from", "name": "workExperience[0].from", "value": "2024-01" },
    { "fieldId": "to", "name": "workExperience[0].to", "value": "2025-03" },
    { "fieldId": "current", "name": "workExperience[0].current", "value": false },
    { "fieldId": "jobTitle", "name": "workExperience[1].jobTitle", "value": "Senior Designer" },
    { "fieldId": "company", "name": "workExperience[1].company", "value": "Example Studio" },
    { "fieldId": "from", "name": "workExperience[1].from", "value": "2025-04" },
    { "fieldId": "to", "name": "workExperience[1].to", "value": null },
    { "fieldId": "current", "name": "workExperience[1].current", "value": true }
  ]
}
```

If you choose the flat indexed form:

- use the section id or repeatable section name as the prefix
- use zero-based indexes
- use the field name after the dot
- keep indexes contiguous before submit

### Repeatable section submission guidance

Recommended front-end behavior:

1. Keep repeatable rows in structured client state while editing.
2. Before submit, serialize them either as a single structured array item or as flat indexed names.
3. Remove empty rows before serialization unless the form contract or your UX requires preserving them.
4. If a row contains files, follow the same field/file split rules and keep file entries aligned with the row structure your client uses.
5. Preserve field-level `questionMetadata` on any ATS-backed values inside repeatable rows if those fields expose it.

### Visibility and submission

For submission, the safest rule is:

- submit only values and files that are currently active in the rendered form state

That means:

- do not submit fields from disabled sections
- do not submit fields hidden by current visibility rules after they have been cleared
- do not submit removed repeatable rows
- do not submit stale dependent-lookup values after the parent field has changed and the child field has been reset

### Lookup and validation mapping

- Resolve `operationRef` through `operations`.
- Build lookup/validation request parameters from the configured `queryParams`.
- Do not hardcode lookup endpoint URLs if the form contract already gives you the operation reference.

### Next.js-specific tips

- Forward `Accept-Language` consistently from middleware, route handlers, or server actions.
- For browser-side API calls that depend on antiforgery, include credentials so cookies round-trip correctly.
- Prefer the multipart CV endpoint for standard file input; use the base64 route only when your app already stores/transports the file as base64.
