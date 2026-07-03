# SuccessFactors ATS Integration

## Entity Structure

The `JobRequisition` entity serves as the central data model for managing open job postings, encompassing administrative, financial, operational, and structural details. The metadata reflects all configured system, standard, and custom fields across all active requisition templates.

In essence, the `JobRequisition` object is like a master configuration document that pulls in metadata from internal HR systems and links out to related sub-documents—such as the translated text (`JobRequisitionLocale`) and the publication schedules (`JobRequisitionPosting`)—to form the complete definition of the job opening.

Below is an explanation of key fields within the `SFOData.JobRequisition` object, derived from the entity definition and property listings:

## Identifiers & Core Metadata

| Field Name | Type (OData) | Purpose and Representation |
|---------|--------------|----------------------------|
| jobReqId | string (int64) | The system-issued unique numerical identifier and business key for the requisition record. |
| formDataId | string (int64) | A unique identifier for the form data. |
| jobReqGUId | string | The universally unique identifier (GUID) for the job requisition. |
| templateId | string (int64) | The unique ID of the requisition template used to create the job. |
| appTemplateId | string (int64) | The ID of the associated application template. |
| jobCode | string | Auto-populated value from Families and Roles library; serves as the unique ID linking Families and Roles data to Job Classification Foundation Object data. |
| jobRole | string | Allows users to update the requisition using the Browse Families and Roles option within Job Profile Builder integration. |

## Status, Dates & Metrics

| Field Name | Type (OData) | Purpose and Representation |
|---------|--------------|----------------------------|
| internalStatus | string | Internal processing status of the requisition: 0 (Preapproved), 1 (Approved), 2 (Closed). |
| deleted | string | Indicates if the requisition is deleted: 1 = deleted, 0 = not deleted. |
| statusSetId | string (int64) | ID referencing the application status set applied to the job requisition. |
| createdDateTime | string (date/time) | Date and time when the requisition record was created. |
| lastModifiedDateTime | string (date/time) | Date and time of the last modification to the requisition. |
| formDueDate | string (date/time) | Used to send reminder notifications for requisition approvals. |
| jobStartDate | string (date/time) | Required field used to validate Foundation Objects and Generic Objects as of this date. |
| numberOpenings | string (decimal) | Number of openings for the requisition; automatically reduced when a candidate is hired. |
| openingsFilled | string (int64) | Total number of openings filled for the requisition. |
| timeToFill | string (int64) | Automatically calculated time taken to fill the position based on configured dates. |
| age | string (int64) | Automatically calculated requisition age based on the selected Start Date. |

## Job Content & Localization

| Field Name | Type (OData) | Purpose and Representation |
|---------|--------------|----------------------------|
| title | string | Internal job title displayed as the clickable link in the UI. |
| extTitle | string | Title used for the external job posting. |
| defaultLanguage | string | Determines the default posting language of the requisition. |
| workHours | string | Stores information regarding required work hours. |
| industry | enum | Used in integrations; values managed in Admin Center (Set Up Job Board Options). |
| function | text | Used in integrations; typically appears as a type-ahead prompt in the UI. |

## Financial & Compensation

| Field Name | Type (OData) | Purpose and Representation |
|---------|--------------|----------------------------|
| currency | string | ISO three-character currency code controlling currency display for compensation fields. |
| salaryMin | string (decimal) | Minimum salary offered for the job. |
| salaryMax | string (decimal) | Maximum salary offered for the job. |
| salaryBase | string (decimal) | Base salary amount. |
| costOfHire | string (decimal) | Used in legacy Source Quality report; no automated cost tracking supported. |
| targetBonusAmount | string (decimal) | Targeted bonus amount. |

## Location & Geography

| Field Name | Type (OData) | Purpose and Representation |
|---------|--------------|----------------------------|
| country | string | Country/region code; values controlled in Admin Center. |
| stateProvince | string | State/province, typically derived from standard state lists. |
| city | string | City information for the job location. |
| postalcode | string | Postal code used in integrations and radial searches. |
| location | enum | Standard enum automatically derived from the application user database. |
| department | enum | Department enum derived from the application user database. |
| division | enum | Division enum derived from the application user database. |

