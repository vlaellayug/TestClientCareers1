using System.Xml.Serialization;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;

namespace Ph.Ats.WorkdayDirect.Soap.Models.HR.GetJobFamiliesResponse
{
    [XmlRoot(ElementName = "Response_Group", Namespace = "urn:com.workday/bsvc")]
    public class Response_Group
    {
        [XmlElement(ElementName = "Include_Reference", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Reference { get; set; }
        [XmlElement(ElementName = "Include_Job_Profile_Info_Data", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Job_Profile_Info_Data { get; set; }
    }

    [XmlRoot(ElementName = "Response_Results", Namespace = "urn:com.workday/bsvc")]
    public class Response_Results : Response_Results_Base
    {
    }

    [XmlRoot(ElementName = "Job_Family_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Family_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Profile_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Profile_Data
    {
        [XmlElement(ElementName = "Job_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Job_Profile_Reference? Job_Profile_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Job_Family_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Family_Data
    {
        [XmlElement(ElementName = "ID", Namespace = "urn:com.workday/bsvc")]
        public required string ID { get; set; }

        [XmlElement(ElementName = "Name", Namespace = "urn:com.workday/bsvc")]
        public string? Name { get; set; }

        [XmlElement(ElementName = "Include_in_Display_Name", Namespace = "urn:com.workday/bsvc")]
        public bool Include_in_Display_Name { get; set; }

        [XmlElement(ElementName = "Summary", Namespace = "urn:com.workday/bsvc")]
        public string? Summary { get; set; }

        [XmlElement(ElementName = "Inactive", Namespace = "urn:com.workday/bsvc")]
        public bool Inactive { get; set; }

        [XmlElement(ElementName = "Job_Profile_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Job_Profile_Data>? Job_Profile_Data { get; set; }
    }

    [XmlRoot(ElementName = "Job_Family", Namespace = "urn:com.workday/bsvc")]
    public class Job_Family
    {
        [XmlElement(ElementName = "Job_Family_Reference", Namespace = "urn:com.workday/bsvc")]
        public Job_Family_Reference? Job_Family_Reference { get; set; }
        [XmlElement(ElementName = "Job_Family_Data", Namespace = "urn:com.workday/bsvc")]
        public required Job_Family_Data Job_Family_Data { get; set; }
    }

    [XmlRoot(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
    public class Response_Data
    {
        [XmlElement(ElementName = "Job_Family", Namespace = "urn:com.workday/bsvc")]
        public required List<Job_Family> Job_Family { get; set; }
    }

    [XmlRoot(ElementName = "Get_Job_Families_Response", Namespace = "urn:com.workday/bsvc")]
    public class Get_Job_Families_Response
    {
        [XmlElement(ElementName = "Response_Group", Namespace = "urn:com.workday/bsvc")]
        public required Response_Group Response_Group { get; set; }
        [XmlElement(ElementName = "Response_Results", Namespace = "urn:com.workday/bsvc")]
        public required Response_Results Response_Results { get; set; }
        [XmlElement(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
        public required Response_Data Response_Data { get; set; }
        [XmlAttribute(AttributeName = "wd", Namespace = "http://www.w3.org/2000/xmlns/")]
        public required string Wd { get; set; }
        [XmlAttribute(AttributeName = "version", Namespace = "urn:com.workday/bsvc")]
        public required string Version { get; set; }
    }

    [XmlRoot(ElementName = "Body", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
    public class Body
    {
        [XmlElement(ElementName = "Get_Job_Families_Response", Namespace = "urn:com.workday/bsvc")]
        public required Get_Job_Families_Response Get_Job_Families_Response { get; set; }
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
