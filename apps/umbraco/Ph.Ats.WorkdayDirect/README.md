# Workday Direct

This project is our direct integration with Workday via the SOAP API using OAuth integration. It retrieves job requisitions and and job postings and related lookups and combines them to create a unified job model. It also retrieves screening questions from Workday questionnaires.

Some Workday lookup lists can contain entries that are inactive or otherwise not suitable for the application form. The lookup service supports optional exact-match exclusions so these values can be filtered out before they are cached and returned to the generic application API.

It can be used to send job applications directly to Workday ATS.

Please see the documentation for more details on the [Workday Direct integration](https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/354418690/Workday+Apply+Guide) page.

For full details on setting up the connection please see the [Workday Apply Connection Guide](https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/398655489/Workday+Apply+Connection+Guide) page.

## Configuration

To connect to Workday you need to have API access to the service endpoints we call. You also need an OAuth client and at least one refresh token. Retrieving questionnaires requires a custom RaaS report.

The basic configuration in `appSettings` you will need is:

```json
    "WorkdayDirect": {
      "DefaultLanguageCode": "en_US",
      "Auth": {
        "ClientId": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
        "ClientSecret": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
      },
      "RefreshTokens": {
        "en_US": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
        "es": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
      },
      "Resilience": {
        "MaxConcurrentRequests": 6,
        "RetryCount": 4,
        "BaseRetryDelayMs": 500,
        "MaxRetryDelayMs": 10000
      },
      "LookupFilters": {
        "ExclusionsByReferenceType": {
          "Phone_Device_Type_ID": {
            "ExcludedIds": [
              "desk"
            ],
            "ExcludedLabels": [
              "Fax"
            ]
          },
          "Applicant_Source_ID": {
            "ExcludedIds": [
              "intranet"
            ]
          }
        }
      },
      "JobPostingSiteId": "AristocratExternalCareersSite",
      "Endpoints": {
        "ServiceBase": "https://wcpdev-services1.wd101.myworkday.com/ccx/",
        "Tenant": "happydancebow_wcpdev1",
        "Soap": {
          "RecruitingVersion": "v45.0",
          "HumanResourcesVersion": "v45.0",
          "IntegrationsVersion": "v45.0"
        },
        "Rest": {
          // key = API family, value = version (without the 'v' prefix for readability)
          "Services": {
            "person": "4",
            "staffing": "3"
          }
        },
        "Raas": {
          "QuestionnaireReport": "https://wcpdev-services1.wd101.myworkday.com/ccx/service/customreport2/happydancebow_wcpdev1/lmcneil/question_descriptions",
          "Format": "xml",
          "XmlNamespace": "urn:com.workday.report/Questionnaire"
        }
      },
      "Mapping": {
        "PreferJobPostingData": true,
        "IncludeEvergreenReqs": true,
        "PersonalDataCollection": {
          "*": {
            "VeteranStatus": false,
            "Gender": false,
            "Ethnicity": false
          },
          "US": {
            "VeteranStatus": true,
            "Gender": true,
            "Ethnicity": true
          }
        }
      },
      "Apply": {
        "InitialRecruitingStage": "REVIEW",
        "SourceMapping": {
          "DefaultSource": "Happydance",
          "Mode": "Auto", // Auto, Include, Exclude, None
          "Sources": [
            "linkedin",
            "indeed"
          ],
          "Aliases": {
            "Career Builder": "CareerBuilder",
            "LinkedIn": "linked in"
          }
        }
      }
    }
```
You can also *optionally* add an additional job RaaS to enhance jobs with. See `RaaS Job Posting Supplementary` below.

### Testing Integration

**Tip:** You can check the configuration and integration is working via the `Integrations` dashboard in Umbraco (in Vacancies section). This allows you to run various connectivity tests to ensure the API is reachable and the OAuth token can be retrieved successfully.

### Authentication