## Custom Data Fields

| Field Name | Type (OData) | Purpose and Representation |
|---------|--------------|----------------------------|
| customString1–customString15 | string (jobCode) | Custom attributes for unique data, often auto-populated via Job Code Entity mapping. |
| customLong1–customLong5 | string (jobCode) | Custom numeric fields intended to store whole integer values. |
| customDate1–customDate5 | string (jobCode) | Custom fields used to capture date information. |

## Navigation Properties (Related Entities)

Navigation properties link the core **JobRequisition** entity to related entities holding supplementary data.

| Navigation Property Name | Related Entity | Purpose and Representation |
|------------------------|----------------|----------------------------|
| jobReqLocale | JobRequisitionLocale | Localized/translated posting content such as jobTitle, jobDescription, extJobDescHeader, and extJobDescFooter. |
| jobReqPostings | JobRequisitionPosting | Publication status and scheduling across job boards (boardId, postStartDate, postingStatus). |
| questions | JobReqQuestion | General definition of questions associated with the requisition. |
| jobReqScreeningQuestions | JobReqScreeningQuestion | Configured screening questions including required flags, disqualifiers, and scoring. |
| hiringManager, recruiter, approver, etc. | JobRequisitionOperator | Users assigned to predefined recruiting operator roles on the requisition. |
| hiringManagerTeamGroup, recruiterTeamGroup, etc. | JobRequisitionGroupOperator | Groups of users associated with team roles on the requisition. |

## JSON Shapes

### Requisition (without any expansion)

Note the exact fields will depend on the data dicitonary and so can vary between tenants:

