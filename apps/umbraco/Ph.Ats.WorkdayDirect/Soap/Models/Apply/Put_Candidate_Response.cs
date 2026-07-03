using System.Xml.Serialization;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;

// These are the models returned by the Workday API when a candidate is created or updated.
// Note: we don't need the Envelope or Body as they are handled by the SOAP client.

namespace Ph.Ats.WorkdayDirect.Soap.Models.Apply
{
    [XmlRoot(ElementName = "Put_Candidate_Response", Namespace = "urn:com.workday/bsvc")]
    public class PutCandidateResponse
    {
        [XmlElement(ElementName = "Candidate_Reference", Namespace = "urn:com.workday/bsvc")]
        public required CandidateDataReference Candidate_Reference { get; set; }

        [XmlElement(ElementName = "Candidate_Job_Application_Data", Namespace = "urn:com.workday/bsvc")]
        public required CandidateJobApplicationData Candidate_Job_Application_Data { get; set; }

        // This attribute will capture the 'wd:version' attribute
        [XmlAttribute(AttributeName = "version", Namespace = "urn:com.workday/bsvc")]
        public required string Version { get; set; }
    }

    [XmlRoot(ElementName = "Candidate_Job_Application_Data", Namespace = "urn:com.workday/bsvc")]
    public class CandidateJobApplicationData
    {
        [XmlElement(ElementName = "Job_Application_Reference", Namespace = "urn:com.workday/bsvc")]
        public required JobApplicationDataReference Job_Application_Reference { get; set; }

        [XmlElement(ElementName = "Job_Requisition_Reference", Namespace = "urn:com.workday/bsvc")]
        public required JobRequisitionDataReference Job_Requisition_Reference { get; set; }

        public override string ToString()
        {
            return $"Job Application Reference: {Job_Application_Reference}, Job Requisition Reference: {Job_Requisition_Reference}";
        }
    }

    [XmlRoot(ElementName = "Candidate_Reference", Namespace = "urn:com.workday/bsvc")]
    public class CandidateDataReference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Application_Reference", Namespace = "urn:com.workday/bsvc")]
    public class JobApplicationDataReference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Requisition_Reference", Namespace = "urn:com.workday/bsvc")]
    public class JobRequisitionDataReference : IDList
    {
    }
}