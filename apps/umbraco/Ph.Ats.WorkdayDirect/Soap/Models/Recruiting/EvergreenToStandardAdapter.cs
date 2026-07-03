using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetEvergreenRequisitionsResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetJobRequisitionsResponse;

namespace Ph.Ats.WorkdayDirect.Soap.Models.Recruiting
{
    public static class EvergreenToStandardAdapter
    {
        /// <summary>
        /// Add an adapter to “standardize” Evergreen jobs into "normal" Job_Requisition objects.
        /// </summary>
        /// <param name="src">The evergreen req</param>
        /// <returns></returns>
        public static Job_Requisition ToStandard(this Evergreen_Job_Requisition src)
        {
            // Copy IDs directly (they’re both IDList under the hood)
            var stdRef = new Job_Requisition_Reference
            {
                ID = src.Evergreen_Job_Requisition_Reference.ID
            };

            var eg = src.Evergreen_Job_Requisition_Data;

            var stdData = new Job_Requisition_Data
            {
                Job_Requisition_Status_Reference = eg.Job_Requisition_Status_Reference,
                Job_Requisition_Detail_Data = eg.Job_Requisition_Detail_Data,
                Hiring_Requirement_Data = eg.Hiring_Requirement_Data,
                Position_Data = null, // Evergreen payloads typically omit Position_Data
                Supervisory_Organization_Reference = eg.Supervisory_Organization_Reference,
                Requisition_Compensation_Data = null, // Often absent in Evergreen
                Questionnaire_Reference = eg.Questionnaire_Reference,
                Assessment_Data = null, // Not present in XML
                Qualification_Data = eg.Qualification_Data
            };

            return new Job_Requisition
            {
                Job_Requisition_Reference = stdRef,
                Job_Requisition_Data = stdData
            };
        }

        public static IEnumerable<Job_Requisition> ToStandard(this IEnumerable<Evergreen_Job_Requisition> src)
            => src.Select(e => e.ToStandard());
    }
}
