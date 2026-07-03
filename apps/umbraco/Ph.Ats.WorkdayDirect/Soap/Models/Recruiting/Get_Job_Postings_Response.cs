using System.Xml.Serialization;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;

namespace Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetJobPostingsResponse
{
    [XmlRoot(ElementName = "Request_Criteria", Namespace = "urn:com.workday/bsvc")]
    public class Request_Criteria
    {
        [XmlElement(ElementName = "Show_Only_Active_Job_Postings", Namespace = "urn:com.workday/bsvc")]
        public bool Show_Only_Active_Job_Postings { get; set; }
        [XmlElement(ElementName = "Show_Only_External_Job_Postings", Namespace = "urn:com.workday/bsvc")]
        public bool Show_Only_External_Job_Postings { get; set; }
        [XmlElement(ElementName = "Exclude_Future_Job_Postings", Namespace = "urn:com.workday/bsvc")]
        public bool Exclude_Future_Job_Postings { get; set; }
    }

    [XmlRoot(ElementName = "Response_Filter", Namespace = "urn:com.workday/bsvc")]
    public class Response_Filter : Response_Filter_Base
    {
    }

    [XmlRoot(ElementName = "Response_Group", Namespace = "urn:com.workday/bsvc")]
    public class Response_Group
    {
        [XmlElement(ElementName = "Include_Reference", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Reference { get; set; }
        [XmlElement(ElementName = "Include_Job_Requisition_Restrictions_Data", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Job_Requisition_Restrictions_Data { get; set; }
        [XmlElement(ElementName = "Include_Job_Requisition_Definition_Data", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Job_Requisition_Definition_Data { get; set; }
        [XmlElement(ElementName = "Include_Qualifications", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Qualifications { get; set; }
        [XmlElement(ElementName = "Include_Job_Requisition_Attachments", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Job_Requisition_Attachments { get; set; }
    }

    [XmlRoot(ElementName = "Response_Results", Namespace = "urn:com.workday/bsvc")]
    public class Response_Results : Response_Results_Base
    {
    }

    [XmlRoot(ElementName = "Job_Posting_Site_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Posting_Site_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Requisition_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Requisition_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Primary_Location_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Primary_Location_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Posting_Location_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Posting_Location_Data
    {
        [XmlElement(ElementName = "Primary_Location_Reference", Namespace = "urn:com.workday/bsvc")]
        public Primary_Location_Reference? Primary_Location_Reference { get; set; }
        [XmlElement(ElementName = "Job_Posting_Additional_Location_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Job_Posting_Additional_Location_Data>? Job_Posting_Additional_Location_Data { get; set; }
    }

    [XmlRoot(ElementName = "Job_Family_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Family_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Family_Group_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Family_Group_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Time_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Time_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Supervisory_Organization_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Supervisory_Organization_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Similar_Jobs_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Similar_Jobs_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Posting_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Posting_Data
    {
        [XmlElement(ElementName = "Job_Posting_ID", Namespace = "urn:com.workday/bsvc")]
        public required string Job_Posting_ID { get; set; }
        [XmlElement(ElementName = "Job_Posting_Title", Namespace = "urn:com.workday/bsvc")]
        public required string Job_Posting_Title { get; set; }
        [XmlElement(ElementName = "Job_Posting_Description", Namespace = "urn:com.workday/bsvc")]
        public string? Job_Posting_Description { get; set; }
        [XmlElement(ElementName = "Job_Posting_Site_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Job_Posting_Site_Reference Job_Posting_Site_Reference { get; set; }
        [XmlElement(ElementName = "External_Job_Path", Namespace = "urn:com.workday/bsvc")]
        public string? External_Job_Path { get; set; }
        [XmlElement(ElementName = "External_Apply_URL", Namespace = "urn:com.workday/bsvc")]
        public string? External_Apply_URL { get; set; }
        [XmlElement(ElementName = "Job_Requisition_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Job_Requisition_Reference Job_Requisition_Reference { get; set; }
        [XmlElement(ElementName = "Job_Requisition_ID", Namespace = "urn:com.workday/bsvc")]
        public required string Job_Requisition_ID { get; set; }
        [XmlElement(ElementName = "Job_Posting_Location_Data", Namespace = "urn:com.workday/bsvc")]
        public Job_Posting_Location_Data? Job_Posting_Location_Data { get; set; }
        [XmlElement(ElementName = "Job_Posting_Start_Date", Namespace = "urn:com.workday/bsvc")]
        public DateTime? Job_Posting_Start_Date { get; set; }
        [XmlElement(ElementName = "Primary_Posting", Namespace = "urn:com.workday/bsvc")]
        public bool Primary_Posting { get; set; }
        [XmlElement(ElementName = "Forecasted_Payout", Namespace = "urn:com.workday/bsvc")]
        public bool Forecasted_Payout { get; set; }
        [XmlElement(ElementName = "Job_Family_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Job_Family_Reference>? Job_Family_Reference { get; set; }
        [XmlElement(ElementName = "Job_Family_Group_Reference", Namespace = "urn:com.workday/bsvc")]
        public Job_Family_Group_Reference? Job_Family_Group_Reference { get; set; }
        [XmlElement(ElementName = "Time_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Time_Type_Reference? Time_Type_Reference { get; set; }
        [XmlElement(ElementName = "Job_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Job_Type_Reference? Job_Type_Reference { get; set; }
        [XmlElement(ElementName = "Supervisory_Organization_Reference", Namespace = "urn:com.workday/bsvc")]
        public Supervisory_Organization_Reference? Supervisory_Organization_Reference { get; set; }
        [XmlElement(ElementName = "Similar_Jobs_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Similar_Jobs_Reference>? Similar_Jobs_Reference { get; set; }
        [XmlElement(ElementName = "Job_Posting_Remote_Type_Data", Namespace = "urn:com.workday/bsvc")]
        public Job_Posting_Remote_Type_Data? Job_Posting_Remote_Type_Data { get; set; }
    }

    [XmlRoot(ElementName = "Job_Posting", Namespace = "urn:com.workday/bsvc")]
    public class Job_Posting
    {
        [XmlElement(ElementName = "Job_Posting_Data", Namespace = "urn:com.workday/bsvc")]
        public required Job_Posting_Data Job_Posting_Data { get; set; }
    }

    [XmlRoot(ElementName = "Additional_Location_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Additional_Location_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Posting_Additional_Location_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Posting_Additional_Location_Data
    {
        [XmlElement(ElementName = "Additional_Location_Reference", Namespace = "urn:com.workday/bsvc")]
        public Additional_Location_Reference? Additional_Location_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Remote_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Remote_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Posting_Remote_Type_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Posting_Remote_Type_Data
    {
        [XmlElement(ElementName = "Remote_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Remote_Type_Reference? Remote_Type_Reference { get; set; }
        [XmlElement(ElementName = "External_Name", Namespace = "urn:com.workday/bsvc")]
        public string? External_Name { get; set; }
    }

    [XmlRoot(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
    public class Response_Data
    {
        [XmlElement(ElementName = "Job_Posting", Namespace = "urn:com.workday/bsvc")]
        public List<Job_Posting> Job_Posting { get; set; } = [];
    }

    [XmlRoot(ElementName = "Get_Job_Postings_Response", Namespace = "urn:com.workday/bsvc")]
    public class Get_Job_Postings_Response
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
        public required Response_Data Response_Data { get; set; }
        [XmlAttribute(AttributeName = "wd", Namespace = "http://www.w3.org/2000/xmlns/")]
        public string? Wd { get; set; }
        [XmlAttribute(AttributeName = "version", Namespace = "urn:com.workday/bsvc")]
        public string? Version { get; set; }
    }

    [XmlRoot(ElementName = "Body", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
    public class Body
    {
        [XmlElement(ElementName = "Get_Job_Postings_Response", Namespace = "urn:com.workday/bsvc")]
        public required Get_Job_Postings_Response Get_Job_Postings_Response { get; set; }
    }

    [XmlRoot(ElementName = "Envelope", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
    public class Envelope
    {
        [XmlElement(ElementName = "Body", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
        public required Body Body { get; set; }

        [XmlAttribute(AttributeName = "env", Namespace = "http://www.w3.org/2000/xmlns/")]
        public required string Env { get; set; }
    }
}