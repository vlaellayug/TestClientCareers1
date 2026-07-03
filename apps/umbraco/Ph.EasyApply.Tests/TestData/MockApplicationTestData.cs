using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.Tests.TestData
{
    internal static class MockApplicationTestData
    {
        public static ApplicationFormResponse CreateGreenhouseForm()
        {
            return new ApplicationFormResponse
            {
                FormId = "greenhouse-123",
                Provider = "greenhouse",
                Locale = "en-GB",
                Job = new ApplicationJobDto
                {
                    JobId = "123",
                    JobReference = "GH-123",
                    JobTitle = "Designer"
                },
                Features = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                {
                    ["dynamicSourceEnabled"] = true
                },
                DataSources = new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase)
                {
                    ["educationSchools"] = new ApplicationDataSourceDto
                    {
                        SourceMode = "lookup",
                        Transport = new ApplicationDataSourceTransportDto
                        {
                            OperationRef = "lookupEducationSchools"
                        }
                    }
                },
                Sections =
                [
                    new ApplicationSectionDto
                    {
                        Id = "cv",
                        Heading = "CV",
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "cvFile",
                                Name = "cvFile",
                                ControlType = "file",
                                DataType = "file",
                                Required = true
                            }
                        ]
                    },
                    new ApplicationSectionDto
                    {
                        Id = "candidate",
                        Heading = "Candidate",
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "firstName",
                                Name = "firstName",
                                ControlType = "text",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "lastName",
                                Name = "lastName",
                                ControlType = "text",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "emailAddress",
                                Name = "emailAddress",
                                ControlType = "email",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "applicantSource",
                                Name = "applicantSource",
                                ControlType = "hidden",
                                DataType = "string",
                                UiHints = new ApplicationUiHintsDto
                                {
                                    FallbackValue = "LinkedIn"
                                }
                            }
                        ]
                    },
                    new ApplicationSectionDto
                    {
                        Id = "screening",
                        Heading = "Questions",
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "question-portfolio",
                                Name = "question-portfolio",
                                ControlType = "url",
                                DataType = "string",
                                Required = false,
                                QuestionMetadata = new ApplicationQuestionMetadataDto
                                {
                                    QuestionKey = "portfolio",
                                    QuestionType = "input_text"
                                }
                            },
                            new ApplicationFieldDto
                            {
                                Id = "question-location",
                                Name = "question-location",
                                ControlType = "dropdown",
                                DataType = "string",
                                Required = true,
                                Options =
                                [
                                    new ApplicationOptionDto { Value = "uk", Label = "United Kingdom" },
                                    new ApplicationOptionDto { Value = "us", Label = "United States" }
                                ],
                                QuestionMetadata = new ApplicationQuestionMetadataDto
                                {
                                    QuestionKey = "location_question",
                                    QuestionType = "multi_value_single_select"
                                }
                            }
                        ]
                    },
                    new ApplicationSectionDto
                    {
                        Id = "educationExperience",
                        Heading = "Education",
                        GroupType = "repeatable",
                        Step = new ApplicationStepDto
                        {
                            Optional = true,
                            RemoveIfEmpty = true
                        },
                        RepeatableConfig = new ApplicationRepeatableConfigDto
                        {
                            MinEntries = 0,
                            AtLeastOneRequired = false
                        },
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "schoolNameId",
                                Name = "schoolNameId",
                                ControlType = "dropdown",
                                DataType = "string",
                                Required = true,
                                DataSourceRef = "educationSchools"
                            }
                        ]
                    }
                ]
            };
        }

        public static ApplicationFormResponse CreateWorkdayForm()
        {
            return new ApplicationFormResponse
            {
                FormId = "workday-456",
                Provider = "workday",
                Locale = "en-GB",
                Job = new ApplicationJobDto
                {
                    JobId = "456",
                    JobReference = "WD-456",
                    JobTitle = "Engineer"
                },
                Features = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                {
                    ["crmCandidateCreationEnabled"] = true
                },
                DataSources = new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase)
                {
                    ["regions"] = new ApplicationDataSourceDto
                    {
                        SourceMode = "list",
                        Transport = new ApplicationDataSourceTransportDto
                        {
                            OperationRef = "lookupRegions",
                            QueryParams =
                            [
                                new ApplicationQueryParameterDto
                                {
                                    Name = "countryCode",
                                    Source = "field",
                                    FieldId = "country"
                                }
                            ]
                        }
                    }
                },
                Sections =
                [
                    new ApplicationSectionDto
                    {
                        Id = "candidate",
                        Heading = "Candidate",
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "firstName",
                                Name = "firstName",
                                ControlType = "text",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "emailAddress",
                                Name = "emailAddress",
                                ControlType = "email",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "country",
                                Name = "country",
                                ControlType = "text",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "regionCode",
                                Name = "regionCode",
                                ControlType = "dropdown",
                                DataType = "string",
                                Required = true,
                                DataSourceRef = "regions"
                            },
                            new ApplicationFieldDto
                            {
                                Id = "crmCandidateConsent",
                                Name = "crmCandidateConsent",
                                ControlType = "checkbox",
                                DataType = "boolean",
                                Required = false,
                                Visibility = new ApplicationVisibilityDto
                                {
                                    All =
                                    [
                                        new ApplicationVisibilityRuleDto
                                        {
                                            Type = "featureFlag",
                                            Flag = "crmCandidateCreationEnabled"
                                        }
                                    ]
                                }
                            }
                        ]
                    },
                    new ApplicationSectionDto
                    {
                        Id = "workExperience",
                        Heading = "Work Experience",
                        GroupType = "repeatable",
                        Step = new ApplicationStepDto
                        {
                            Optional = true,
                            RemoveIfEmpty = true
                        },
                        RepeatableConfig = new ApplicationRepeatableConfigDto
                        {
                            MinEntries = 0,
                            AtLeastOneRequired = false
                        },
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "jobTitle",
                                Name = "jobTitle",
                                ControlType = "text",
                                DataType = "string",
                                Required = true
                            }
                        ]
                    }
                ]
            };
        }

        public static ApplicationFormResponse CreateWorkdayFormWithContactFields()
        {
            return new ApplicationFormResponse
            {
                FormId = "workday-457",
                Provider = "workday",
                Locale = "en-US",
                Job = new ApplicationJobDto
                {
                    JobId = "457",
                    JobReference = "WD-457",
                    JobTitle = "Engineer"
                },
                Features = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                {
                    ["crmCandidateCreationEnabled"] = true
                },
                DataSources = new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase)
                {
                    ["regions"] = new ApplicationDataSourceDto
                    {
                        SourceMode = "list",
                        Transport = new ApplicationDataSourceTransportDto
                        {
                            OperationRef = "lookupRegions",
                            QueryParams =
                            [
                                new ApplicationQueryParameterDto
                                {
                                    Name = "countryCode",
                                    Source = "field",
                                    FieldId = "country"
                                }
                            ]
                        }
                    }
                },
                Sections =
                [
                    new ApplicationSectionDto
                    {
                        Id = "candidate",
                        Heading = "Candidate",
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "firstName",
                                Name = "firstName",
                                ControlType = "text",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "emailAddress",
                                Name = "emailAddress",
                                ControlType = "email",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "phoneNumber",
                                Name = "phoneNumber",
                                ControlType = "tel",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "addressLine1",
                                Name = "addressLine1",
                                ControlType = "text",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "city",
                                Name = "city",
                                ControlType = "text",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "postCode",
                                Name = "postCode",
                                ControlType = "text",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "country",
                                Name = "country",
                                ControlType = "text",
                                DataType = "string",
                                Required = true
                            },
                            new ApplicationFieldDto
                            {
                                Id = "regionCode",
                                Name = "regionCode",
                                ControlType = "dropdown",
                                DataType = "string",
                                Required = true,
                                DataSourceRef = "regions"
                            }
                        ]
                    }
                ]
            };
        }

        public static ApplicationFormResponse CreateWorkdayFormWithNumericQuestion()
        {
            return new ApplicationFormResponse
            {
                FormId = "workday-789",
                Provider = "workday",
                Locale = "en-GB",
                Job = new ApplicationJobDto
                {
                    JobId = "789",
                    JobReference = "WD-789",
                    JobTitle = "Analyst"
                },
                Sections =
                [
                    new ApplicationSectionDto
                    {
                        Id = "questionnaire",
                        Heading = "Questionnaire",
                        Elements =
                        [
                            new ApplicationFieldDto
                            {
                                Id = "question-numeric",
                                Name = "question-numeric",
                                ControlType = "text",
                                DataType = "string",
                                Required = true,
                                QuestionMetadata = new ApplicationQuestionMetadataDto
                                {
                                    QuestionKey = "numeric-question",
                                    QuestionSetKey = "question-set-1",
                                    QuestionType = "NUMERIC",
                                    QuestionOrder = "0",
                                    DisplayOrder = 0
                                }
                            }
                        ]
                    }
                ]
            };
        }

        public static ApplicationSubmitRequest CreateWorkdayQuestionnaireSubmissionWithRawOrder()
        {
            return new ApplicationSubmitRequest
            {
                FormId = "workday-R0019205",
                JobId = "r0019205",
                Values =
                [
                    new ApplicationSubmissionValueDto
                    {
                        FieldId = "firstName",
                        Name = "firstName",
                        Value = "Test"
                    },
                    new ApplicationSubmissionValueDto
                    {
                        FieldId = "lastName",
                        Name = "lastName",
                        Value = "Candidate"
                    },
                    new ApplicationSubmissionValueDto
                    {
                        FieldId = "emailAddress",
                        Name = "emailAddress",
                        Value = "test@example.com"
                    },
                    new ApplicationSubmissionValueDto
                    {
                        FieldId = "question-d9041db9e0141000b69c1037b17b0000",
                        Name = "question-d9041db9e0141000b69c1037b17b0000",
                        Value = "QUESTION_MULTIPLE_CHOICE_ANSWER-3-1470",
                        QuestionMetadata = new ApplicationQuestionMetadataDto
                        {
                            QuestionKey = "d9041db9e0141000b69c1037b17b0000",
                            QuestionSetKey = "d9041db9e0141000b69c0f9df43d0000",
                            QuestionType = "MULTIPLE_CHOICE_SINGLE_SELECT",
                            QuestionOrder = "a",
                            DisplayOrder = 0
                        }
                    }
                ],
                Files = [],
                Meta = new Dictionary<string, string?>()
            };
        }
    }
}
