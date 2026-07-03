# Ph.Gts.Api

This wraps the Google Talent Services .NET library and allows us to perform the main CRUD and search functions the service offers.

## Overview of Google Talent Solutions (GTS)

GTS is Google's commercial cloud-based search solution for jobs. Its primary focus is to index jobs and allow them to be searched using Google "magic". You still need to pull jobs from the ATS and "push" them to GTS. It manages the indexing and searching of the jobs but doesn't perform any synchronisation. It is a chargeable service that is priced based on usage.

### GTS Documentation

Overview: https://cloud.google.com/solutions/talent-solution

Docs: https://cloud.google.com/talent-solution/job-search/docs

.NET API: https://developers.google.com/api-client-library/dotnet/apis/jobs/v4

Console: https://console.cloud.google.com/

## GTS Set Up

`Project > Tenant > Company > Job`

GTS works using a hierarchical set-up. You have a Project (which is what billing operates against) which then can contain one or more Tenants. Tenants are isolated from one another, so you can have multiple tenants within one Project. Within a Tenant you can have one or more companies and the jobs sit within a Company.

Generally jobs for a client will be stored against a Tenant. A client may have separate Tenants for Production and UAT.

Most clients will probably just need one Company to house all their vacancies, though they can have multiple companies if required. Jobs are then associated with a company.

Clients may have their own GTS set-up or may utilise one we have created. If they use ours then typically they will be added as Tenant within our existing `sodium-task-310913` project. If they use their own they will need to grant us access.

## Job Vacancy Paths

Jobs therefore are stored within a path, which uniquely identifies that job within the compay, tenant and project, which looks similar to this:

`projects/sodium-task-xxxxxx/tenants/12345678-abcd-1234-wxyz-xxxx12345678/jobs/12345678901234567`

`sodium-task-310913` is the Project ID.

`12345678-abcd-1234-wxyz-xxxx12345678` is the Tenant ID.

`812345678901234567` is the Job ID.

Jobs also have a unique `RequisitionId` which is typically the original ATS reference.

## Our Hosted Project

We have our demo instance in the Project `sodium-task-310913` (`481557571385`). This is accessed via the `apps@happydance.love` login.

Console: https://console.cloud.google.com/welcome?project=sodium-task-310913

Overview: https://console.cloud.google.com/talent-solution/overview?project=sodium-task-310913

### appSettings.json

This is an example of the settings:

```json
"GTS": {
    "ProjectId": "sodium-task-310913",
    "TenantId": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
    "DefaultCompanyId": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
    "CredentialsPath": "/App_Plugins/GTS/sodium-task-xxxxxx-xxxxxxxxxxxx.json"
}
```

## Configuration

Please read the document:

https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/97615875/Google+Talent+Solutions+GTS

*Note:* When swapping between Azure and GTS then clear the `JobCache` folder to avoid issues.

## Also See

`Ph.JobsBoard.Gts` for the jobs implementation.









