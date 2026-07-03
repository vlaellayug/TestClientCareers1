# Greenhouse ATS Integration

This is a starter-project for integrating with Greenhouse ATS. 

There are two main API's for Greenhouse:

## Job Board API

This is a public API that usually requires no authentication and allows you to retrieve all publicly posted jobs:
https://developers.greenhouse.io/job-board.html 

This is what you will normally use.

**Note:** You will need an API key if submitting applications via the API.

## Harvest API

This API gives access to all Greenhouse data and requires authentication:
https://developers.greenhouse.io/harvest.html

## Configuration

You need to add and populate the following values in `appSettings.json` within the `PhCreative` section:

```json
  "PhCreative": {
    "Greenhouse": {
      "ApiBaseUri": "https://boards-api.greenhouse.io/v1/boards/peloton/",
      "MapOffices": true,
      "ApiKey": "xxxxxxxxxxxxxxxxxxx"
    }
```

**Note:** The API Key for the job board service is not normally required. You only need it if submitting applications via the API. Otherwise leave blank.

**Note:** The Map Offices toggle will determine whether an attempt is made to lookup offices and recursively construct the location hierarchy from this. How well this works will depend on the quality of the data in the system. If this is set to `false` then it just creates a flat list from the location name field in Greenhouse and ignores offices.

If you wish to use the (*optional*) Harvest API then you'll also need a username / API key:

```json
    "Harvest": {
      "ApiBaseUri": "https://harvest.greenhouse.io/v1/",
      "ApiKey": "xxxxxxxxxxxxxxxxxxx"
    }
```

In many cases you may just need to work with the location field and maybe split it on a delimiter to break the field up.

**Note:** The Harvest API integration hasn't been tested so may not work :)

## Setup

In `Ph.Import.Ats` include the `Greenhouse` folder and remove the other ATS folders / projects.

## Metadata

Greenhouse returns custom properties in the Metadata object. An example might be:

```json
{
    "id": 4010145002,
    "name": "Employment Type",
    "value": "Full-time",
    "value_type": "single_select"
}
```
You can find extension methods for getting this Metadata in the `Services/CustomMetadataExtensions.cs` static class.

An example would be:

```csharp
public static string? GetEmploymentType(this IEnumerable<Metadata> metadataList)
{
    return GetMetadataStringValue(metadataList, 4010145002);
}
```

Note that the ID passed to `GetMetadataStringValue()` must match the `id` in the `Metadata` object in your particular Greenhouse list.

I suggest making additional extension methods to get your data.

## Notes

Greenhouse seems to be inconsistent with location data. Whilst public postings can contain multiple offices, they don't always. You'll need to check the data to see if it's worth importing offices.

Greenhouse doesn't have Contract Types or anything similar. There is a metadata property that could maybe be used for custom fields.

The Public API only gives you the `updated_at` date. You will need the Harvest API to get the publish date (though not really required).

If the Harvest API credentials are populated then both APIs will be called and the results combined.

## Application Forms

When enabled we can generate application forms. 

Note we don't store screening questions in Azure, but request the job details directly from Greenhouse. See example JSON below:

### Job with Questions

If using integrated applications then you request the job with questions and the response will be similar to this:

GET: https://boards-api.greenhouse.io/v1/boards/dropbox/jobs/7469391?questions=true

