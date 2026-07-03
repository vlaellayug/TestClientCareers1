# Ph.Gts.Import

This runs the job import into Google Talent Solutions (GTS) using the `Ph.Gts.Api` project.

## Config

Configuration is set in `appSettings.json` like this:

```json
"GTS": {
    "ProjectId": "sodium-task-310913",
    "TenantId": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
    "DefaultCompanyId": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
    "CredentialsPath": "/App_Plugins/GTS/sodium-task-310913-xxxxxxxxxx.json"
}
```

**ProjectId:** This is the ID of the container GTS project that is being used.

**TenantId:** This is the ID of the tenant within that project that houses the jobs. You might not have one at the start of a project; in which case leave blank until you have created one.

**DefaultCompanyId:** This is the ID of the default company that jobs are stored against. Again, you might not have one yet, so leave blank until created.

**CredentialsPath:** This is the relative path to the generated JSON credentials file that is used to connect to GTS.

You will also need to set GTS as the `IndexProvider` in the `appSettings.json` file:
```json
"Import": {
    "IndexProvider": "GTS"
}
```

## Creating Tenant and Companies

You can create a tenant and company in the GTS Management area within the Vacancies section.

## Google Cloud Console

You can go to https://console.cloud.google.com/ to access your project and read https://cloud.google.com/talent-solution/job-search/docs/before-you-begin for more info on access and getting credentials.

## Further Reading

https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/97615875/Google+Talent+Solutions+GTS