```json
{
    "d": {
        "__metadata": {
            "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)",
            "type": "SFOData.JobRequisition"
        },
        "jobReqId": "3223",
        "templateType": "JOB_REQ",
        "isDraft": null,
        "corporatePosting": false,
        "createdDateTime": "/Date(1660832961000+0000)/",
        "jobCode": "50080759",
        "parentJobReqId": null,
        "salaryMax": "634.4",
        "vacancyBrief_Evergreen": null,
        "vacancyBriefLiveDate": null,
        "cust_instr_posting": null,
        "salaryMin": "634.4",
        "closedDateTime": "/Date(1663764958000+0000)/",
        "vacancyBrief_Department": null,
        "cust_instr_operators": null,
        "numberOpenings": "1",
        "intranetPosting": false,
        "jobPostingURL": "https://career2.successfactors.eu//sfcareer/jobreqcareer?jobId=3223&company=warburtons&username=",
        "ratedApplicantCount": "0",
        "Avg_wk_wage": null,
        "vacancyBriefInterviewers": null,
        "vacancyBrief_reason": null,
        "cust_instr_VacancyBrief": null,
        "cust_instr_position": null,
        "postingEndDate": "16/09/22",
        "defaultLanguage": "en_GB",
        "permanentFixed": "Permanent",
        "weekly_wage": null,
        "fte": "1",
        "currency": "GBP",
        "vacancyBrief_describe": null,
        "emailprimaryONB": true,
        "vacancyBriefCloseDate": null,
        "cust_instr_compensation": null,
        "timeToFill": null,
        "jobLevel": "Team Member",
        "jobReqGUId": null,
        "deleted": "Not Deleted",
        "reverseScale": "1",
        "vacancyBrief_IdealCandidate": null,
        "statusSetId": "201",
        "country": "United Kingdom",
        "lastModifiedDateTime": "/Date(1663764958000+0000)/",
        "erpAmount": null,
        "swh": "39",
        "vacancyBriefInterviewLocation": null,
        "templateId": "244",
        "openingsFilled": "1",
        "formDueDate": "/Date(1660953600000+0000)/",
        "formDataId": "14195",
        "assessRatingScaleName": "Recruiting Rating Scale",
        "overallScaleName": null,
        "ohc": null,
        "evergreen": false,
        "eventReason": "HIRNEW",
        "internalStatus": "Closed",
        "vacancyBrief_date": null,
        "vacancyBriefInterview_Dates": null,
        "vacancyBriefAdditionalInformation": null,
        "cust_instr_header": null,
        "appTemplateId": "242",
        "lastModifiedProxyUserId": null,
        "positionNumber": null,
        "vacancyBrief_IntExt": "External Only",
        "sfstd_jobReqType": "Standard",
        "ifFixed": null,
        "lastModifiedBy": "IIMADE",
        "contractEndDate": null,
        "candidateProgress": "257",
        "templateName": "Job Requisition - Drivers",
        "vacancyBrief_Attraction": null,
        "hotJob": false,
        "age": "33",
        "routeMap": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/routeMap"
            }
        },
        "currentOwner": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/currentOwner"
            }
        },
        "vacancyBrief_meetings": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/vacancyBrief_meetings"
            }
        },
        "permanentFixedContract": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/permanentFixedContract"
            }
        },
        "jobProfile": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/jobProfile"
            }
        },
        "lastModifiedProxyUserNav": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/lastModifiedProxyUserNav"
            }
        },
        "jobReqPostings": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/jobReqPostings"
            }
        },
        "division_obj": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/division_obj"
            }
        },
        "legalEntity_obj": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/legalEntity_obj"
            }
        },
        "hiringManagerTeam": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/hiringManagerTeam"
            }
        },
        "jobgrade_obj": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/jobgrade_obj"
            }
        },
        "jobReqFwdCandidates": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/jobReqFwdCandidates"
            }
        },
        "vpOfStaffingTeamGroup": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/vpOfStaffingTeamGroup"
            }
        },
        "recruiterTeam": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/recruiterTeam"
            }
        },
        "vacancyBrief_Difficult": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/vacancyBrief_Difficult"
            }
        },
        "status": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/status"
            }
        },
        "vacancyBriefInterviewType": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/vacancyBriefInterviewType"
            }
        },
        "Pay_class": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/Pay_class"
            }
        },
        "frequency_obj": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/frequency_obj"
            }
        },
        "jobApplications": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/jobApplications"
            }
        },
        "approver": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/approver"
            }
        },
        "interviewGuide": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/interviewGuide"
            }
        },
        "jobReqLocale": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/jobReqLocale"
            }
        },
        "postingEmploymentType": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/postingEmploymentType"
            }
        },
        "customcountry": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/customcountry"
            }
        },
        "questions": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/questions"
            }
        },
        "assessment": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/assessment"
            }
        },
        "coordinatorTeamGroup": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/coordinatorTeamGroup"
            }
        },
        "coordinator": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/coordinator"
            }
        },
        "costCenter_obj": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/costCenter_obj"
            }
        },
        "businessUnit_obj": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/businessUnit_obj"
            }
        },
        "hiringManager": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/hiringManager"
            }
        },
        "recruiterTeamGroup": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/recruiterTeamGroup"
            }
        },
        "vpOfStaffingTeam": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/vpOfStaffingTeam"
            }
        },
        "JobFunction_obj": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/JobFunction_obj"
            }
        },
        "location_objlist": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/location_objlist"
            }
        },
        "vacancyBriefNeededSupport": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/vacancyBriefNeededSupport"
            }
        },
        "hiringManagerTeamGroup": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/hiringManagerTeamGroup"
            }
        },
        "originator": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/originator"
            }
        },
        "vpOfStaffing": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/vpOfStaffing"
            }
        },
        "lastModifiedByNav": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/lastModifiedByNav"
            }
        },
        "jobReqScreeningQuestions": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/jobReqScreeningQuestions"
            }
        },
        "coordinatorTeam": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/coordinatorTeam"
            }
        },
        "employmentType": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/employmentType"
            }
        },
        "location_obj": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/location_obj"
            }
        },
        "recruiter": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/recruiter"
            }
        },
        "std_position_objlist": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/std_position_objlist"
            }
        },
        "competencies": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/competencies"
            }
        },
        "department_obj": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/department_obj"
            }
        },
        "secondRecruiter": {
            "__deferred": {
                "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(3223L)/secondRecruiter"
            }
        }
    }
}
```

### Job Requisition Locale (unexpanded)

