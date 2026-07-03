# SuccessFactors ATS Integration

This project integrates the Happydance careers site with SAP SuccessFactors Recruiting using the OData v2 API.

See https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/about-sap-successfactors-odata-apis-v2?locale=en-US

* Uses OData v2 API over REST
* Supports OAuth 2.0 for production tenants, plus API Key for SAP sandbox tenants and legacy Basic Auth where needed
* Supports pulling in job requisitions and associated entities
* Supports creating candidates and job applications
* Supports checking whether a candidate has already applied for a specific requisition

## What This Project Does

At a high level this project covers two main areas:

1. Job import

   It reads `JobRequisition` data from SuccessFactors and maps it into the shared import pipeline used elsewhere in the solution.

2. Candidate and application submission

   It creates or reuses a candidate in SuccessFactors, performs duplicate-application checks, and then creates a `JobApplication`.

This project is used directly by the import pipeline and is also referenced by the generic headless application flow.

## Generic Headless Application Flow

SuccessFactors now participates in the shared generic application architecture used by the headless front end.

### Project Split

* `Ph.EasyApply`
  * owns the ATS-direct source implementation
  * fetches the live requisition plus screening questions from SuccessFactors
  * emits provider-agnostic `ApplicationFormSourceData`
* `Ph.Ats.SuccessFactors`
  * owns SuccessFactors-specific normalization, lookups, status checks, and submission mapping
  * contains:
    * `SuccessFactorsApplicationProviderAdapter`
    * `SuccessFactorsApplicationFormBuilder`
    * `SuccessFactorsApplicationSubmissionMapper`
* `Ph.Modules`
  * continues to provide localized/editorial section headings, descriptions, and consent copy via the shared generic content seam

### Generic Capability Support

SuccessFactors v1 on the generic flow supports:

* form retrieval
* submission
* picklist-backed lookups for stable fields
* application status / duplicate checks
* dev-only mock submission generation via the shared generic mock generator

Generic API validation is intentionally not implemented for SuccessFactors v1.

### Generic Form Scope

The public form contract remains ATS-agnostic. SuccessFactors currently exposes:

* stable core candidate fields
* CV / cover-letter uploads
* optional work and education repeatable sections
* direct ATS screening questions
* stable picklist-backed fields such as country, region, salutation, and candidate source when safe

Tenant-specific data-dictionary fields are intentionally not exposed directly in v1. Metadata is used conservatively to determine whether stable mapped fields are safe to render.

## Configuration

This is populated in `appSettings.json` within the `PhCreative` section. An example is shown below:

```json
    "SuccessFactors": {
      "ApiBaseUri": "https://apisalesdemo8.successfactors.com/odata/v2/",
      "AuthType": "OAuth", //  OAuth, ApiKey, BasicAuth
      "ApiKeyAuth": {
        "ApiKey": "xxxxxxxxxxxxxxxxxxxxxxxxxxx"
      },
      "OAuth": {
        "CompanyId": "SFCPART002736",
        "ClientId": "xxxxxxxxxxxxxxxxxxxxxxxxx",
        "TokenPath": "/oauth/token",
        "CertificatePemSettingKey": "SuccessFactors:OAuth:CertificatePem",
        "CertificatePassword": "xxxxxxxxxxxx",
        "AssertionIssuer": "urn:happydance:successfactors:oauth",
        "AssertionSubjectNameId": "xxxxxxxxxxx",
        "AssertionAudience": "www.successfactors.com",
        "AssertionLifetimeMinutes": 5,
        "AssertionClockSkewMinutes": 1
      },
      "Filter": "deleted eq 0 and internalStatus eq 1",
      "Select": "jobReqId,departmentCode,createdDateTime,jobCode,salaryMax,salaryMin,locationCode,salRateType,defaultLanguage,currency,divisionCode,salaryComment,country,lastModifiedDateTime,otherCompensation,evergreen,payType/externalCode,jobReqLocale,division_obj/name_localized,businessUnit_obj/name_localized,department_obj/name_localized,shiftSchedule,location_objlist/value,location_objlist/value/addressNavDEFLT,deleted,internalStatus,filter3,filter2",
      "Expand": "jobReqLocale,payType,division_obj,shiftSchedule,businessUnit_obj,department_obj,location_objlist/value,location_objlist/value/addressNavDEFLT,filter3,filter2",
      "Defaults": {
        "CandidateTaggingEnabled": true,
        "CandidateTag": "Happydance"
      }
    }
}
```

