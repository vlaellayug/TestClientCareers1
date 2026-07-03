# SmartRecruiters ATS Integration

This project contains the SmartRecruiters ATS integration used by the base solution.

Overview: https://developers.smartrecruiters.com/docs/get-started

There are two main API's for SmartRecruiters:

## Posting API 

Provider Alias: `SmartRecruiters`

This is a public API that requires no authentication and allows you to retrieve all publicly posted jobs:

* https://developers.smartrecruiters.com/docs/posting-api

* https://developers.smartrecruiters.com/docs/endpoints#postings

This is what you will normally use when public posting snapshots are sufficient. However, there may be cases where you need to use the Jobs API.

The Posting API does not expose a reliable last-updated timestamp. It exposes `releasedDate`, which is a publication/release signal rather than a general content modification signal. Because of this, the Posting API deliberately does not support the shared summary-skip fast import path and always uses the full list + detail fetch followed by hash comparison.

## Jobs API 

Provider Alias: `SmartRecruitersJobsApi`

This API gives access to all SmartRecruiters data and requires authentication:

* https://developers.smartrecruiters.com/reference/job-api

* https://developers.smartrecruiters.com/reference/jobsall-1

Note that the feed may include "internal" or jobs the client doesn't deem to have been published. By default we have a filter to get just `PUBLIC` jobs:

    { "postingStatus", "PUBLIC" }

There are other flags, such as `status` that can be set.

Therefore you may need to add additional search filters to the `GetJobsList()` method in `Ph.Ats.SmartRecruiters.Services.JobsService` class.

The Jobs API exposes `updatedOn` on job records and supports filtering by update time. This is the only SmartRecruiters endpoint wired into the shared summary-skip fast import path.

### Authentication

For the Jobs API you can use either an API (Smart Token) key or OAuth 2.0, depending on what the client has set up.

We support both. Which is used depends on what you configure for the `ITokenService` in the `Ph.Import.Ats.SmartRecruiters.JobsApi.SmartComposer`.

## Configuration

You will need to specify in config which API you are using - either `SmartRecruiters` (Postings API) or `SmartRecruitersJobsApi` (Jobs API).

### Postings API

No authentication is required for the Postings API.

To use the **Postings API** (default):
```json
    "Import": {
      "AtsProvider": "SmartRecruiters"
    }
```
The Postings API will require additional configuration:

```json
    "SmartRecruiters": {
      "ApiBaseUri": "https://api.smartrecruiters.com/",
      "CompanyIdentifier": "intuitive",
      "MinExpectedJobs": 10,
      "MaxIterations": 999
    }
```

### Jobs API

Requires OAuth authentication.

```json
    "Import": {
      "AtsProvider": "SmartRecruitersJobsApi"
    }
```

The Jobs API uses OAuth and will require additional configuration:
```json
    "SmartRecruiters": {
      "ApiKey": "xyz123456789abc",
      "ApiBaseUri": "https://api.smartrecruiters.com/",
      "CompanyIdentifier": "dominos",
      "ClientId": "1234567890123",
      "ClientSecret": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
      "MaxIterations": 999,
      "MinExpectedJobs": 10
    }
```

### Configuration Notes

You will always need the `ApiBaseUri` setting to the root endpoint for API calls.

The `MaxIterations` value determines the maximum number of list/search fetch iterations we will perform against the API. Each iteration brings one batch of jobs, so the maximum summary/list records fetched is `MaxIterations * batch size` (`100` for both SmartRecruiters endpoints). This cap applies before the per-job detail fan-out. For the Jobs API it applies to both the full-fetch path and the summary-skip summary pass; for the Posting API it applies to the full-fetch list pass.

The `MinExpectedJobs` is a figure that represents the minimum number of jobs we expect from the API to consider the call a success. If less than this number is returned the import will be abandoned (as there will likely be a problem).

### Postings API Config

If you're using the Postings API you won't need any authentication but will need to add the `CompanyIdentifier` value. See https://developers.smartrecruiters.com/docs/endpoints

### Jobs API Config

If you are using an API Key (X-SmartToken) then you'll need to add:

    "ApiKey": "xyz123456789abc"

If using OAuth you'll need to add:
    
      "ClientId": "1234567890123",
      "ClientSecret": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",

## Setup

- To use the **Postings API** you set the `Import:AtsProvider` to `SmartRecruiters`

- To use the **Jobs API** you can set the `Import:AtsProvider` to `SmartRecruitersJobsApi`

- When using the **Jobs API** set the `ITokenService` to be either the `ApiKeyTokenService` OR the `OAuthTokenService`.

## Notes

- Only include either the Posting API *or* the Jobs API - but never both!
- Only Jobs API supports the shared summary-skip fast import path, but it requires authentication and may include non-public jobs
- The Postings API is public and only includes published jobs, but does not support summary-skip.
- OAuth calls can be scoped, so you may not have permission to call all endpoints
- For the Posting API we need to get a list of "partial" jobs from the list method and then get every job detail with a separate API call. This is time consuming, but required because `releasedDate` is not safe for summary-skip.
- For the Jobs API, steady-state imports can use summary-skip: the list/search response provides `updatedOn`, and only changed jobs need a detail fetch. Full and force imports still fetch every detail.
- Detail requests are batched in parallel where supported, but we need to be careful of hitting rate limits. See https://developers.smartrecruiters.com/docs/throttling-policies