```json
{
    "__metadata": {
        "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisitionLocale(1018L)",
        "type": "SFOData.JobRequisitionLocale"
    },
    "jobReqLocalId": "1018",
    "jobReqId": "1018",
    "extJobDescFooter": "<p>....</p>",
    "jobTitle": "Class 2 Delivery Driver",
    "externalTitle": "Class 2 Delivery Driver",
    "locale": "en_GB",
    "externalJobDescription": "....",
    "intJobDescHeader": null,
    "intJobDescFooter": "....",
    "jobDescription": "....",
    "extJobDescHeader": "....",
    "status": null,
    "jobRequisition": {
        "__deferred": {
            "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisitionLocale(1018L)/jobRequisition"
        }
    }
}
```

### Picklist (expanded labels)

```json
{
    "d": {
        "results": [
            {
                "__metadata": {
                    "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistOption(50698L)",
                    "type": "SFOData.PicklistOption"
                },
                "id": "50698",
                "minValue": "0",
                "externalCode": "BRY",
                "maxValue": "0",
                "optionValue": "-1",
                "sortOrder": 31,
                "mdfExternalCode": "BRY",
                "status": "ACTIVE",
                "parentPicklistOption": {
                    "__deferred": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistOption(50698L)/parentPicklistOption"
                    }
                },
                "picklistLabels": {
                    "results": [
                        {
                            "__metadata": {
                                "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistLabel(locale='en_US',optionId=50698L)",
                                "type": "SFOData.PicklistLabel"
                            },
                            "optionId": "50698",
                            "locale": "en_US",
                            "id": "77002",
                            "label": "Bromley",
                            "picklistOption": {
                                "__deferred": {
                                    "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistLabel(locale='en_US',optionId=50698L)/picklistOption"
                                }
                            }
                        },
                        {
                            "__metadata": {
                                "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistLabel(locale='en_GB',optionId=50698L)",
                                "type": "SFOData.PicklistLabel"
                            },
                            "optionId": "50698",
                            "locale": "en_GB",
                            "id": "77001",
                            "label": "Bromley",
                            "picklistOption": {
                                "__deferred": {
                                    "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistLabel(locale='en_GB',optionId=50698L)/picklistOption"
                                }
                            }
                        }
                    ]
                },
                "picklist": {
                    "__deferred": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistOption(50698L)/picklist"
                    }
                },
                "childPicklistOptions": {
                    "__deferred": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistOption(50698L)/childPicklistOptions"
                    }
                }
            },
            {
                "__metadata": {
                    "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistOption(50699L)",
                    "type": "SFOData.PicklistOption"
                },
                "id": "50699",
                "minValue": "0",
                "externalCode": "MDW",
                "maxValue": "0",
                "optionValue": "-1",
                "sortOrder": 126,
                "mdfExternalCode": "MDW",
                "status": "ACTIVE",
                "parentPicklistOption": {
                    "__deferred": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistOption(50699L)/parentPicklistOption"
                    }
                },
                "picklistLabels": {
                    "results": [
                        {
                            "__metadata": {
                                "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistLabel(locale='en_GB',optionId=50699L)",
                                "type": "SFOData.PicklistLabel"
                            },
                            "optionId": "50699",
                            "locale": "en_GB",
                            "id": "76755",
                            "label": "Medway",
                            "picklistOption": {
                                "__deferred": {
                                    "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistLabel(locale='en_GB',optionId=50699L)/picklistOption"
                                }
                            }
                        },
                        {
                            "__metadata": {
                                "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistLabel(locale='en_US',optionId=50699L)",
                                "type": "SFOData.PicklistLabel"
                            },
                            "optionId": "50699",
                            "locale": "en_US",
                            "id": "76756",
                            "label": "Medway",
                            "picklistOption": {
                                "__deferred": {
                                    "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistLabel(locale='en_US',optionId=50699L)/picklistOption"
                                }
                            }
                        }
                    ]
                },
                "picklist": {
                    "__deferred": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistOption(50699L)/picklist"
                    }
                },
                "childPicklistOptions": {
                    "__deferred": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/PicklistOption(50699L)/childPicklistOptions"
                    }
                }
            }
        ]
    }
}
```

### Job with Screening Questions

