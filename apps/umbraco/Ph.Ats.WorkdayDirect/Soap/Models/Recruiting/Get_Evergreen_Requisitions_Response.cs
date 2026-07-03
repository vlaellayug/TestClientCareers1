using System.Xml.Serialization;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetJobRequisitionsResponse;

namespace Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetEvergreenRequisitionsResponse
{
    [XmlRoot(ElementName = "Linked_Job_Requisitions_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Linked_Job_Requisitions_Reference : IDList { }

    [XmlRoot(ElementName = "Evergreen_Job_Requisition_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Evergreen_Job_Requisition_Reference : IDList { }

    [XmlRoot(ElementName = "Evergreen_Job_Requisition_Data", Namespace = "urn:com.workday/bsvc")]
    public class Evergreen_Job_Requisition_Data
    {
        [XmlElement(ElementName = "Job_Requisition_Status_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Job_Requisition_Status_Reference Job_Requisition_Status_Reference { get; set; }

        [XmlElement(ElementName = "Linked_Job_Requisitions_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Linked_Job_Requisitions_Reference>? Linked_Job_Requisitions_Reference { get; set; }

        [XmlElement(ElementName = "Job_Requisition_Detail_Data", Namespace = "urn:com.workday/bsvc")]
        public required Job_Requisition_Detail_Data Job_Requisition_Detail_Data { get; set; }

        [XmlElement(ElementName = "Hiring_Requirement_Data", Namespace = "urn:com.workday/bsvc")]
        public Hiring_Requirement_Data? Hiring_Requirement_Data { get; set; }

        // Reuse your existing type directly
        [XmlElement(ElementName = "Qualification_Data", Namespace = "urn:com.workday/bsvc")]
        public Qualification_Data? Qualification_Data { get; set; }

        [XmlElement(ElementName = "Questionnaire_Reference", Namespace = "urn:com.workday/bsvc")]
        public Questionnaire_Reference? Questionnaire_Reference { get; set; }

        [XmlElement(ElementName = "Supervisory_Organization_Reference", Namespace = "urn:com.workday/bsvc")]
        public Supervisory_Organization_Reference? Supervisory_Organization_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Evergreen_Job_Requisition", Namespace = "urn:com.workday/bsvc")]
    public class Evergreen_Job_Requisition
    {
        [XmlElement(ElementName = "Evergreen_Job_Requisition_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Evergreen_Job_Requisition_Reference Evergreen_Job_Requisition_Reference { get; set; }

        [XmlElement(ElementName = "Evergreen_Job_Requisition_Data", Namespace = "urn:com.workday/bsvc")]
        public required Evergreen_Job_Requisition_Data Evergreen_Job_Requisition_Data { get; set; }
    }

    [XmlRoot(ElementName = "Get_Evergreen_Requisitions_Response", Namespace = "urn:com.workday/bsvc")]
    public class Get_Evergreen_Requisitions_Response
    {
        [XmlElement(ElementName = "Request_Criteria", Namespace = "urn:com.workday/bsvc")]
        public required Request_Criteria Request_Criteria { get; set; }

        [XmlElement(ElementName = "Response_Filter", Namespace = "urn:com.workday/bsvc")]
        public required Response_Filter Response_Filter { get; set; }

        [XmlElement(ElementName = "Response_Group", Namespace = "urn:com.workday/bsvc")]
        public required Response_Group Response_Group { get; set; }

        [XmlElement(ElementName = "Response_Results", Namespace = "urn:com.workday/bsvc")]
        public required Response_Results Response_Results { get; set; }

        [XmlElement(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
        public required Evergreen_Response_Data Response_Data { get; set; }

        [XmlAttribute(AttributeName = "wd", Namespace = "http://www.w3.org/2000/xmlns/")]
        public required string Wd { get; set; }

        [XmlAttribute(AttributeName = "version", Namespace = "urn:com.workday/bsvc")]
        public required string Version { get; set; }
    }

    [XmlRoot(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
    public class Evergreen_Response_Data
    {
        // Primary element name seen in your sample XML
        [XmlElement(ElementName = "Evergreen_Job_Requisition", Namespace = "urn:com.workday/bsvc")]
        public List<Evergreen_Job_Requisition> Evergreen_Job_Requisition { get; set; } = [];

        // Some tenants use a different element name; support it too.
        [XmlElement(ElementName = "Evergreen_Requisition", Namespace = "urn:com.workday/bsvc")]
        public List<Evergreen_Job_Requisition> Evergreen_Requisition { get; set; } = [];

        [XmlIgnore]
        public IEnumerable<Evergreen_Job_Requisition> AllEvergreen =>
            (Evergreen_Job_Requisition ?? Enumerable.Empty<Evergreen_Job_Requisition>())
            .Concat(Evergreen_Requisition ?? Enumerable.Empty<Evergreen_Job_Requisition>());
    }

    [XmlRoot(ElementName = "Body", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
    public class Evergreen_Body
    {
        [XmlElement(ElementName = "Get_Evergreen_Requisitions_Response", Namespace = "urn:com.workday/bsvc")]
        public required Get_Evergreen_Requisitions_Response Get_Evergreen_Requisitions_Response { get; set; }
    }

    [XmlRoot(ElementName = "Envelope", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
    public class Evergreen_Envelope
    {
        [XmlElement(ElementName = "Body", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
        public required Evergreen_Body Body { get; set; }

        [XmlAttribute(AttributeName = "env", Namespace = "http://www.w3.org/2000/xmlns/")]
        public required string Env { get; set; }
    }
}