The `Auth` section configures OAuth 2. It requires setting up an [API Client for Integrations in Workday](https://doc.workday.com/admin-guide/en-us/authentication-and-security/authentication/oauth/dan1370797831458.html) which is complex. You also need to know the `OAuthTokenEndpoint` for your tenant.

Access tokens are cached in memory per resolved credential set. Token refresh is coordinated so concurrent requests for the same language/refresh token do not all fetch a new token at once.

### RefreshTokens

The `RefreshTokens` section is where you store the refresh tokens for each language. The keys are the Umbraco language codes (e.g. `en_US`, `es`) and the values are the corresponding refresh tokens. You can have multiple refresh tokens when supporting multiple languages.

Language lookup uses this fallback order:

1. Exact language match, for example `fr_CA`
2. Parent language match, for example `fr`
3. `DefaultLanguageCode`

### Resilience

The `Resilience` section controls outbound Workday request throttling and retry behaviour:

* `MaxConcurrentRequests` limits total in-flight Workday HTTP requests per app instance.
* `RetryCount` controls how many retries are attempted for transient failures and `429 TooManyRequests`.
* `BaseRetryDelayMs` is the base backoff used when Workday does not return `Retry-After`.
* `MaxRetryDelayMs` caps the backoff delay.

Current behaviour:

* auth, SOAP, and REST requests all use the shared resilience pipeline
* `429`, `408`, network failures, and `5xx` responses are retried
* `Retry-After` is respected when Workday sends it
* SOAP and REST requests acquire a bearer token before entering the shared request throttle
* timeout and circuit-breaker policies are applied outside development

### LookupFilters

The optional `LookupFilters` section lets you filter Workday reference values before they are cached. Filtering is exact-match only and is keyed by Workday reference type, not by generic application source key.

Example types:

* `Phone_Device_Type_ID`
* `Applicant_Source_ID`
* `Language_Ability_Type_ID`

Each rule supports three properties:

- `ExcludedIds` — exact ids to remove. An id matches the emitted key (which for some lists is the WID), the readable reference id, or the data id.
- `ExcludedLabels` — exact labels (descriptors) to remove.
- `AllowedIds` — when non-empty, restricts results to only items whose id appears in this list. Applied after exclusions. Use this to expose a curated allowlist rather than enumerating everything to exclude.

Id matching for `ExcludedIds`/`AllowedIds` is deliberately checked against **all** the ids an item can be identified by — the emitted key, the readable reference id, and the data id. Some lists (for example `Applicant_Source_ID`) emit an opaque WID as the key, so config can use the human-readable id (e.g. `LinkedIn`) and still match.

These exclusions apply both to candidate-facing lookup lists and to the default reference resolution used on submission (for example the default Language Ability Type). `Get_References` returns the *global* reference list, which can include values disabled in the tenant. Sending a disabled value on `Put_Candidate` is rejected with *"The entered information does not meet the restrictions defined for this field."* For Languages specifically, `Get_References` for `Language_Ability_Type_ID` typically returns `Reading`, `Speaking`, `Writing`, `Overall`, and `Comprehension`, but a tenant's external career site often enables only `Reading`/`Speaking`/`Writing`. Exclude the disabled values so neither the lookup nor the default resolution can select one:

```json
"LookupFilters": {
  "ExclusionsByReferenceType": {
    "Language_Ability_Type_ID": {
      "ExcludedIds": [ "Overall", "Comprehension" ]
    }
  }
}
```

Set `Apply:DefaultLanguageAbilityType` to a value the tenant enables (for example `Speaking`); the default `Overall` is commonly disabled. Confirm the tenant's enabled ability types before relying on any specific value — the API list alone does not reveal which are disabled.

### JobPostingSiteId

`JobPostingSiteId` is the global Workday `Job_Posting_Site_ID` used in the `Get_Job_Postings` SOAP request. This is not language-specific, so you only need to configure it once. It must match the site ID expected by Workday, for example `AristocratExternalCareersSite`.

### Services

The `Services` section adds the SOAP API endpoints of the services you will need to connect to. These are:

* Recruitings (requisitions, candidates etc.)
* Human Resources (locations, job families etc.)
* Integrations (references for lookups)

### RaaS Questionnaire

To retrieve screening questions you will need to create a custom RaaS report that fetches data from the questionnaires.

If the XML namespace in your RaaS report differs between tenants or environments, set `Endpoints:Raas:XmlNamespace`. The integration will normalize the report XML to the namespace expected by the questionnaire report models before deserialization.

### RaaS Job Posting Supplementary (optional)

Workday's SOAP API does not expose every field a tenant might want on a job posting (e.g. custom or calculated fields). To bring in additional per-job fields you can configure an *optional* supplementary RaaS report. **This is opt-in** — leave the configuration blank and the import behaves as if the feature didn't exist.

To enable it, add the report endpoint under `Endpoints:Raas`:

```json
"Raas": {
  "QuestionnaireReport": "...",
  "Format": "xml",
  "XmlNamespace": "urn:com.workday.report/Questionnaire",
  "JobPostingSupplementaryReport": "https://<tenant-host>/ccx/service/customreport2/<tenant>/<owner>/<report_name>",
  "JobPostingSupplementaryXmlNamespace": "urn:com.workday/bsvc"
}
```

* `JobPostingSupplementaryReport` — full URL to the custom RaaS report. The report is expected to return one `Report_Entry` per job, keyed by `Job_Req_ID` (which must match `WorkdayJob.Reference`). You will need to update the C# report definition in `JobPostingSupplementaryReport.cs` from the XML before consuming.

* `JobPostingSupplementaryXmlNamespace` — the XML namespace your tenant emits. The integration rewrites it to the namespace expected by the strongly-typed model before deserialization.

#### Behaviour when not configured

If `JobPostingSupplementaryReport` is null or missing, `JobPostingSupplementaryService.GetReportAsync` short-circuits and returns an empty report — no HTTP request is made and `JobService` skips supplementary enrichment entirely. Nothing else changes.

#### Behaviour when configured

`JobService.GetAllJobsAsync` fetches the supplementary report in parallel with the other Workday calls. The report is keyed into a case-insensitive lookup by `Job_Req_ID`, and for each job posting the matching entry (if any) is passed to `JobService.ApplySupplementaryData(WorkdayJob, JobPostingSupplementaryEntry)`. Remember to add the XML serialisatin properties to `JobPostingSupplementaryReport.cs`.

The supplementary fetch is **non-critical**: if the RaaS call fails, the import continues without enrichment and a warning alert is added to the response. It is also **not cached** during the import run — the report is fetched once per language per import.

#### Adding new supplementary fields

The model in [`Rest/Models/Report/JobPostingSupplementaryReport.cs`](Rest/Models/Report/JobPostingSupplementaryReport.cs) is intentionally a starting template — the exact element names, structure, and namespace will depend on the RaaS your Workday admin builds. To ingest a new field:

1. **Update the model.** Add the corresponding properties to `JobPostingSupplementaryEntry` (or its child types) using `[XmlElement]`/`[XmlAttribute]` attributes that match the RaaS XML output.
2. **Map it onto `WorkdayJob`.** Implement the body of `JobService.ApplySupplementaryData` to copy the new field(s) from `JobPostingSupplementaryEntry` to `WorkdayJob`. If the target property doesn't exist on `WorkdayJob` yet, add it.
3. **Mind localisation.** Some RaaS fields will be localised (e.g. labels) and some will not (e.g. boolean flags). The supplementary report is fetched per language alongside the rest of the job data, so localised fields will arrive in the correct language automatically — but be deliberate about which fields you copy on non-default-language passes.
4. **Test.** Tests for the service live in [`Ph.Ats.WorkdayDirect.Tests/Services/JobPostingSupplementaryServiceTests.cs`](../Ph.Ats.WorkdayDirect.Tests/Services/JobPostingSupplementaryServiceTests.cs).

### Mapping

When fetching jobs from Workday there are two entities that are fetched: Requisitions and Job Postings. These are then combined to get the complete job data. However, there is some overlap between them where they can both contain the same fields. The flag `PreferJobPostingData` sets whether we prefer to use the data from the `JobPosting` over the `Requisition`.

Workday has a separate request for Evergreen (permanant requisitions). Setting `IncludeEvergreenReqs` to true will include these in the feed.

### Import Behaviour

`JobService.GetAllJobsGroupedByLanguageAsync` fetches all configured languages in parallel and applies graceful degradation:

* if the default language fails, the sync is aborted
* if a secondary language fails, the sync continues and logs a partial failure warning

Within each language, `GetAllJobsAsync` still fans out multiple Workday requests in parallel. The resilience settings above are what prevent that fan-out from turning into an unbounded request burst.

### Apply

#### InitialRecruitingStage

When creating a job application in Workday it must be set to one of the configured stages. This allows you to configure which one (this *must* match an actual status in Workday). If none is supplied then we just grab the first one we can from the API.

#### Source

The `Source` is the source of the application. This is used to track where the application came from in Workday. It *must* match a source that is currently configured in Workday (you cannot just add any old string!). If the source you supply does not match a source in Workday then it will be ignored.

The incoming source value can arrive two ways and `ApplicantSourceService` resolves both: as a Workday source **key (WID)** when the candidate picks it from the "How did you hear about us?" dropdown (whose option values are the source keys), or as a source **label/name** (e.g. `LinkedIn`) when it comes from a referral-link source string. The key is matched first, then the label as a fallback.

#### CollectPreferredName

`CollectPreferredName` (default `false`) controls whether candidates can supply a **preferred name** in addition to their legal name. When enabled, the application form shows optional *Preferred First Name* and *Preferred Last Name* fields, and any supplied values are sent to Workday as the candidate's `Preferred_Name`. Only first/last name are sent — no country-specific name components — so it behaves the same across all jobs regardless of country.

```json
"Apply": {
  "InitialRecruitingStage": "REVIEW",
  "CollectPreferredName": true
}
```

**This flag mirrors a tenant-level Workday setting and must not be enabled blindly.** Workday only accepts a `Preferred_Name` when the *Collect Preferred Names* check box is enabled on *Edit Tenant Setup - Recruiting* in the target tenant. If that tenant setting is off, sending a preferred name causes Workday to **reject the entire application** (not just drop the field). Because of this:

* Leave `CollectPreferredName` off until the tenant setting has been confirmed enabled.
* Verify by enabling the flag in a test/impl environment and submitting a test application before enabling it in production.
* When the flag is off, the fields are hidden **and** `Preferred_Name` is never sent, even if a value somehow reaches the mapper — so "off" is safe.
* When the flag is on but the candidate leaves **both** fields blank, `Preferred_Name` is omitted and Workday falls back to the legal name.
* Workday's `Preferred_Name` uses the same name structure as the legal name, so it requires **both** a first and last name whenever it is sent. Candidates commonly supply only a preferred first name (e.g. "Kaz"), so if either preferred component is left blank it falls back to the corresponding legal value (e.g. preferred "Kaz" + legal "Doe" → `Preferred_Name` "Kaz Doe"). Sending a partial preferred name would otherwise be rejected by Workday with a "`Last_Name` is required" validation error.

#### CollectStreetAddress

`CollectStreetAddress` (default `false`) controls whether candidates can supply a **street address** (Address Line 1) in addition to the city, region, and postal code that are always collected. When enabled, the application form shows an optional *Street Address* field, and any supplied value is sent to Workday as `Address_Line_1` on the candidate's location.

```json
"Apply": {
  "InitialRecruitingStage": "REVIEW",
  "CollectStreetAddress": true
}
```

`Address_Line_1` is a **globally scoped** Workday address component — the same field name is used regardless of country (it is not a per-country field or a lookup reference). However, **Workday validates address components per country** and will *reject the entire application* if `Address_Line_1` is not a valid component for the resolved country. Because of this:

* Leave `CollectStreetAddress` off until Address Line 1 has been confirmed valid across the countries in use for the tenant.
* Verify by enabling the flag in a test/impl environment and submitting a test application before enabling it in production.
* When the flag is off, the field is hidden **and** `Address_Line_1` is never sent, even if a value somehow reaches the mapper — so "off" is safe.
* When the flag is on but the candidate leaves the field blank, `Address_Line_1` is omitted from the request.

## Application Forms

To enable application forms you need to enable the feature and also configure the application form provider. This is done within the `Features` section of `appSettings`:
```json
"ApplicationForms": true,
"ApplicationFormProvider": "Workday",
"CVParsing": true
```

`ApplicationForms` is a global toggle that enables or disables the application forms feature. When disabled applications will be routed to the external URL.

`ApplicationFormProvider` is the provider that will be used to render the application form. In this case it is set to `Workday` which will render the form using the Workday Direct integration.

`CVParsing` is a toggle that enables or disables the CV parsing feature. When enabled, the system will attempt to parse the CV and extract relevant information to pre-fill the application form. Note this utilises OpenAI's GPT model to extact data and requires an OpenAI API key to be set.

See the [Easy Apply API README](../Ph.EasyApply.Api/README.md) for more details on this.

## Further Documentation

Please see the WIKI for more details on the [Workday Direct integration](https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/354418690/Workday+Apply+Guide) page.

### References

https://community.workday.com/sites/default/files/file-hosting/productionapi/Integrations/v46.1/Get_References.html
