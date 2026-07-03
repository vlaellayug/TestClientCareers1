using Ph.Ats.WorkdayDirect.Rest.Models.Report;
using Ph.Ats.WorkdayDirect.Soap.Models.Candidate.GetCandidatesResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;
using Ph.Ats.WorkdayDirect.Soap.Models.HR.GetJobFamilyGroupsResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.HR.GetLocationsResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.Integrations.GetReferencesResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetJobPostingsResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetJobRequisitionsResponse;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using BasicCandidateApplications = Ph.BasePackage.Models.CandidateApplications;

namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Used to map Workday SOAP API objects to more manageable models.
    /// </summary>
    public static class MappingExtensions
    {
        /// <summary>
        /// Maps a Workday job requisition to a more manageable Workday job model.
        /// </summary>
        /// <param name="req">The workday job requisition</param>
        /// <param name="evergeen">Whether this is an Evergreen job - default is not</param>
        /// <param name="usePostingLocation">
        /// When true, prefer the posting location references over the regular location references,
        /// falling back to the regular location when no posting location is present.
        /// </param>
        /// <returns>A WorkdayJob</returns>
        /// <exception cref="InvalidOperationException">Thrown if there is no WID for the job</exception>
        public static WorkdayJob ToWorkdayJob(this Job_Requisition req, bool evergeen = false, bool usePostingLocation = true)
        {
            // Shortcuts for nested data
            var data = req.Job_Requisition_Data;
            var detail = data.Job_Requisition_Detail_Data;
            var hiring = data.Hiring_Requirement_Data;
            var comp = data.Requisition_Compensation_Data;
            var orgAssignments = data.Organization_Data?.Organization_Assignments_Data;

            var job = new WorkdayJob
            {
                // Core identifiers
                Id = req.Job_Requisition_Reference.ID.TryGetWid(out var wid)
                    ? wid : throw new InvalidOperationException("Could not find a WID for the job Id"),
                Reference = req.Job_Requisition_Reference.ID.GetValueOrWid("Job_Requisition_ID"),

                // Basic details
                Title = detail.Job_Posting_Title ?? string.Empty,
                Status = new WorkdayField(data.Job_Requisition_Status_Reference, "Job_Requisition_Status_ID"),
                Summary = detail.Job_Description_Summary,
                Description = detail.Job_Description,
                AdditionalDescription = detail.Additional_Job_Description,
                AvailableForRecruiting = detail.Available_for_Recruiting,
                ConfidentialRequisition = detail.Confidential_Job_Requisition,

                // Template and dates
                JobApplicationTemplate = WorkdayField.Create(detail.Job_Application_Template_Reference, "Job_Application_Template_Reference_ID"),
                StartDate = hiring?.Recruiting_Start_Date,
                TargetHireDate = hiring?.Target_Hire_Date,

                // Hiring requirement fields
                JobProfile = WorkdayField.Create(hiring?.Job_Profile_Reference, "Job_Profile_ID"),
                WorkerType = WorkdayField.Create(hiring?.Worker_Type_Reference, "Worker_Type_ID"),
                RemoteType = WorkdayField.Create(hiring?.Remote_Type_Reference, "Job_Requisition_Remote_Type_ID"),
                PrimaryLocation = WorkdayField.Create(
                    usePostingLocation
                        ? hiring?.Primary_Job_Posting_Location_Reference ?? (IDList?)hiring?.Primary_Location_Reference
                        : hiring?.Primary_Location_Reference,
                    "Location_ID"),
                AdditionalLocations = (usePostingLocation && hiring?.Additional_Job_Posting_Location_Reference is { Count: > 0 } postingLocations
                        ? postingLocations.Cast<IDList>()
                        : hiring?.Additional_Locations_Reference ?? Enumerable.Empty<IDList>())
                    .Select(x => new WorkdayField(x, "Location_ID")).ToList(),
                TimeType = WorkdayField.Create(hiring?.Time_Type_Reference, "Position_Time_Type_ID"),
                ContractType = WorkdayField.Create(hiring?.Employee_Contract_Type_Reference, "Employee_Contract_Type_ID"),
                ScheduledWeeklyHours = int.TryParse(hiring?.Scheduled_Weekly_Hours, out var hrs) ? hrs : null,
                ShiftReference = WorkdayField.Create(hiring?.Work_Shift_Reference, "Work_Shift_ID"),
                SpotlightJob = hiring?.Spotlight_Job ?? false,

                // Position and questionnaires
                PositionReference = WorkdayField.Create(data.Position_Data?.Position_Reference?.FirstOrDefault(), "Position_ID"),
                InternalQuestionnaireReference = WorkdayField.Create(data.Questionnaire_Reference?.Questionnaire_for_Internal_Career_Site_Reference, "Reference_ID"),
                InternalSecondaryQuestionnaireReference = WorkdayField.Create(data.Questionnaire_Reference?.Secondary_Questionnaire_for_Internal_Career_Site_Reference, "Reference_ID"),
                ExternalQuestionnaireReference = WorkdayField.Create(data.Questionnaire_Reference?.Questionnaire_for_External_Career_Site_Reference, "Reference_ID"),
                ExternalSecondaryQuestionnaireReference = WorkdayField.Create(data.Questionnaire_Reference?.Secondary_Questionnaire_for_External_Career_Site_Reference, "Reference_ID"),

                // Organizational and compensation
                SupervisoryOrgReference = WorkdayField.Create(data.Supervisory_Organization_Reference, "Organization_Reference_ID"),
                CompanyAssignmentReference = MapOrganizationAssignment(orgAssignments?.Company_Assignment_Reference, "Company_Reference_ID"),
                CostCenterAssignmentReference = MapOrganizationAssignment(orgAssignments?.Cost_Center_Assignment_Reference, "Cost_Center_Reference_ID"),
                BusinessUnitAssignmentReference = MapOrganizationAssignment(orgAssignments?.Business_Unit_Assignment_Reference, "Business_Unit_ID"),
                PayPlan = comp?.Pay_Plan_Data?.ToWorkdayPayPlan(),
                Evergreen = evergeen
            };

            return job;
        }

        private static WorkdayField? MapOrganizationAssignment(IDList? idList, string primaryType)
        {
            if (idList == null)
            {
                return null;
            }

            if (!idList.ID.TryGetWid(out var wid))
            {
                throw new InvalidOperationException($"Could not find a WID for organization assignment type {primaryType}");
            }

            var value = idList.ID.GetValueOrDefault(primaryType);

            if (string.IsNullOrEmpty(value))
            {
                value = idList.ID.GetValueOrDefault("Organization_Reference_ID");
            }

            return new WorkdayField(wid, primaryType, value);
        }

        /// <summary>
        /// Maps a SOAP Location object to a WorkdayLocation model.
        /// </summary>
        /// <param name="l">The SOAP locaiton model</param>
        /// <returns>A Workday location</returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static WorkdayLocation ToWorkdayLocation(this Location l)
        {
            var addressData = l.Location_Data?.Contact_Data?.Address_Data;

            var workdayLocation = new WorkdayLocation()
            {
                Id = l.Location_Reference.ID.TryGetWid(out var wid)
                    ? wid : throw new InvalidOperationException($"Could not find a WID for the location {l.Location_Data?.Location_Name}"),
                Name = l.Location_Reference.ID.GetValueOrWid("Location_ID"),
                Country = ResolveCountryName(addressData),
                CountryCode = addressData?.Country_Reference?.ID.GetValue("ISO_3166-1_Alpha-2_Code"),
                RegionCode = addressData?.Country_Region_Reference?.ID.GetValue("ISO_3166-2_Code"),
                Region = addressData?.Country_Region_Descriptor,
                City = addressData?.Municipality ?? addressData?.Municipality_Local,
                Address = addressData?.Formatted_Address
                    ?? (addressData?.Address_Line_Data != null
                        ? string.Join(", ", addressData.Address_Line_Data.Where(x => x?.Text != null).Select(x => x.Text)) : null),
                PostalCode = l.Location_Data?.Contact_Data?.Address_Data?.Postal_Code,
                LatLng = ToLatLng(l.Location_Data)
            };

            static LatLng? ToLatLng(Location_Data? loc)
            {
                if (loc == null) return null;

                if (loc.Latitude.HasValue && LatLng.IsValidLatitude(loc.Latitude.Value) && loc.Longitude.HasValue && LatLng.IsValidLongitude(loc.Longitude.Value))
                {
                    return new LatLng(loc.Latitude.Value, loc.Longitude.Value);
                }

                return null;
            }

            if (string.IsNullOrWhiteSpace(workdayLocation.Country)
                && LocationHelper.TryGetCountryNameFromIso2Code(workdayLocation.CountryCode, out string? countryName))
            {
                workdayLocation.Country = countryName;
            }

            return workdayLocation;
        }

        private static string? ResolveCountryName(Address_Data? addressData)
        {
            var descriptor = addressData?.Country_Reference?.Descriptor;
            if (LooksLikeCountryLabel(descriptor))
            {
                return descriptor;
            }

            var ids = addressData?.Country_Reference?.ID;
            if (ids == null || ids.Count == 0)
            {
                return null;
            }

            var preferredTypes = new[]
            {
                "Country_Name",
                "Country_Reference_ID",
                "Country_ID"
            };

            foreach (var type in preferredTypes)
            {
                var value = ids.GetValue(type);
                if (LooksLikeCountryLabel(value))
                {
                    return value;
                }
            }

            return ids
                .Where(id => !string.IsNullOrWhiteSpace(id.Text))
                .FirstOrDefault(id =>
                    !string.Equals(id.Type, "WID", StringComparison.OrdinalIgnoreCase)
                    && !id.Type.Contains("ISO_3166", StringComparison.OrdinalIgnoreCase)
                    && LooksLikeCountryLabel(id.Text))
                ?.Text;
        }

        private static bool LooksLikeCountryLabel(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var trimmedValue = value.Trim();
            if (trimmedValue.Length <= 3 && trimmedValue.All(char.IsUpper))
            {
                return false;
            }

            return true;
        }

        public static WorkdayJobFamilyGroup ToWorkdayJobFamilyGroup(this Job_Family_Group group)
        {
            var workdayFamilyGroup = new WorkdayJobFamilyGroup()
            {
                GroupId = group.Job_Family_Group_Reference.ID.TryGetWid(out var wid)
                     ? wid : throw new InvalidOperationException($"Could not find a WID for the job family group {group.Job_Family_Group_Reference.ID}"),
                GroupExternalId = group.Job_Family_Group_Reference.ID.GetValueOrDefault("Job_Family_ID"),
                GroupName = group.Job_Family_Group_Data.Name,
                GroupSummary = group.Job_Family_Group_Data.Summary,
                JobFamilies = group.Job_Family_Group_Data.Job_Family_Data?.Select(x => x.ToWorkdayJobFamily()).ToList() ?? [],
            };

            return workdayFamilyGroup;
        }

        public static WorkdayJobFamily ToWorkdayJobFamily(this Job_Family_Data family)
        {
            return new WorkdayJobFamily()
            {
                Id = family.Job_Family_Reference.ID.TryGetWid(out var wid)
                    ? wid : throw new InvalidOperationException($"Could not find a WID for the job family {family.Job_Family_Reference.ID}"),
                ExternalId = family.Job_Family_Reference.ID.GetValueOrDefault("Job_Family_ID"),
                Name = family.Job_Family_Info_Data.Job_Family_Name,
                Summary = family.Job_Family_Info_Data.Job_Family_Summary,
                JobProfiles = family.Job_Family_Info_Data.Job_Profile_Info_Data?.ToDictionary(x => x.Job_Profile_Reference.ID.TryGetWid(out var wid)
                    ? wid : throw new InvalidOperationException($"Could not find a WID for the job profile {x.Job_Profile_Reference.ID}"), x => x.Job_Profile_Name) ?? [],
            };
        }

        public static WorkdayPayPlan? ToWorkdayPayPlan(this Pay_Plan_Data payPlanData)
        {
            if (payPlanData?.Pay_Plan_Sub_Data == null)
            {
                return null;
            }

            return new WorkdayPayPlan
            {
                PayPlanReference = WorkdayField.Create(payPlanData.Pay_Plan_Sub_Data.Pay_Plan_Reference, "Compensation_Plan_ID"),
                Amount = int.TryParse(payPlanData.Pay_Plan_Sub_Data.Amount, out var amount) ? amount : null,
                Currency = payPlanData.Pay_Plan_Sub_Data.Currency_Reference?.ID.GetValue("Currency_ID"),
                Frequency = payPlanData.Pay_Plan_Sub_Data.Frequency_Reference?.ID.GetValue("Frequency_ID"),
            };
        }

        public static WorkdayPosting ToWorkdayPosting(this Job_Posting posting)
        {
            var data = posting.Job_Posting_Data;
            var locData = data.Job_Posting_Location_Data;

            return new WorkdayPosting
            {
                // Core identifiers
                Id = data.Job_Requisition_Reference.ID.TryGetWid(out var wid)
                    ? wid : throw new InvalidOperationException($"Could not find a WID for the job posting {data.Job_Posting_ID}"),
                Reference = data.Job_Requisition_Reference.ID.TryGetValue("Job_Requisition_ID", out var reference)
                    ? reference : throw new InvalidOperationException($"Could not find a reference for the job posting {data.Job_Posting_ID}"),
                Name = data.Job_Posting_ID,
                Title = data.Job_Posting_Title ?? "[No Title]",

                // Descriptions & URLs
                Description = data.Job_Posting_Description,
                JobPostingSiteReference = new WorkdayField(data.Job_Posting_Site_Reference, "Job_Posting_Site_ID"),
                ExternalUrl = data.External_Job_Path,
                ExternalApplyUrl = data.External_Apply_URL,

                // Dates & flags
                PostingStartDate = data.Job_Posting_Start_Date,
                PrimaryPosting = data.Primary_Posting,
                ForecastedPayout = data.Forecasted_Payout,

                // References
                JobFamilyReference = data.Job_Family_Reference?.Select(x => new WorkdayField(x, "Job_Family_ID")).FirstOrDefault(),
                JobFamilyGroupReference = WorkdayField.Create(data.Job_Family_Group_Reference, "Job_Family_ID"),
                TimeTypeReference = WorkdayField.Create(data.Time_Type_Reference, "Position_Time_Type_ID"),
                JobTypeReference = WorkdayField.Create(data.Job_Type_Reference, "Employee_Type_ID"),
                SupervisoryOrgReference = WorkdayField.Create(data.Supervisory_Organization_Reference, "Organization_Reference_ID"),

                // Location(s)
                PrimaryLocation = WorkdayField.Create(locData?.Primary_Location_Reference, "Location_ID"),
                AdditionalLocations = locData?.Job_Posting_Additional_Location_Data?.Select(x => new WorkdayField(x.Additional_Location_Reference!, "Location_ID")).ToList() ?? []
            };
        }

        public static WorkdayReference ToWorkdayReference(this Reference_ID reference)
        {
            return new WorkdayReference()
            {
                Reference = new WorkdayField(reference.Reference_ID_Reference, reference.Reference_ID_Data.Reference_ID_Type),
                Name = reference.Descriptor ?? reference.Reference_ID_Data.Reference_ID_Type,
                DataId = reference.Reference_ID_Data.ID,
                DataType = reference.Reference_ID_Data.Reference_ID_Type,
                DataDescriptor = reference.Reference_ID_Data.Referenced_Object_Descriptor
            };
        }

        /// <summary>
        /// Maps a <see cref="QuestionnaireEntry"/> to a <see cref="Questionnaire"/> model
        /// </summary>
        /// <param name="entry">The questionnaire entry</param>
        /// <returns>A questionnaire model that can be serialised to JSON</returns>
        /// <summary>
        public static Questionnaire ToQuestionnaire(this QuestionnaireEntry entry)
        {
            return new Questionnaire()
            {
                QuestionnaireId = entry.QuestionnaireID,
                Name = entry.Name,
                Reference = entry.DisplayName ?? string.Empty,
                Instructions = entry.Instructions,
                Questions = entry.Questions.Select(qReport =>
                {
                    // map standard answers first
                    var answers = qReport.QuestionAnswers.Select(aReport => new Answer
                    {
                        Id = aReport.ID.FirstOrDefault(i => i.Type == "WID")?.Text ?? string.Empty,
                        // Use the robust helper here
                        Name = CleanWorkdayDescriptor(aReport.Descriptor)
                    }).ToList();

                    // Branch trigger answers (use WID to match the Answer.Id above)
                    var branchAnswerIds = qReport.BranchAnswers?
                        .SelectMany(ba => ba.ID.Where(i => i.Type == "WID"))
                        .Select(i => i.Text)
                        .Distinct()
                        .ToList() ?? [];

                    // Parent question id (WID)
                    var parentQuestionId = qReport.ParentBranch?.ID
                        .FirstOrDefault(i => i.Type == "WID")?.Text;

                    return new Question
                    {
                        Id = qReport.QuestionID,
                        Type = qReport.QuestionType.ID.FirstOrDefault(i => i.Type == "Question_Type_ID")?.Text
                               ?? qReport.QuestionType.Descriptor
                               ?? string.Empty,
                        Name = qReport.QuestionName,
                        Order = qReport.Order,
                        Body = qReport.QuestionBody,
                        Required = qReport.Required,
                        Answers = answers,

                        // branching metadata
                        IsBranching = qReport.IsBranching,
                        ParentQuestionId = parentQuestionId,
                        BranchAnswerIds = branchAnswerIds
                    };
                }).ToList()
            };
        }

        /// <summary>
        /// Maps a <see cref="Candidate"/> object from the Get Candidates API to a <see cref="CandidateDetails"/> model.
        /// </summary>
        /// <param name="c">The <see cref="Candidate"/> instance to convert. This parameter cannot be null.</param>
        /// <returns>A <see cref="CandidateDetails"/> object containing the candidate's details.</returns>
        public static CandidateDetails ToCandidateDetails(this Candidate c)
        {
            return new CandidateDetails
            {
                CandidateId = c.Candidate_Data.Candidate_ID,
                EmailAddress = c.Candidate_Data.Contact_Data?.Email_Address ?? string.Empty,
                FirstName = c.Candidate_Data.Name_Data?.Legal_Name?.Name_Detail_Data?.First_Name ?? string.Empty,
                LastName = c.Candidate_Data.Name_Data?.Legal_Name?.Name_Detail_Data?.Last_Name ?? string.Empty,
                Location = new CandidateLocation
                {
                    City = c.Candidate_Data.Contact_Data?.Location_Data?.City,
                    CountryCode = c.Candidate_Data.Contact_Data?.Location_Data?.Country_Reference?.ID.GetValue("ISO_3166-1_Alpha-3_Code"),
                    PostCode = c.Candidate_Data.Contact_Data?.Location_Data?.Postal_Code,
                },
                PhoneNumber = c.Candidate_Data.Contact_Data?.Phone_Number,
                PhoneCodeReference = c.Candidate_Data.Contact_Data?.Country_Phone_Code_Reference?.ID.GetValue("Country_Phone_Code_ID"),
                PhoneTypeReference = c.Candidate_Data.Contact_Data?.Phone_Device_Type_Reference?.ID.GetValue("Phone_Device_Type_ID")
            };
        }

        /// <summary>
        /// Maps a <see cref="Candidate"/> object into a <see cref="CandidateApplications"/> object.
        /// </summary>
        /// <remarks>This method maps the data from a <see cref="Candidate"/> object to a <see
        /// cref="CandidateApplications"/> object, including candidate details such as name, email, phone number, and
        /// location, as well as a list of jobs the candidate has applied to.</remarks>
        /// <param name="c">The <see cref="Candidate"/> instance to convert. This parameter cannot be null.</param>
        /// <returns>A <see cref="CandidateApplications"/> object containing the candidate's details and the jobs they have
        /// applied to.</returns>
        public static CandidateApplications ToCandidateApplications(this Candidate c)
        {
            return new CandidateApplications
            {
                Candidate = c.ToCandidateDetails(),
                JobsAppliedTo = c.Candidate_Data.Job_Application_Data?.Select(j => new JobAppliedTo
                {
                    ApplicationId = j.Job_Application_Reference?.ID.GetValueOrDefault("Job_Application_ID") ?? string.Empty,
                    ApplicationRef = j.Job_Application_Reference?.ID.GetWid() ?? string.Empty,
                    AppliedDate = j.Job_Applied_To_Data?.Job_Application_Date,
                    JobRequisitionId = j.Job_Applied_To_Data?.Job_Requisition_Reference?.ID.GetValueOrDefault("Job_Requisition_ID") ?? string.Empty,
                    JobRequisitionRef = j.Job_Applied_To_Data?.Job_Requisition_Reference?.ID.GetWid() ?? string.Empty,
                    StageName = j.Job_Applied_To_Data?.Stage_Reference?.ID.GetValueOrDefault("Recruiting_Stage_ID") ?? string.Empty,
                    StageRef = j.Job_Applied_To_Data?.Stage_Reference?.ID.GetWid() ?? string.Empty
                }).ToList() ?? []
            };
        }

        /// <summary>
        /// Maps the Workday-specific <see cref="CandidateApplications"/> to the shared
        /// <see cref="Ph.BasePackage.Models.CandidateApplications"/> consumed by the vacancies dashboard,
        /// optionally filtering the applications to a single job requisition.
        /// </summary>
        /// <param name="c">The Workday candidate applications to map.</param>
        /// <param name="jobId">
        /// When supplied, only applications whose job requisition id or reference matches this value are included.
        /// </param>
        /// <returns>A shared <see cref="Ph.BasePackage.Models.CandidateApplications"/> model.</returns>
        public static BasicCandidateApplications ToBasicCandidateApplications(this CandidateApplications c, string? jobId = null)
        {
            var jobs = c.JobsAppliedTo.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(jobId))
            {
                jobs = jobs.Where(j =>
                    string.Equals(j.JobRequisitionId, jobId, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(j.JobRequisitionRef, jobId, StringComparison.OrdinalIgnoreCase));
            }

            return new BasicCandidateApplications
            {
                Candidate = new BasicCandidate
                {
                    Id = c.Candidate.CandidateId,
                    FirstName = c.Candidate.FirstName,
                    LastName = c.Candidate.LastName,
                    Email = c.Candidate.EmailAddress
                },
                Applications = jobs.Select(j => new BasicApplication
                {
                    Id = j.ApplicationId,
                    Stage = j.StageName,
                    Job = new BasicJob
                    {
                        Id = j.JobRequisitionId,
                        Title = j.JobRequisitionId
                    }
                }).ToList()
            };
        }

        /// <summary>
        /// The descriptor often contains the container name in brackets after it (eg. a questionnaire answer)
        /// This method strips out those brackets whilst leaving other brackets
        /// </summary>
        /// <param name="descriptor">The Workday descriptor to operate on</param>
        /// <returns>A cleaned string</returns>
        private static string CleanWorkdayDescriptor(string? descriptor)
        {
            if (string.IsNullOrWhiteSpace(descriptor) || !descriptor.EndsWith(')'))
                return descriptor ?? string.Empty;

            int depth = 0;
            // Scan backwards from the end of the string
            for (int i = descriptor.Length - 1; i >= 0; i--)
            {
                if (descriptor[i] == ')') depth++;
                else if (descriptor[i] == '(') depth--;

                // When depth reaches 0 at an opening bracket, we've found the 
                // start of the outermost trailing balanced group.
                if (depth == 0 && descriptor[i] == '(')
                {
                    // Return everything before this bracket, trimmed
                    return descriptor.Substring(0, i).Trim();
                }
            }

            // Fallback if formatting is unexpected
            return descriptor;
        }
    }
}
