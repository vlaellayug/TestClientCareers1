using System.Xml.Serialization;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;

namespace Ph.Ats.WorkdayDirect.Soap.Models.HR.GetJobFamilyGroupsResponse
{
    [XmlRoot(ElementName = "Response_Filter", Namespace = "urn:com.workday/bsvc")]
    public class Response_Filter
    {
        [XmlElement(ElementName = "Page", Namespace = "urn:com.workday/bsvc")]
        public int Page { get; set; }
        [XmlElement(ElementName = "Count", Namespace = "urn:com.workday/bsvc")]
        public int Count { get; set; }
    }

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

    [XmlRoot(ElementName = "Job_Family_Group_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Family_Group_Reference : IDList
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

    [XmlRoot(ElementName = "Management_Level_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Management_Level_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Location_Context_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Location_Context_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Profile_Exempt_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Profile_Exempt_Data
    {
        [XmlElement(ElementName = "Location_Context_Reference", Namespace = "urn:com.workday/bsvc")]
        public Location_Context_Reference? Location_Context_Reference { get; set; }
        [XmlElement(ElementName = "Job_Exempt", Namespace = "urn:com.workday/bsvc")]
        public bool Job_Exempt { get; set; }
    }

    [XmlRoot(ElementName = "Difficulty_to_Fill_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Difficulty_to_Fill_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Profile_Info_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Profile_Info_Data
    {
        [XmlElement(ElementName = "Job_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Job_Profile_Reference Job_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Job_Profile_Name", Namespace = "urn:com.workday/bsvc")]
        public required string Job_Profile_Name { get; set; }
        [XmlElement(ElementName = "Management_Level_Reference", Namespace = "urn:com.workday/bsvc")]
        public Management_Level_Reference? Management_Level_Reference { get; set; }
        [XmlElement(ElementName = "Job_Family_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Job_Family_Reference>? Job_Family_Reference { get; set; }
        [XmlElement(ElementName = "Work_Shift_Required", Namespace = "urn:com.workday/bsvc")]
        public bool Work_Shift_Required { get; set; }
        [XmlElement(ElementName = "Job_Profile_Exempt_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Job_Profile_Exempt_Data>? Job_Profile_Exempt_Data { get; set; }
        [XmlElement(ElementName = "Critical_Job", Namespace = "urn:com.workday/bsvc")]
        public bool Critical_Job { get; set; }
        [XmlElement(ElementName = "Difficulty_to_Fill_Reference", Namespace = "urn:com.workday/bsvc")]
        public Difficulty_to_Fill_Reference? Difficulty_to_Fill_Reference { get; set; }
        [XmlElement(ElementName = "Job_Category_Reference", Namespace = "urn:com.workday/bsvc")]
        public Job_Category_Reference? Job_Category_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Job_Category_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Category_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Family_Info_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Family_Info_Data
    {
        [XmlElement(ElementName = "Job_Family_Name", Namespace = "urn:com.workday/bsvc")]
        public required string Job_Family_Name { get; set; }

        [XmlElement(ElementName = "Include_in_Display_Name", Namespace = "urn:com.workday/bsvc")]
        public bool Include_in_Display_Name { get; set; }

        [XmlElement(ElementName = "Job_Family_Summary", Namespace = "urn:com.workday/bsvc")]
        public string? Job_Family_Summary { get; set; }

        [XmlElement(ElementName = "Inactive", Namespace = "urn:com.workday/bsvc")]
        public bool Inactive { get; set; }

        [XmlElement(ElementName = "Job_Profile_Info_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Job_Profile_Info_Data>? Job_Profile_Info_Data { get; set; }
    }

    [XmlRoot(ElementName = "Job_Family_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Family_Data
    {
        [XmlElement(ElementName = "Job_Family_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Job_Family_Reference Job_Family_Reference { get; set; }
        [XmlElement(ElementName = "Job_Family_Info_Data", Namespace = "urn:com.workday/bsvc")]
        public required Job_Family_Info_Data Job_Family_Info_Data { get; set; }
    }

    [XmlRoot(ElementName = "Job_Family_Group_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Family_Group_Data
    {
        [XmlElement(ElementName = "ID", Namespace = "urn:com.workday/bsvc")]
        public required string ID { get; set; }

        [XmlElement(ElementName = "Effective_Date", Namespace = "urn:com.workday/bsvc")]
        public string? Effective_Date { get; set; }

        [XmlElement(ElementName = "Name", Namespace = "urn:com.workday/bsvc")]
        public required string Name { get; set; }
        [XmlElement(ElementName = "Summary", Namespace = "urn:com.workday/bsvc")]
        public string? Summary { get; set; }
        [XmlElement(ElementName = "Inactive", Namespace = "urn:com.workday/bsvc")]
        public bool Inactive { get; set; }
        [XmlElement(ElementName = "Job_Family_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Job_Family_Data>? Job_Family_Data { get; set; }
    }

    [XmlRoot(ElementName = "Job_Family_Group", Namespace = "urn:com.workday/bsvc")]
    public class Job_Family_Group
    {
        [XmlElement(ElementName = "Job_Family_Group_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Job_Family_Group_Reference Job_Family_Group_Reference { get; set; }
        [XmlElement(ElementName = "Job_Family_Group_Data", Namespace = "urn:com.workday/bsvc")]
        public required Job_Family_Group_Data Job_Family_Group_Data { get; set; }
    }

    [XmlRoot(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
    public class Response_Data
    {
        [XmlElement(ElementName = "Job_Family_Group", Namespace = "urn:com.workday/bsvc")]
        public required List<Job_Family_Group> Job_Family_Group { get; set; } = [];
    }

    [XmlRoot(ElementName = "Get_Job_Family_Groups_Response", Namespace = "urn:com.workday/bsvc")]
    public class Get_Job_Family_Groups_Response
    {
        [XmlElement(ElementName = "Response_Filter", Namespace = "urn:com.workday/bsvc")]
        public required Response_Filter Response_Filter { get; set; }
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
        [XmlElement(ElementName = "Get_Job_Family_Groups_Response", Namespace = "urn:com.workday/bsvc")]
        public required Get_Job_Family_Groups_Response Get_Job_Family_Groups_Response { get; set; }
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
