# Lever ATS Integration

This project contains the Lever ATS integration used by the base solution. 

## Job Board API
This is a public API that requires no authentication and allows you to retrieve all publicly posted jobs:
https://github.com/lever/postings-api


### Configuration

You need to add and populate the following values in `appSettings.json` under the `PhCreative` area:

```json
"Lever": {
    "ApiBaseUri": "https://api.lever.co/v0/postings/",
    "CompanyId": "xxxxxxxxxxx"
}
```

## Setup

In `Ph.Import.Ats` include the `Lever` folder and remove the other ATS folders / projects. See `/Docs/Import.docx` for more info.

## Notes

Lever tends to return location data as a single string (comma separated) but this doesn't make parsing very easy so will need to be defined with the client.

Lever tends to call Contract Types / Employment Type as `Commitment`.

Some fields are returned as plain text and HTML. Normally the field will have the "Plain" suffix for the plain text version.

Lever has some repeatable fields of text/content to store more information about a job. Eg Role Responsibilities, Company Benefits etc. These come over as an array of objects.

There is a model to map them to called `JobImportListItem` but this will need adding to the AzureJob model and the `AzureJobMapperService` so that the `JobDetail` class can display these fields.

There is the ability to submit applications on the API with a key. This isn't built into this integration curently and a warning is on the API that we should handle rate limits.

EG. "WARNING: Application create requests are rate limited. Your team will need to properly handle 429 responses if you build a custom job application page. If you are unable to implement this logic, please consider directing to Lever's hosted application form instead of implementing a custom application form."

## Salary Data

Lever is *supposed* to be adding salary data to feeds, but not seen any evidence of this. But the docs specify this will be:

* `salaryRange`
* `salaryDescription`
* `salaryDescriptionPlain`

I have created objects to anticpate these being populated at some point, but they may need tweaking when we get actual values.

See https://github.com/lever/postings-api#get-a-list-of-job-postings and the list of fields.

## Demo Feed

There is a demo feed at https://api.lever.co/v0/postings/leverdemo?skip=0&limit=10&mode=json 