## Certificate (.pem)

You will need a `.pem` file which should be stored in a [1Password](https://1password.com/) vault. This should be added to the DB AppSettings section with the key `SuccessFactors:OAuth:CertificatePem`.

See the OData Notes below for more details on what the `Filter`, `Select` and `Expand` values represent, but basically they are used to select and filter the data returned by the API and join (expand) related entities.

### API End Points

* If the URL has "preview" in it, it is a preview environment.

SAP maintain a list of API servers here:

https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/list-of-sap-successfactors-api-servers

## Authentication

SuccessFactors supports multiple forms of authentication, but be aware that Basic Auth is deprecated and API Key only works in sandbox. OIDC is supported, but so difficult to set-up. So for production the only real choice is OAuth 2.0.

### OAuth 2.0 SAML Setup (working notes)

This integration now supports generating the SAML assertion in .NET and using it in the OAuth token flow.

See https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/560988161/SuccessFactors+Easy+Apply for full details.

## Setup

In `Ph.Import.Ats` ensure the `SuccessFactors` folder is included.

In `Import` configuration set the `AtsProvider` to `SuccessFactors` e.g.

```json
"Import": {
    "AtsProvider": "SuccessFactors"
}
```

For applications set the `ApplicationFormProvider` to `SuccessFactors` in the `Features` config and ensure `ApplicationForms` are enabled e.g.

```json
"Features": {
    "ApplicationFormProvider": "SuccessFactors",
    "ApplicationForms": true
}
```

### Candidate Creation Payload

When a new candidate is created, the payload is built from the application request and currently includes:

* core identity and contact details
* resume / CV
* address when supplied
* education history
* outside work experience
* candidate tags when `PhCreative:SuccessFactors:Defaults:CandidateTaggingEnabled` is enabled and `CandidateTag` is set

These fields are also mapped onto the `JobApplication` payload where SuccessFactors supports them.

If the tenant does not have Recruiting Candidate Tagging enabled in SuccessFactors Admin Center, set `PhCreative:SuccessFactors:Defaults:CandidateTaggingEnabled` to `false` so the candidate create payload does not include `tags`.

### Duplicate Protection

There are two layers of duplicate checking:

1. Browser pre-check
   If the browser already has a stored `candidateId` in IndexedDB, the form can call a lightweight API check before the candidate starts the form and show the "already applied" message immediately.
2. Server-side authoritative check
   During submit, after candidate resolution and before the final `JobApplication` POST, the back end checks whether the resolved candidate already has an application for that requisition. This protects against duplicate submissions even when IndexedDB is missing or the candidate is using a different browser.

## Candidate Matching

Candidate matching is intentionally conservative. The service first narrows the search to candidates with the same email address and then applies an internal confidence model to decide whether an existing candidate is safe to reuse.

### High-level Rules

* Matching starts from the same-email candidate set only.
* An explicit `candidateId` supplied by the client is treated as a hard rule:
  * exact match => very high confidence
  * mismatch => disqualified, we do not "guess" another candidate
* Other signals contribute to a normalized confidence score on a 1-100 scale.
* If the best match is ambiguous, the service prefers creating a new candidate rather than attaching to the wrong existing one.

### Signals Used

The confidence score is based on a mix of stronger and weaker signals, including:

* exact candidate ID
* phone number match
* exact or partial last name match
* exact or partial first name match
* exact zip / postcode match
* whether the stored candidate email fields align cleanly

### Thresholds

The service uses two internal thresholds:

* reuse threshold
  This is the lower threshold used to decide whether an existing candidate is safe to reuse.
* duplicate-check threshold
  This is a stricter threshold used before rejecting an application as an existing duplicate for the same job.

This separation is deliberate. Reusing a candidate and blocking an application are related decisions, but they do not need exactly the same level of confidence.

## Testing

This project has a dedicated MSTest project: `Ph.Ats.SuccessFactors.Tests`.

Use that project for SuccessFactors tests rather than `Ph.Tests`.

## Logging

Applications logs are maintained in the database by the logging code in `Ph.EasyApply.Api/Logging`. These logs are viewable in the `Vacancies` section of Umbraco.

## SuccessFactors API Docs

https://api.sap.com/package/SuccessFactorsRecruiting/documents

https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/jobrequisition

### API Explorer

This can be used to explore the API and test queries, using a sandbox account. You need a login and then you can generate a test API key.

https://api.sap.com/package/SuccessFactorsRecruiting/odata

#### Job Requisition API Explorer

https://api.sap.com/api/RCMJobRequisition/overview

https://api.sap.com/api/RCMJobRequisition/tryout

#### Job Application

https://api.sap.com/api/RCMJobApplication/tryout

## OData Notes

Querying via OData can be quite challenging. 

https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/query-operations

There are a few basic things to be aware of:

### Entities

These are the main objects or "tables" you will be querying. They can be nested and joined, rather like SQL. 

In our case we are returning the `JobRequisition` entity which can be expanded to include the `JobRequisitionLocale` entity (which is nested within it).

The `JobRequisition` entity serves as the central data model for managing open job postings, encompassing administrative, financial, operational, and structural details. The metadata reflects all configured system, standard, and custom fields across all active requisition templates.

### Filtering

You can filter by parameters using the `$filter` query string. This is used to reduce the records returned by the API. For example, to filter by the `deleted` flag:

For example, to filter by the `deleted` flag and `status`:

```
/odata/v2/JobRequisition?$filter=deleted eq 0 and status/id eq 22847
```

Note that status is an expanded entity and has multiple properties so you need to specify the entity and the property using the `/` character.

For **National Grid** they wished to only get back job requisitions that matched specific template Ids. This is done by filtering on the `templateId` property:
```
deleted eq 0 and status/id eq 23320 and (templateId eq 221 or templateId eq 241 or templateId eq 242 or templateId eq 243 or templateId eq 1550 or templateId eq 1591 or templateId eq 1851 or templateId eq 1930 or templateId eq 1970)
```

Note that the API doesn't support the `in` operator so you have to use multiple bracketed `or` statements.

https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/filter

#### Primary Key

To return an entity by it's primary key you append the ID (in this case `836`) in brackets like this:

```
/odata/v2/JobRequisition(836)
```

This returns the job requisition with the `jobReqId` of `836`.

https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/query-with-key-predicate

### Expanding

You can expand related entities using the `$expand` query string. This is similar to "joining" tables in SQL, and brings back additional data for the properties that are expanded. For example, to expand the `status`, `brand`, and `filter3` properties:

```
/odata/v2/JobRequisition(836)?$expand=status,brand,filter3
```

https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/expand

### Counting

You can count the number of records returned by the API using the `$count` option. This is useful to see how many records are returned. For example, this counts how many reqs are in the system:

```
/odata/v2/JobRequisition/$count
```

You can also combine this with filters to count the number of records returned by a specific filter:

```
/odata/v2/JobRequisition/$count?$filter=deleted eq 0 and status/id eq 23320
```

https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/count

### Pick List Filters

Much of the data returned by the API is in the form of pick lists. These are essentially enumerations of values that are used to populate dropdowns in the SuccessFactors UI.

For instance, the `JobRequisition` entity contains the following reference to `filter4` which, in this instance, is used to bring back the state pick list:
```
"filter4": {
    "__deferred": {
        "uri": "https://api4preview.sapsf.com/odata/v2/JobRequisition(836L)/filter4"
    }
}
```
You can then expand this property to get the actual values of the pick list.

### Pick Lists

Here are a *few* example pick lists that are used in the API. You can use these to filter the data returned by the API.

#### Status

https://api4preview.sapsf.com/odata/v2/Picklist('status')/picklistOptions

`status` = status of the job requisition

### Pagination

The API seems to use cursor based server navigation, covered here:

https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/cursor-based-pagination

If there are more records the API will return a `__next` link in the response. You can use the `$skiptoken` to fetch the next page of records.

```
"__next": "https://api4preview.sapsf.com/odata/v2/JobRequisitionLocale?$filter=jobRequisition%2Fdeleted%20eq%200%20and%20jobRequisition%2Fstatus%2Fid%20eq%2023320&customPageSize=100&$expand=jobRequisition%2Fstatus,jobRequisition%2Ffilter3,jobRequisition%2Ffilter4,jobRequisition%2Fbrand,jobRequisition%2FeeoJobCat&$skiptoken=eyJzdGFydFJvdyI6MTAwLCJlbmRSb3ciOjIwMH0="
```

You can set the page size via the `customPageSize` property. The max (and default) page size is 1000.

### Application URLs

The API, as far as we can see, does not supply the URL of the external application form page. 

## Data and Documentation

See the [ENTITIES.md](./ENTITIES.md) documentation for entity shapes, JSON payloads and additional SAP documentation.



