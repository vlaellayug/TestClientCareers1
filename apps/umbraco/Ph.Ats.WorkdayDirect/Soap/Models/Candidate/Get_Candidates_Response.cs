using System.Xml.Serialization;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;

namespace Ph.Ats.WorkdayDirect.Soap.Models.Candidate.GetCandidatesResponse
{
    [XmlRoot(ElementName = "Response_Filter", Namespace = "urn:com.workday/bsvc")]
    public class Response_Filter : Response_Filter_Base
    {
    }

    [XmlRoot(ElementName = "Response_Group", Namespace = "urn:com.workday/bsvc")]
    public class Response_Group
    {
        [XmlElement(ElementName = "Include_Reference", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Reference { get; set; }
        [XmlElement(ElementName = "Exclude_All_Attachments", Namespace = "urn:com.workday/bsvc")]
        public bool Exclude_All_Attachments { get; set; }
    }

    [XmlRoot(ElementName = "Response_Results", Namespace = "urn:com.workday/bsvc")]
    public class Response_Results : Response_Results_Base
    {
    }

    [XmlRoot(ElementName = "Name_Detail_Data", Namespace = "urn:com.workday/bsvc")]
    public class Name_Detail_Data
    {
        [XmlElement(ElementName = "First_Name", Namespace = "urn:com.workday/bsvc")]
        public string? First_Name { get; set; } = string.Empty;

        [XmlElement(ElementName = "Last_Name", Namespace = "urn:com.workday/bsvc")]
        public string? Last_Name { get; set; } = string.Empty;
    }

    [XmlRoot(ElementName = "Legal_Name", Namespace = "urn:com.workday/bsvc")]
    public class Legal_Name
    {
        [XmlElement(ElementName = "Name_Detail_Data", Namespace = "urn:com.workday/bsvc")]
        public Name_Detail_Data? Name_Detail_Data { get; set; }
    }

    [XmlRoot(ElementName = "Name_Data", Namespace = "urn:com.workday/bsvc")]
    public class Name_Data
    {
        [XmlElement(ElementName = "Legal_Name", Namespace = "urn:com.workday/bsvc")]
        public Legal_Name? Legal_Name { get; set; }

        [XmlElement(ElementName = "Preferred_Name", Namespace = "urn:com.workday/bsvc")]
        public Preferred_Name? Preferred_Name { get; set; }
    }

    [XmlRoot(ElementName = "Phone_Device_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Phone_Device_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Country_Phone_Code_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Country_Phone_Code_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Website_Data", Namespace = "urn:com.workday/bsvc")]
    public class Website_Data
    {
        [XmlElement(ElementName = "URL_Address", Namespace = "urn:com.workday/bsvc")]
        public string? URL_Address { get; set; }
    }

    [XmlRoot(ElementName = "Country_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Country_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Location_Data", Namespace = "urn:com.workday/bsvc")]
    public class Candidate_Location_Data
    {
        [XmlElement(ElementName = "Country_Reference", Namespace = "urn:com.workday/bsvc")]
        public Country_Reference? Country_Reference { get; set; }

        [XmlElement(ElementName = "Address_Line_1", Namespace = "urn:com.workday/bsvc")]
        public string? Address_Line_1 { get; set; }

        [XmlElement(ElementName = "City", Namespace = "urn:com.workday/bsvc")]
        public string? City { get; set; }

        [XmlElement(ElementName = "Postal_Code", Namespace = "urn:com.workday/bsvc")]
        public string? Postal_Code { get; set; }
    }

    [XmlRoot(ElementName = "Contact_Data", Namespace = "urn:com.workday/bsvc")]
    public class Contact_Data
    {
        [XmlElement(ElementName = "Phone_Device_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Phone_Device_Type_Reference? Phone_Device_Type_Reference { get; set; }

        [XmlElement(ElementName = "Country_Phone_Code_Reference", Namespace = "urn:com.workday/bsvc")]
        public Country_Phone_Code_Reference? Country_Phone_Code_Reference { get; set; }

        [XmlElement(ElementName = "Phone_Number", Namespace = "urn:com.workday/bsvc")]
        public string? Phone_Number { get; set; }

        [XmlElement(ElementName = "Email_Address", Namespace = "urn:com.workday/bsvc")]
        public string? Email_Address { get; set; }

        [XmlElement(ElementName = "Website_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Website_Data>? Website_Data { get; set; }

        [XmlElement(ElementName = "Location_Data", Namespace = "urn:com.workday/bsvc")]
        public Candidate_Location_Data? Location_Data { get; set; }
    }

    [XmlRoot(ElementName = "Social_Media_Account_Data", Namespace = "urn:com.workday/bsvc")]
    public class Social_Media_Account_Data
    {
        [XmlElement(ElementName = "Social_Network_Account_URL", Namespace = "urn:com.workday/bsvc")]
        public string? Social_Network_Account_URL { get; set; }

        [XmlElement(ElementName = "Social_Network_Account_User_Name", Namespace = "urn:com.workday/bsvc")]
        public string? Social_Network_Account_User_Name { get; set; }
    }

    [XmlRoot(ElementName = "Status_Data", Namespace = "urn:com.workday/bsvc")]
    public class Status_Data
    {
        [XmlElement(ElementName = "Do_Not_Hire", Namespace = "urn:com.workday/bsvc")]
        public bool Do_Not_Hire { get; set; }

        [XmlElement(ElementName = "Withdrawn", Namespace = "urn:com.workday/bsvc")]
        public bool Withdrawn { get; set; }
    }

    [XmlRoot(ElementName = "Job_Application_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Application_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Requisition_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Requisition_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Stage_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Stage_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Workflow_Step_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Workflow_Step_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Source_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Source_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Added_By_Worker_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Added_By_Worker_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Criteria_Match_Score_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Criteria_Match_Score_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Personal_Information_Data", Namespace = "urn:com.workday/bsvc")]
    public class Personal_Information_Data
    {
        [XmlElement(ElementName = "Hispanic_or_Latino", Namespace = "urn:com.workday/bsvc")]
        public bool Hispanic_or_Latino { get; set; }
    }

    [XmlRoot(ElementName = "Job_Applied_To_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Applied_To_Data
    {
        [XmlElement(ElementName = "Job_Application_ID", Namespace = "urn:com.workday/bsvc")]
        public string? Job_Application_ID { get; set; }

        [XmlElement(ElementName = "Job_Requisition_Reference", Namespace = "urn:com.workday/bsvc")]
        public Job_Requisition_Reference? Job_Requisition_Reference { get; set; }

        [XmlElement(ElementName = "Job_Application_Date", Namespace = "urn:com.workday/bsvc")]
        public DateTime? Job_Application_Date { get; set; }

        [XmlElement(ElementName = "Stage_Reference", Namespace = "urn:com.workday/bsvc")]
        public Stage_Reference? Stage_Reference { get; set; }

        [XmlElement(ElementName = "Workflow_Step_Reference", Namespace = "urn:com.workday/bsvc")]
        public Workflow_Step_Reference? Workflow_Step_Reference { get; set; }

        [XmlElement(ElementName = "Status_Timestamp", Namespace = "urn:com.workday/bsvc")]
        public DateTime? Status_Timestamp { get; set; }

        [XmlElement(ElementName = "Source_Reference", Namespace = "urn:com.workday/bsvc")]
        public Source_Reference? Source_Reference { get; set; }

        [XmlElement(ElementName = "Added_By_Worker_Reference", Namespace = "urn:com.workday/bsvc")]
        public Added_By_Worker_Reference? Added_By_Worker_Reference { get; set; }

        [XmlElement(ElementName = "Criteria_Match_Score_Reference", Namespace = "urn:com.workday/bsvc")]
        public Criteria_Match_Score_Reference? Criteria_Match_Score_Reference { get; set; }

        [XmlElement(ElementName = "Personal_Information_Data", Namespace = "urn:com.workday/bsvc")]
        public Personal_Information_Data? Personal_Information_Data { get; set; }
    }

    [XmlRoot(ElementName = "Skill_Data", Namespace = "urn:com.workday/bsvc")]
    public class Skill_Data
    {
        [XmlElement(ElementName = "Skill_Name", Namespace = "urn:com.workday/bsvc")]
        public string? Skill_Name { get; set; }

        [XmlElement(ElementName = "Skill_Reference", Namespace = "urn:com.workday/bsvc")]
        public Skill_Reference? Skill_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Skill_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Skill_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Company_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Company_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Experience_Data", Namespace = "urn:com.workday/bsvc")]
    public class Experience_Data
    {
        [XmlElement(ElementName = "Company_Reference", Namespace = "urn:com.workday/bsvc")]
        public Company_Reference? Company_Reference { get; set; }

        [XmlElement(ElementName = "Company_Name", Namespace = "urn:com.workday/bsvc")]
        public string? Company_Name { get; set; }

        [XmlElement(ElementName = "Title", Namespace = "urn:com.workday/bsvc")]
        public string? Title { get; set; }

        [XmlElement(ElementName = "Location", Namespace = "urn:com.workday/bsvc")]
        public string? Location { get; set; }

        [XmlElement(ElementName = "Start_Month", Namespace = "urn:com.workday/bsvc")]
        public string? Start_Month { get; set; }

        [XmlElement(ElementName = "Start_Year", Namespace = "urn:com.workday/bsvc")]
        public string? Start_Year { get; set; }

        [XmlElement(ElementName = "End_Month", Namespace = "urn:com.workday/bsvc")]
        public string? End_Month { get; set; }

        [XmlElement(ElementName = "End_Year", Namespace = "urn:com.workday/bsvc")]
        public string? End_Year { get; set; }

        [XmlElement(ElementName = "Currently_Work_Here", Namespace = "urn:com.workday/bsvc")]
        public string? Currently_Work_Here { get; set; }
        [XmlElement(ElementName = "Description", Namespace = "urn:com.workday/bsvc")]
        public string? Description { get; set; }
    }

    [XmlRoot(ElementName = "School_Reference", Namespace = "urn:com.workday/bsvc")]
    public class School_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Degree_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Degree_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Field_of_Study_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Field_of_Study_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Education_Data", Namespace = "urn:com.workday/bsvc")]
    public class Education_Data
    {
        [XmlElement(ElementName = "School_Reference", Namespace = "urn:com.workday/bsvc")]
        public School_Reference? School_Reference { get; set; }

        [XmlElement(ElementName = "School_Name", Namespace = "urn:com.workday/bsvc")]
        public string? School_Name { get; set; }

        [XmlElement(ElementName = "Degree_Reference", Namespace = "urn:com.workday/bsvc")]
        public Degree_Reference? Degree_Reference { get; set; }

        [XmlElement(ElementName = "Field_of_Study_Reference", Namespace = "urn:com.workday/bsvc")]
        public Field_of_Study_Reference? Field_of_Study_Reference { get; set; }

        [XmlElement(ElementName = "Grade_Average", Namespace = "urn:com.workday/bsvc")]
        public string? Grade_Average { get; set; }
    }

    [XmlRoot(ElementName = "Language_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Language_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Language_Proficiency_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Language_Proficiency_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Language_Ability_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Language_Ability_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Language_Ability_Data", Namespace = "urn:com.workday/bsvc")]
    public class Language_Ability_Data
    {
        [XmlElement(ElementName = "Language_Proficiency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Language_Proficiency_Reference? Language_Proficiency_Reference { get; set; }

        [XmlElement(ElementName = "Language_Ability_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Language_Ability_Type_Reference? Language_Ability_Type_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Language_Ability", Namespace = "urn:com.workday/bsvc")]
    public class Language_Ability
    {
        [XmlElement(ElementName = "Language_Ability_Data", Namespace = "urn:com.workday/bsvc")]
        public Language_Ability_Data? Language_Ability_Data { get; set; }
    }

    [XmlRoot(ElementName = "Language", Namespace = "urn:com.workday/bsvc")]
    public class Language
    {
        [XmlElement(ElementName = "Native", Namespace = "urn:com.workday/bsvc")]
        public bool Native { get; set; }

        [XmlElement(ElementName = "Language_Ability", Namespace = "urn:com.workday/bsvc")]
        public Language_Ability? Language_Ability { get; set; }
    }

    [XmlRoot(ElementName = "Language_Data", Namespace = "urn:com.workday/bsvc")]
    public class Language_Data
    {
        [XmlElement(ElementName = "Language_Reference", Namespace = "urn:com.workday/bsvc")]
        public Language_Reference? Language_Reference { get; set; }
        [XmlElement(ElementName = "Language", Namespace = "urn:com.workday/bsvc")]
        public Language? Language { get; set; }
    }

    [XmlRoot(ElementName = "Resume_Data", Namespace = "urn:com.workday/bsvc")]
    public class Resume_Data
    {
        [XmlElement(ElementName = "Skill_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Skill_Data>? Skill_Data { get; set; }

        [XmlElement(ElementName = "Experience_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Experience_Data>? Experience_Data { get; set; }

        [XmlElement(ElementName = "Education_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Education_Data>? Education_Data { get; set; }

        [XmlElement(ElementName = "Language_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Language_Data>? Language_Data { get; set; }
        [XmlElement(ElementName = "Summary", Namespace = "urn:com.workday/bsvc")]
        public string? Summary { get; set; }
    }

    [XmlRoot(ElementName = "Job_Application_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Application_Data
    {
        [XmlElement(ElementName = "Job_Application_Reference", Namespace = "urn:com.workday/bsvc")]
        public Job_Application_Reference? Job_Application_Reference { get; set; }

        [XmlElement(ElementName = "Job_Applied_To_Data", Namespace = "urn:com.workday/bsvc")]
        public Job_Applied_To_Data? Job_Applied_To_Data { get; set; }

        [XmlElement(ElementName = "Resume_Data", Namespace = "urn:com.workday/bsvc")]
        public Resume_Data? Resume_Data { get; set; }
    }

    [XmlRoot(ElementName = "Candidate_Tag_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Candidate_Tag_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Candidate_Data", Namespace = "urn:com.workday/bsvc")]
    public class Candidate_Data
    {
        [XmlElement(ElementName = "Candidate_ID", Namespace = "urn:com.workday/bsvc")]
        public required string Candidate_ID { get; set; }

        [XmlElement(ElementName = "Name_Data", Namespace = "urn:com.workday/bsvc")]
        public Name_Data? Name_Data { get; set; }

        [XmlElement(ElementName = "Contact_Data", Namespace = "urn:com.workday/bsvc")]
        public Contact_Data? Contact_Data { get; set; }

        [XmlElement(ElementName = "Social_Media_Account_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Social_Media_Account_Data>? Social_Media_Account_Data { get; set; }

        [XmlElement(ElementName = "Status_Data", Namespace = "urn:com.workday/bsvc")]
        public Status_Data? Status_Data { get; set; }

        [XmlElement(ElementName = "Job_Application_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Job_Application_Data>? Job_Application_Data { get; set; }

        [XmlElement(ElementName = "Candidate_Tag_Reference", Namespace = "urn:com.workday/bsvc")]
        public Candidate_Tag_Reference? Candidate_Tag_Reference { get; set; }

        [XmlElement(ElementName = "Candidate_Pool_Data", Namespace = "urn:com.workday/bsvc")]
        public Candidate_Pool_Data? Candidate_Pool_Data { get; set; }

        [XmlElement(ElementName = "Pre-Hire_Reference", Namespace = "urn:com.workday/bsvc")]
        public PreHire_Reference? PreHire_Reference { get; set; }

        [XmlElement(ElementName = "Worker_Reference", Namespace = "urn:com.workday/bsvc")]
        public Worker_Reference? Worker_Reference { get; set; }

        [XmlElement(ElementName = "Candidate_Identification_Data", Namespace = "urn:com.workday/bsvc")]
        public Candidate_Identification_Data? Candidate_Identification_Data { get; set; }
    }

    [XmlRoot(ElementName = "Candidate", Namespace = "urn:com.workday/bsvc")]
    public class Candidate
    {
        [XmlElement(ElementName = "Candidate_Data", Namespace = "urn:com.workday/bsvc")]
        public required Candidate_Data Candidate_Data { get; set; }
    }

    [XmlRoot(ElementName = "Static_Candidate_Pool_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Static_Candidate_Pool_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Readiness_Status_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Readiness_Status_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Candidate_Pool_Membership_Data", Namespace = "urn:com.workday/bsvc")]
    public class Candidate_Pool_Membership_Data
    {
        [XmlElement(ElementName = "Static_Candidate_Pool_Reference", Namespace = "urn:com.workday/bsvc")]
        public Static_Candidate_Pool_Reference? Static_Candidate_Pool_Reference { get; set; }

        [XmlElement(ElementName = "Readiness_Status_Reference", Namespace = "urn:com.workday/bsvc")]
        public Readiness_Status_Reference? Readiness_Status_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Candidate_Pool_Data", Namespace = "urn:com.workday/bsvc")]
    public class Candidate_Pool_Data
    {
        [XmlElement(ElementName = "Candidate_Pool_Membership_Data", Namespace = "urn:com.workday/bsvc")]
        public Candidate_Pool_Membership_Data? Candidate_Pool_Membership_Data { get; set; }
    }

    [XmlRoot(ElementName = "Pre-Hire_Reference", Namespace = "urn:com.workday/bsvc")]
    public class PreHire_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Worker_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Worker_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Preferred_Name", Namespace = "urn:com.workday/bsvc")]
    public class Preferred_Name
    {
        [XmlElement(ElementName = "Name_Detail_Data", Namespace = "urn:com.workday/bsvc")]
        public Name_Detail_Data? Name_Detail_Data { get; set; }
    }

    [XmlRoot(ElementName = "National_ID_Reference", Namespace = "urn:com.workday/bsvc")]
    public class National_ID_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "ID_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class ID_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Verified_By_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Verified_By_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "National_ID_Data", Namespace = "urn:com.workday/bsvc")]
    public class National_ID_Data
    {
        [XmlElement(ElementName = "ID", Namespace = "urn:com.workday/bsvc")]
        public string? ID { get; set; }

        [XmlElement(ElementName = "ID_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public ID_Type_Reference? ID_Type_Reference { get; set; }

        [XmlElement(ElementName = "Country_Reference", Namespace = "urn:com.workday/bsvc")]
        public Country_Reference? Country_Reference { get; set; }

        [XmlElement(ElementName = "Issued_Date", Namespace = "urn:com.workday/bsvc")]
        public DateTime? Issued_Date { get; set; }

        [XmlElement(ElementName = "Verification_Date", Namespace = "urn:com.workday/bsvc")]
        public DateTime? Verification_Date { get; set; }

        [XmlElement(ElementName = "Verified_By_Reference", Namespace = "urn:com.workday/bsvc")]
        public Verified_By_Reference? Verified_By_Reference { get; set; }
    }

    [XmlRoot(ElementName = "National_ID_Shared_Reference", Namespace = "urn:com.workday/bsvc")]
    public class National_ID_Shared_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "National_ID", Namespace = "urn:com.workday/bsvc")]
    public class National_ID
    {
        [XmlElement(ElementName = "National_ID_Reference", Namespace = "urn:com.workday/bsvc")]
        public National_ID_Reference? National_ID_Reference { get; set; }

        [XmlElement(ElementName = "National_ID_Data", Namespace = "urn:com.workday/bsvc")]
        public National_ID_Data? National_ID_Data { get; set; }

        [XmlElement(ElementName = "National_ID_Shared_Reference", Namespace = "urn:com.workday/bsvc")]
        public National_ID_Shared_Reference? National_ID_Shared_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Candidate_Identification_Data", Namespace = "urn:com.workday/bsvc")]
    public class Candidate_Identification_Data
    {
        [XmlElement(ElementName = "National_ID", Namespace = "urn:com.workday/bsvc")]
        public National_ID? National_ID { get; set; }
    }

    [XmlRoot(ElementName = "Disposition_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Disposition_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
    public class Response_Data
    {
        [XmlElement(ElementName = "Candidate", Namespace = "urn:com.workday/bsvc")]
        public List<Candidate> Candidate { get; set; } = [];
    }

    [XmlRoot(ElementName = "Get_Candidates_Response", Namespace = "urn:com.workday/bsvc")]
    public class Get_Candidates_Response
    {
        [XmlElement(ElementName = "Response_Filter", Namespace = "urn:com.workday/bsvc")]
        public  required Response_Filter Response_Filter { get; set; }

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
        [XmlElement(ElementName = "Get_Candidates_Response", Namespace = "urn:com.workday/bsvc")]
        public required Get_Candidates_Response Get_Candidates_Response { get; set; }
    }

    [XmlRoot(ElementName = "Envelope", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
    public class Envelope
    {
        [XmlElement(ElementName = "Body", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
        public required Body Body { get; set; }

        [XmlAttribute(AttributeName = "env", Namespace = "http://www.w3.org/2000/xmlns/")]
        public string? Env { get; set; }
    }
}
