# SmartRecruiters ATS Integration

You should only use *either* the Posting API or the Jobs API, but not both. 

The Postings API is the default and recommended API for retrieving job postings from SmartRecruiters as it only returns active job postings. The Jobs API, on the other hand, returns all job postings, including inactive ones, which may not be relevant for your use case.

Only the Jobs API supports the shared summary-skip fast import path. The Posting API exposes `releasedDate`, not a reliable last-updated timestamp, so it stays on the full list + detail fetch path with hash comparison.

You choose which one to use in the appSettings configuration:

## Postings API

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

## Jobs API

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

## Import behaviour

`MaxIterations` caps the number of SmartRecruiters list/search fetch iterations. Each iteration returns up to 100 records, so the list/search cap is `MaxIterations * 100`.

For `SmartRecruitersJobsApi`, that cap applies to the summary-skip summary pass and to full-detail imports. For `SmartRecruiters` (Posting API), that cap applies to the full-fetch list pass; summary-skip is intentionally not registered for this provider.

## Docs

### Posting API

https://developers.smartrecruiters.com/docs/posting-api

### Jobs API

https://developers.smartrecruiters.com/reference/job-api