```json
{
    "absolute_url": "https://jobs.dropbox.com/listing/7469391?gh_jid=7469391",
    "company_name": "Dropbox",
    "compliance": null,
    "content": "<p>job description</p>",
    "data_compliance": [
        {
            "demographic_data_consent_applies": false,
            "requires_consent": false,
            "requires_processing_consent": false,
            "requires_retention_consent": false,
            "retention_period": null,
            "type": "gdpr"
        }
    ],
    "demographic_questions": null,
    "departments": [
        {
            "child_ids": [
            ],
            "id": 284919,
            "name": "Eng - Core Experience (Sub Team)",
            "parent_id": 68343
        }
    ],
    "education": "education_required",
    "employment": "employment_required",
    "first_published": "2026-01-28T16:43:14-05:00",
    "id": 7469391,
    "internal_job_id": 3317200,
    "language": "en",
    "location": {
        "name": "Remote - Canada: Select locations"
    },
    "location_questions": [
    ],
    "metadata": [
        {
            "id": 397108,
            "name": "Recruiting Team Responsible",
            "value": "Engineering Recruiting",
            "value_type": "single_select"
        },
        {
            "id": 1993612,
            "name": "Weighted Value",
            "value": null,
            "value_type": "single_select"
        },
        {
            "id": 397072,
            "name": "Parent Job ID",
            "value": null,
            "value_type": "single_select"
        },
        {
            "id": 397073,
            "name": "Active Until Date",
            "value": "",
            "value_type": "date"
        },
        {
            "id": 31703,
            "name": "Employment Type",
            "value": "Regular",
            "value_type": "single_select"
        },
        {
            "id": 29942941,
            "name": "Time Type",
            "value": "Full Time",
            "value_type": "single_select"
        },
        {
            "id": 3465818,
            "name": "Location Cost Tier",
            "value": "Mid",
            "value_type": "single_select"
        },
        {
            "id": 696737,
            "name": "Skillset",
            "value": "Mobile SWE (Android)",
            "value_type": "single_select"
        },
        {
            "id": 113830,
            "name": "Dropboxer Level",
            "value": "IC3",
            "value_type": "single_select"
        },
        {
            "id": 54678,
            "name": "Career Page Allocation",
            "value": "Engineering",
            "value_type": "single_select"
        }
    ],
    "offices": [
        {
            "child_ids": [
            ],
            "id": 84598,
            "location": null,
            "name": "Canada",
            "parent_id": 43633
        },
        {
            "child_ids": [
            ],
            "id": 74046,
            "location": null,
            "name": "US",
            "parent_id": 43633
        }
    ],
    "questions": [
        {
            "description": null,
            "fields": [
                {
                    "name": "first_name",
                    "type": "input_text",
                    "values": [
                    ]
                }
            ],
            "label": "First Name",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "last_name",
                    "type": "input_text",
                    "values": [
                    ]
                }
            ],
            "label": "Last Name",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "email",
                    "type": "input_text",
                    "values": [
                    ]
                }
            ],
            "label": "Email",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "phone",
                    "type": "input_text",
                    "values": [
                    ]
                }
            ],
            "label": "Phone",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "resume",
                    "type": "input_file",
                    "values": [
                    ]
                },
                {
                    "name": "resume_text",
                    "type": "textarea",
                    "values": [
                    ]
                }
            ],
            "label": "Resume/CV",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "cover_letter",
                    "type": "input_file",
                    "values": [
                    ]
                },
                {
                    "name": "cover_letter_text",
                    "type": "textarea",
                    "values": [
                    ]
                }
            ],
            "label": "Cover Letter",
            "required": false
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153291",
                    "type": "input_text",
                    "values": [
                    ]
                }
            ],
            "label": "LinkedIn Profile",
            "required": false
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153292",
                    "type": "input_text",
                    "values": [
                    ]
                }
            ],
            "label": "Website",
            "required": false
        },
        {
            "description": "<p>Please confirm your legal first name.</p>",
            "fields": [
                {
                    "name": "question_62153293",
                    "type": "input_text",
                    "values": [
                    ]
                }
            ],
            "label": "What is your legal first name?",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153294",
                    "type": "multi_value_single_select",
                    "values": [
                        {
                            "label": "She / Her / Hers",
                            "value": 611720129
                        },
                        {
                            "label": "He / Him / His",
                            "value": 611720130
                        }
                    ]
                }
            ],
            "label": "What are your personal pronouns?",
            "required": false
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153295",
                    "type": "multi_value_single_select",
                    "values": [
                        {
                            "label": "Australia",
                            "value": 611720136
                        },
                        {
                            "label": "Canada - Alberta",
                            "value": 611720137
                        }
                    ]
                }
            ],
            "label": "Current Location",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153296",
                    "type": "multi_value_single_select",
                    "values": [
                        {
                            "label": "I am authorized to work for any employer in the country",
                            "value": 611720214
                        },
                        {
                            "label": "My current work authorization requires a renewal or sponsorship now",
                            "value": 611720215
                        }
                    ]
                }
            ],
            "label": "Are you currently authorized to work for any employer in the country outlined for this role?",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153297[]",
                    "type": "multi_value_multi_select",
                    "values": [
                        {
                            "label": "BuiltIn",
                            "value": 611720217
                        },
                        {
                            "label": "Contacted by Recruiter",
                            "value": 611720218
                        }
                    ]
                }
            ],
            "label": "How did you hear about this role? (Please select all that apply)",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153298",
                    "type": "multi_value_single_select",
                    "values": [
                        {
                            "label": "Yes, former employee",
                            "value": 611720231
                        },
                        {
                            "label": "No, I have not previously worked for Dropbox",
                            "value": 611720233
                        }
                    ]
                }
            ],
            "label": "Have you previously worked for Dropbox?",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153299",
                    "type": "multi_value_single_select",
                    "values": [
                        {
                            "label": "Yes",
                            "value": 1
                        },
                        {
                            "label": "No",
                            "value": 0
                        }
                    ]
                }
            ],
            "label": "Do you have at least 5-9 years of full time relevant working experience?",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153300",
                    "type": "multi_value_single_select",
                    "values": [
                        {
                            "label": "Yes",
                            "value": 1
                        },
                        {
                            "label": "No",
                            "value": 0
                        }
                    ]
                }
            ],
            "label": "Please email me about future job openings",
            "required": true
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153301",
                    "type": "multi_value_single_select",
                    "values": [
                        {
                            "label": "High Cost",
                            "value": 611720234
                        },
                        {
                            "label": "Mid Cost",
                            "value": 611720235
                        },
                        {
                            "label": "Low Cost",
                            "value": 611720236
                        }
                    ]
                }
            ],
            "label": "Location Cost Tier",
            "required": false
        },
        {
            "description": null,
            "fields": [
                {
                    "name": "question_62153302",
                    "type": "input_text",
                    "values": [
                    ]
                }
            ],
            "label": "Fingerprint",
            "required": false
        }
    ],
    "requisition_id": "R11396",
    "title": "Android Software Engineer, Mobile Experience",
    "updated_at": "2026-04-10T12:45:13-04:00"
}
```
If `"education": "education_required"` then the form needs to add the Education questions.

If `"employment": "employment_required"` then the form needs to add the Work Experience (Employment) questions

Both these fields are optional and may not be present.

See https://developers.greenhouse.io/job-board.html#submit-an-application

## Linked Projects

`Ph.Import.Ats.GreenHouse` is where the import is triggered and mapping is done. 

This is also where all DI registration is performed - in `Ph.Import.Ats.Greenhouse.GreenhouseComposer`.

## Internal Documentation

https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/103415946/Greenhouse+ATS

### iFrame Forms

https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/100302879/Greenhouse+Application+Form+Embedding+iFrame