```json
{
    "d": {
        "__metadata": {
            "uri": "https://api2preview.sapsf.eu/odata/v2/JobRequisition(262L)",
            "type": "SFOData.JobRequisition"
        },
        "jobReqId": "262",
        "jobReqScreeningQuestions": {
            "results": [
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=1L)",
                        "type": "SFOData.JobReqScreeningQuestion"
                    },
                    "jobReqId": "262",
                    "locale": "en_GB",
                    "order": "1",
                    "expectedAnswerValue": "0.0",
                    "questionDescription": null,
                    "questionId": "431",
                    "questionWeight": "0.0",
                    "questionName": "Are you able to work a flexible shift pattern working that may include days, nights, weekends and Bank Holidays?",
                    "required": true,
                    "disqualifier": true,
                    "score": false,
                    "expectedDir": null,
                    "questionParentId": "-1",
                    "ratingScale": null,
                    "questionParentResponse": "",
                    "questionType": "QUESTION_MULTI_CHOICE",
                    "maxLength": null,
                    "jobRequisition": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=1L)/jobRequisition"
                        }
                    },
                    "choices": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=1L)/choices"
                        }
                    }
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=2L)",
                        "type": "SFOData.JobReqScreeningQuestion"
                    },
                    "jobReqId": "262",
                    "locale": "en_GB",
                    "order": "2",
                    "expectedAnswerValue": "0.0",
                    "questionDescription": null,
                    "questionId": "433",
                    "questionWeight": "0.0",
                    "questionName": "Are you aware that this is a physically demanding role which will involve some manual handling up to 20kg?",
                    "required": true,
                    "disqualifier": true,
                    "score": false,
                    "expectedDir": null,
                    "questionParentId": "-1",
                    "ratingScale": null,
                    "questionParentResponse": "",
                    "questionType": "QUESTION_MULTI_CHOICE",
                    "maxLength": null,
                    "jobRequisition": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=2L)/jobRequisition"
                        }
                    },
                    "choices": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=2L)/choices"
                        }
                    }
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=3L)",
                        "type": "SFOData.JobReqScreeningQuestion"
                    },
                    "jobReqId": "262",
                    "locale": "en_GB",
                    "order": "3",
                    "expectedAnswerValue": "0.0",
                    "questionDescription": null,
                    "questionId": "435",
                    "questionWeight": "0.0",
                    "questionName": "Are you comfortable following written instructions?",
                    "required": true,
                    "disqualifier": true,
                    "score": false,
                    "expectedDir": null,
                    "questionParentId": "-1",
                    "ratingScale": null,
                    "questionParentResponse": "",
                    "questionType": "QUESTION_MULTI_CHOICE",
                    "maxLength": null,
                    "jobRequisition": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=3L)/jobRequisition"
                        }
                    },
                    "choices": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=3L)/choices"
                        }
                    }
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=4L)",
                        "type": "SFOData.JobReqScreeningQuestion"
                    },
                    "jobReqId": "262",
                    "locale": "en_GB",
                    "order": "4",
                    "expectedAnswerValue": "0.0",
                    "questionDescription": null,
                    "questionId": "437",
                    "questionWeight": "0.0",
                    "questionName": "Are you happy to work in a noisy environment? (ear protection is provided)",
                    "required": true,
                    "disqualifier": true,
                    "score": false,
                    "expectedDir": null,
                    "questionParentId": "-1",
                    "ratingScale": null,
                    "questionParentResponse": "",
                    "questionType": "QUESTION_MULTI_CHOICE",
                    "maxLength": null,
                    "jobRequisition": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=4L)/jobRequisition"
                        }
                    },
                    "choices": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=4L)/choices"
                        }
                    }
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=5L)",
                        "type": "SFOData.JobReqScreeningQuestion"
                    },
                    "jobReqId": "262",
                    "locale": "en_GB",
                    "order": "5",
                    "expectedAnswerValue": null,
                    "questionDescription": null,
                    "questionId": "439",
                    "questionWeight": "0.0",
                    "questionName": "Describe a time you identified a way to improve something in the workplace, what was it and what did you do?",
                    "required": true,
                    "disqualifier": false,
                    "score": false,
                    "expectedDir": null,
                    "questionParentId": "-1",
                    "ratingScale": null,
                    "questionParentResponse": "",
                    "questionType": "QUESTION_TEXT",
                    "maxLength": "1000",
                    "jobRequisition": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=5L)/jobRequisition"
                        }
                    },
                    "choices": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=5L)/choices"
                        }
                    }
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=6L)",
                        "type": "SFOData.JobReqScreeningQuestion"
                    },
                    "jobReqId": "262",
                    "locale": "en_GB",
                    "order": "6",
                    "expectedAnswerValue": "0.0",
                    "questionDescription": null,
                    "questionId": "440",
                    "questionWeight": "0.0",
                    "questionName": "Do you have previous experience of working within a production, manufacturing, distribution or warehouse environment?",
                    "required": true,
                    "disqualifier": false,
                    "score": false,
                    "expectedDir": null,
                    "questionParentId": "-1",
                    "ratingScale": null,
                    "questionParentResponse": "",
                    "questionType": "QUESTION_MULTI_CHOICE",
                    "maxLength": null,
                    "jobRequisition": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=6L)/jobRequisition"
                        }
                    },
                    "choices": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=6L)/choices"
                        }
                    }
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=7L)",
                        "type": "SFOData.JobReqScreeningQuestion"
                    },
                    "jobReqId": "262",
                    "locale": "en_GB",
                    "order": "7",
                    "expectedAnswerValue": null,
                    "questionDescription": null,
                    "questionId": "441",
                    "questionWeight": "0.0",
                    "questionName": "Please describe a recent situation when you were a great team player and supported one or more of your colleagues?",
                    "required": true,
                    "disqualifier": false,
                    "score": false,
                    "expectedDir": null,
                    "questionParentId": "-1",
                    "ratingScale": null,
                    "questionParentResponse": "",
                    "questionType": "QUESTION_TEXT",
                    "maxLength": "1000",
                    "jobRequisition": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=7L)/jobRequisition"
                        }
                    },
                    "choices": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=7L)/choices"
                        }
                    }
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=8L)",
                        "type": "SFOData.JobReqScreeningQuestion"
                    },
                    "jobReqId": "262",
                    "locale": "en_GB",
                    "order": "8",
                    "expectedAnswerValue": null,
                    "questionDescription": null,
                    "questionId": "444",
                    "questionWeight": "0.0",
                    "questionName": "Please describe an occasion when you have ensured the safety of yourself and others?",
                    "required": true,
                    "disqualifier": false,
                    "score": false,
                    "expectedDir": null,
                    "questionParentId": "-1",
                    "ratingScale": null,
                    "questionParentResponse": "",
                    "questionType": "QUESTION_TEXT",
                    "maxLength": "1000",
                    "jobRequisition": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=8L)/jobRequisition"
                        }
                    },
                    "choices": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=8L)/choices"
                        }
                    }
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=9L)",
                        "type": "SFOData.JobReqScreeningQuestion"
                    },
                    "jobReqId": "262",
                    "locale": "en_GB",
                    "order": "9",
                    "expectedAnswerValue": null,
                    "questionDescription": null,
                    "questionId": "447",
                    "questionWeight": "0.0",
                    "questionName": "What skills and experience can you bring to this role?",
                    "required": true,
                    "disqualifier": false,
                    "score": false,
                    "expectedDir": null,
                    "questionParentId": "-1",
                    "ratingScale": null,
                    "questionParentResponse": "",
                    "questionType": "QUESTION_TEXT",
                    "maxLength": "1000",
                    "jobRequisition": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=9L)/jobRequisition"
                        }
                    },
                    "choices": {
                        "__deferred": {
                            "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqScreeningQuestion(jobReqId=262L,locale='en_GB',order=9L)/choices"
                        }
                    }
                }
            ]
        },
        "questions": {
            "results": [
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqQuestion(439L)",
                        "type": "SFOData.JobReqQuestion"
                    },
                    "questionId": "439",
                    "questionCategory": "Core",
                    "questionSource": "TEAM MEMBER",
                    "questionName": "Describe a time you identified a way to improve something in the workplace, what was it and what did you do?",
                    "questionType": "QUESTION_TEXT"
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqQuestion(440L)",
                        "type": "SFOData.JobReqQuestion"
                    },
                    "questionId": "440",
                    "questionCategory": "Core",
                    "questionSource": "TEAM MEMBER",
                    "questionName": "Do you have previous experience of working within a production, manufacturing, distribution or warehouse environment?",
                    "questionType": "QUESTION_MULTI_CHOICE"
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqQuestion(431L)",
                        "type": "SFOData.JobReqQuestion"
                    },
                    "questionId": "431",
                    "questionCategory": "Core",
                    "questionSource": "TEAM MEMBER",
                    "questionName": "Are you able to work a flexible shift pattern that may include days, nights, weekends and Bank Holidays?",
                    "questionType": "QUESTION_MULTI_CHOICE"
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqQuestion(441L)",
                        "type": "SFOData.JobReqQuestion"
                    },
                    "questionId": "441",
                    "questionCategory": "Core",
                    "questionSource": "TEAM MEMBER",
                    "questionName": "Please describe a recent situation when you were a great team player and supported one or more of your colleagues.",
                    "questionType": "QUESTION_TEXT"
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqQuestion(433L)",
                        "type": "SFOData.JobReqQuestion"
                    },
                    "questionId": "433",
                    "questionCategory": "Core",
                    "questionSource": "TEAM MEMBER",
                    "questionName": "Are you aware that this is a physically demanding role which will involve some manual handling up to 20kg in a noisy environment? (ear protection is provided).",
                    "questionType": "QUESTION_MULTI_CHOICE"
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqQuestion(444L)",
                        "type": "SFOData.JobReqQuestion"
                    },
                    "questionId": "444",
                    "questionCategory": "Core",
                    "questionSource": "TEAM MEMBER",
                    "questionName": "Please describe an occasion when you have ensured the safety of yourself and others.",
                    "questionType": "QUESTION_TEXT"
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqQuestion(435L)",
                        "type": "SFOData.JobReqQuestion"
                    },
                    "questionId": "435",
                    "questionCategory": "Core",
                    "questionSource": "TEAM MEMBER",
                    "questionName": "Are you comfortable following written instructions?",
                    "questionType": "QUESTION_MULTI_CHOICE"
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqQuestion(437L)",
                        "type": "SFOData.JobReqQuestion"
                    },
                    "questionId": "437",
                    "questionCategory": "Core",
                    "questionSource": "TEAM MEMBER",
                    "questionName": "Are you happy to work in a noisy environment? (ear protection is provided)",
                    "questionType": "QUESTION_MULTI_CHOICE"
                },
                {
                    "__metadata": {
                        "uri": "https://api2preview.sapsf.eu/odata/v2/JobReqQuestion(447L)",
                        "type": "SFOData.JobReqQuestion"
                    },
                    "questionId": "447",
                    "questionCategory": "Core",
                    "questionSource": "TEAM MEMBER",
                    "questionName": "What skills and experience can you bring to this role?",
                    "questionType": "QUESTION_TEXT"
                }
            ]
        }
    }
}
```

## Additional

Additional links and information

### SAP Help Portal

https://help.sap.com/docs/

### SAP Community

https://pages.community.sap.com/topics/successfactors

### SAP Support Portal

https://support.sap.com/en/index.html

### How Beamery Integrate

I found this information on how Beamery integrate with SuccessFactors. It may be useful to see how they do it.

https://support.beamery.com/hc/en-us/articles/21887039765521-SAP-SuccessFactors-Recruiting-Integration

### OData Best Practices

https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/odata-v2-best-practices

### Best Practices

https://community.sap.com/t5/human-capital-management-blog-posts-by-sap/demystifying-job-requisitions-integrations-with-sap-successfactors/ba-p/13761814

Job Requisition Integration Best Practices PDF:

https://d.dam.sap.com/a/QRfrLDY/IDP_SF_RCM_JobRequisitions_August_30_2023.pdf?rc=10

Candidate Sourceing Integration Best Practices PDF:

https://d.dam.sap.com/a/KtJqa2G/IDP_SF_RCM_CandidateSourcing_Aug_30_2023.pdf?rc=10



