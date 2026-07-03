using Ph.Ats.WorkdayDirect.Soap.Models.Common;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetJobPostingsResponse;
using Req = Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetJobRequisitionsResponse;

namespace Ph.Ats.WorkdayDirect.Tests.Services
{
    /// <summary>
    /// Builders for minimal Workday SOAP DTOs used by mapping tests.
    /// </summary>
    internal static class WorkdayTestData
    {
        /// <summary>
        /// Builds a minimal <see cref="Job_Requisition"/> whose Hiring_Requirement_Data carries the
        /// supplied location references. Pass null for a reference to omit it from the requisition.
        /// Location IDs are used as both the Location_ID value and (prefixed) the WID so the resulting
        /// <see cref="WorkdayField"/> values are easy to assert on.
        /// </summary>
        public static Req.Job_Requisition CreateRequisitionWithLocations(
            string? primaryLocationId,
            string? primaryPostingLocationId,
            IEnumerable<string>? additionalLocationIds = null,
            IEnumerable<string>? additionalPostingLocationIds = null)
        {
            var hiring = new Req.Hiring_Requirement_Data();

            if (primaryLocationId is not null)
            {
                hiring.Primary_Location_Reference = LocationRef<Req.Primary_Location_Reference>(primaryLocationId);
            }

            if (primaryPostingLocationId is not null)
            {
                hiring.Primary_Job_Posting_Location_Reference = LocationRef<Req.Primary_Job_Posting_Location_Reference>(primaryPostingLocationId);
            }

            if (additionalLocationIds is not null)
            {
                hiring.Additional_Locations_Reference = additionalLocationIds
                    .Select(LocationRef<Req.Additional_Locations_Reference>).ToList();
            }

            if (additionalPostingLocationIds is not null)
            {
                hiring.Additional_Job_Posting_Location_Reference = additionalPostingLocationIds
                    .Select(LocationRef<Req.Additional_Job_Posting_Location_Reference>).ToList();
            }

            return new Req.Job_Requisition
            {
                Job_Requisition_Reference = new Req.Job_Requisition_Reference
                {
                    ID =
                    [
                        new ID { Type = "WID", Text = "wid-req" },
                        new ID { Type = "Job_Requisition_ID", Text = "R-001115" }
                    ]
                },
                Job_Requisition_Data = new Req.Job_Requisition_Data
                {
                    Job_Requisition_Status_Reference = new Req.Job_Requisition_Status_Reference
                    {
                        ID =
                        [
                            new ID { Type = "WID", Text = "wid-status" },
                            new ID { Type = "Job_Requisition_Status_ID", Text = "OPEN" }
                        ]
                    },
                    Job_Requisition_Detail_Data = new Req.Job_Requisition_Detail_Data
                    {
                        Job_Posting_Title = "Software Engineer"
                    },
                    Hiring_Requirement_Data = hiring
                }
            };
        }

        private static T LocationRef<T>(string locationId) where T : IDList, new()
        {
            return new T
            {
                ID =
                [
                    new ID { Type = "WID", Text = $"wid-{locationId}" },
                    new ID { Type = "Location_ID", Text = locationId }
                ]
            };
        }

        /// <summary>
        /// Builds a minimal <see cref="Job_Posting"/> carrying a Job_Type_Reference with the given
        /// Employee_Type_ID value (e.g. "Regular", "Temporary", "Fixed_Term").
        /// </summary>
        public static Job_Posting CreatePostingWithEmployeeType(string employeeTypeId)
        {
            return new Job_Posting
            {
                Job_Posting_Data = new Job_Posting_Data
                {
                    Job_Posting_ID = "JOB_POSTING-3-1",
                    Job_Posting_Title = "Software Engineer",
                    Job_Posting_Site_Reference = new Job_Posting_Site_Reference
                    {
                        ID = [new ID { Type = "WID", Text = "wid-site" }]
                    },
                    Job_Requisition_Reference = new Job_Requisition_Reference
                    {
                        ID =
                        [
                            new ID { Type = "WID", Text = "wid-req" },
                            new ID { Type = "Job_Requisition_ID", Text = "R-001115" }
                        ]
                    },
                    Job_Requisition_ID = "R-001115",
                    Job_Type_Reference = new Job_Type_Reference
                    {
                        ID =
                        [
                            new ID { Type = "WID", Text = "wid-employee-type" },
                            new ID { Type = "Employee_Type_ID", Text = employeeTypeId }
                        ]
                    }
                }
            };
        }
    }
}
