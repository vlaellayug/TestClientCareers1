using System.Xml.Serialization;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;

namespace Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetJobRequisitionsResponse
{
    [XmlRoot(ElementName = "Job_Requisition_Status_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Requisition_Status_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Request_Criteria", Namespace = "urn:com.workday/bsvc")]
    public class Request_Criteria
    {
        [XmlElement(ElementName = "Job_Requisition_Status_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Job_Requisition_Status_Reference Job_Requisition_Status_Reference { get; set; }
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
        [XmlElement(ElementName = "Include_Job_Requisition_Definition_Data", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Job_Requisition_Definition_Data { get; set; }
        [XmlElement(ElementName = "Include_Job_Requisition_Restrictions_Data", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Job_Requisition_Restrictions_Data { get; set; }
        [XmlElement(ElementName = "Include_Qualifications", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Qualifications { get; set; }
        [XmlElement(ElementName = "Include_Job_Requisition_Attachments", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Job_Requisition_Attachments { get; set; }
        [XmlElement(ElementName = "Include_Organizations", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Organizations { get; set; }
        [XmlElement(ElementName = "Include_Roles", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Roles { get; set; }
    }

    [XmlRoot(ElementName = "Response_Results", Namespace = "urn:com.workday/bsvc")]
    public class Response_Results : Response_Results_Base
    {
    }

    [XmlRoot(ElementName = "Job_Requisition_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Requisition_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Recruiting_Instruction_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Recruiting_Instruction_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Recruiting_Instruction_Data", Namespace = "urn:com.workday/bsvc")]
    public class Recruiting_Instruction_Data
    {
        [XmlElement(ElementName = "Recruiting_Instruction_Reference", Namespace = "urn:com.workday/bsvc")]
        public Recruiting_Instruction_Reference? Recruiting_Instruction_Reference { get; set; }
        [XmlElement(ElementName = "Do_Not_Send_To_Recruiting_System", Namespace = "urn:com.workday/bsvc")]
        public bool Do_Not_Send_To_Recruiting_System { get; set; }
        [XmlElement(ElementName = "Name", Namespace = "urn:com.workday/bsvc")]
        public string? Name { get; set; }
    }

    [XmlRoot(ElementName = "Job_Application_Template_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Application_Template_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Job_Requisition_Detail_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Requisition_Detail_Data
    {
        [XmlElement(ElementName = "Job_Posting_Title", Namespace = "urn:com.workday/bsvc")]
        public string Job_Posting_Title { get; set; } = string.Empty;
        [XmlElement(ElementName = "Positions_Allocated", Namespace = "urn:com.workday/bsvc")]
        public int? Positions_Allocated { get; set; }
        [XmlElement(ElementName = "Positions_Available", Namespace = "urn:com.workday/bsvc")]
        public int? Positions_Available { get; set; }
        [XmlElement(ElementName = "Academic_Tenure_Eligible", Namespace = "urn:com.workday/bsvc")]
        public string? Academic_Tenure_Eligible { get; set; }
        [XmlElement(ElementName = "Job_Description_Summary", Namespace = "urn:com.workday/bsvc")]
        public string? Job_Description_Summary { get; set; }
        [XmlElement(ElementName = "Recruiting_Instruction_Data", Namespace = "urn:com.workday/bsvc")]
        public Recruiting_Instruction_Data? Recruiting_Instruction_Data { get; set; }
        [XmlElement(ElementName = "Available_for_Recruiting", Namespace = "urn:com.workday/bsvc")]
        public bool Available_for_Recruiting { get; set; }
        [XmlElement(ElementName = "Confidential_Job_Requisition", Namespace = "urn:com.workday/bsvc")]
        public bool Confidential_Job_Requisition { get; set; }
        [XmlElement(ElementName = "Job_Application_Template_Reference", Namespace = "urn:com.workday/bsvc")]
        public Job_Application_Template_Reference? Job_Application_Template_Reference { get; set; }
        [XmlElement(ElementName = "Job_Description", Namespace = "urn:com.workday/bsvc")]
        public string? Job_Description { get; set; }
        [XmlElement(ElementName = "Additional_Job_Description", Namespace = "urn:com.workday/bsvc")]
        public string? Additional_Job_Description { get; set; }
        [XmlElement(ElementName = "Replacement_for_Worker_Reference", Namespace = "urn:com.workday/bsvc")]
        public Replacement_for_Worker_Reference? Replacement_for_Worker_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Job_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Job_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Worker_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Worker_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Position_Worker_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Position_Worker_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Primary_Location_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Primary_Location_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Primary_Job_Posting_Location_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Primary_Job_Posting_Location_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Time_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Time_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Referral_Payment_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Referral_Payment_Plan_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Hiring_Requirement_Data", Namespace = "urn:com.workday/bsvc")]
    public class Hiring_Requirement_Data
    {
        [XmlElement(ElementName = "Recruiting_Start_Date", Namespace = "urn:com.workday/bsvc")]
        public DateTime? Recruiting_Start_Date { get; set; }
        [XmlElement(ElementName = "Target_Hire_Date", Namespace = "urn:com.workday/bsvc")]
        public DateTime? Target_Hire_Date { get; set; }
        [XmlElement(ElementName = "Job_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Job_Profile_Reference? Job_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Worker_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Worker_Type_Reference? Worker_Type_Reference { get; set; }
        [XmlElement(ElementName = "Position_Worker_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Position_Worker_Type_Reference? Position_Worker_Type_Reference { get; set; }
        [XmlElement(ElementName = "Primary_Location_Reference", Namespace = "urn:com.workday/bsvc")]
        public Primary_Location_Reference? Primary_Location_Reference { get; set; }
        [XmlElement(ElementName = "Primary_Job_Posting_Location_Reference", Namespace = "urn:com.workday/bsvc")]
        public Primary_Job_Posting_Location_Reference? Primary_Job_Posting_Location_Reference { get; set; }
        [XmlElement(ElementName = "Time_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Time_Type_Reference? Time_Type_Reference { get; set; }
        [XmlElement(ElementName = "Scheduled_Weekly_Hours", Namespace = "urn:com.workday/bsvc")]
        public string? Scheduled_Weekly_Hours { get; set; }
        [XmlElement(ElementName = "Spotlight_Job", Namespace = "urn:com.workday/bsvc")]
        public bool Spotlight_Job { get; set; }
        [XmlElement(ElementName = "Referral_Payment_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
        public Referral_Payment_Plan_Reference? Referral_Payment_Plan_Reference { get; set; }
        [XmlElement(ElementName = "Remote_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Remote_Type_Reference? Remote_Type_Reference { get; set; }
        [XmlElement(ElementName = "Work_Shift_Reference", Namespace = "urn:com.workday/bsvc")]
        public Work_Shift_Reference? Work_Shift_Reference { get; set; }
        [XmlElement(ElementName = "Additional_Locations_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Additional_Locations_Reference>? Additional_Locations_Reference { get; set; }
        [XmlElement(ElementName = "Employee_Contract_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Employee_Contract_Type_Reference? Employee_Contract_Type_Reference { get; set; }
        [XmlElement(ElementName = "Target_End_Date", Namespace = "urn:com.workday/bsvc")]
        public DateTime? Target_End_Date { get; set; }
        [XmlElement(ElementName = "Additional_Job_Posting_Location_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Additional_Job_Posting_Location_Reference>? Additional_Job_Posting_Location_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Position_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Position_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Position_Data", Namespace = "urn:com.workday/bsvc")]
    public class Position_Data
    {
        [XmlElement(ElementName = "Position_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Position_Reference>? Position_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Supervisory_Organization_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Supervisory_Organization_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Compensation_Package_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Compensation_Package_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Compensation_Grade_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Compensation_Grade_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Compensation_Grade_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Compensation_Grade_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Compensatable_Guidelines_Data", Namespace = "urn:com.workday/bsvc")]
    public class Compensatable_Guidelines_Data
    {
        [XmlElement(ElementName = "Compensation_Package_Reference", Namespace = "urn:com.workday/bsvc")]
        public Compensation_Package_Reference? Compensation_Package_Reference { get; set; }
        [XmlElement(ElementName = "Compensation_Grade_Reference", Namespace = "urn:com.workday/bsvc")]
        public Compensation_Grade_Reference? Compensation_Grade_Reference { get; set; }
        [XmlElement(ElementName = "Compensation_Grade_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Compensation_Grade_Profile_Reference? Compensation_Grade_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Compensation_Step_Reference", Namespace = "urn:com.workday/bsvc")]
        public Compensation_Step_Reference? Compensation_Step_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Pay_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Pay_Plan_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Currency_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Currency_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Frequency_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Frequency_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Pay_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
    public class Pay_Plan_Sub_Data
    {
        [XmlElement(ElementName = "Pay_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
        public Pay_Plan_Reference? Pay_Plan_Reference { get; set; }
        [XmlElement(ElementName = "Amount", Namespace = "urn:com.workday/bsvc")]
        public string? Amount { get; set; }
        [XmlElement(ElementName = "Currency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Currency_Reference? Currency_Reference { get; set; }
        [XmlElement(ElementName = "Frequency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Frequency_Reference? Frequency_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Pay_Plan_Data", Namespace = "urn:com.workday/bsvc")]
    public class Pay_Plan_Data
    {
        [XmlElement(ElementName = "Pay_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
        public Pay_Plan_Sub_Data? Pay_Plan_Sub_Data { get; set; }
    }

    [XmlRoot(ElementName = "Bonus_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Bonus_Plan_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Bonus_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
    public class Bonus_Plan_Sub_Data
    {
        [XmlElement(ElementName = "Bonus_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
        public Bonus_Plan_Reference? Bonus_Plan_Reference { get; set; }
        [XmlElement(ElementName = "Individual_Target_Percent", Namespace = "urn:com.workday/bsvc")]
        public string? Individual_Target_Percent { get; set; }
        [XmlElement(ElementName = "Guaranteed_Minimum", Namespace = "urn:com.workday/bsvc")]
        public string? Guaranteed_Minimum { get; set; }
        [XmlElement(ElementName = "Percent_Assigned", Namespace = "urn:com.workday/bsvc")]
        public string? Percent_Assigned { get; set; }
        [XmlElement(ElementName = "Fixed_for_Manage_by_Basis_Total", Namespace = "urn:com.workday/bsvc")]
        public string? Fixed_for_Manage_by_Basis_Total { get; set; }
    }

    [XmlRoot(ElementName = "Bonus_Plan_Data", Namespace = "urn:com.workday/bsvc")]
    public class Bonus_Plan_Data
    {
        [XmlElement(ElementName = "Bonus_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Bonus_Plan_Sub_Data>? Bonus_Plan_Sub_Data { get; set; }
    }

    [XmlRoot(ElementName = "Merit_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Merit_Plan_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Merit_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
    public class Merit_Plan_Sub_Data
    {
        [XmlElement(ElementName = "Merit_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
        public Merit_Plan_Reference? Merit_Plan_Reference { get; set; }
        [XmlElement(ElementName = "Individual_Target_Percent", Namespace = "urn:com.workday/bsvc")]
        public string? Individual_Target_Percent { get; set; }
        [XmlElement(ElementName = "Guaranteed_Minimum", Namespace = "urn:com.workday/bsvc")]
        public string? Guaranteed_Minimum { get; set; }
    }

    [XmlRoot(ElementName = "Merit_Plan_Data", Namespace = "urn:com.workday/bsvc")]
    public class Merit_Plan_Data
    {
        [XmlElement(ElementName = "Merit_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
        public Merit_Plan_Sub_Data? Merit_Plan_Sub_Data { get; set; }
    }

    [XmlRoot(ElementName = "Stock_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Stock_Plan_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Stock_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
    public class Stock_Plan_Sub_Data
    {
        [XmlElement(ElementName = "Stock_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
        public Stock_Plan_Reference? Stock_Plan_Reference { get; set; }
        [XmlElement(ElementName = "Individual_Target_Amount", Namespace = "urn:com.workday/bsvc")]
        public string? Individual_Target_Amount { get; set; }
        [XmlElement(ElementName = "Fixed_for_Manage_by_Basis_Total", Namespace = "urn:com.workday/bsvc")]
        public string? Fixed_for_Manage_by_Basis_Total { get; set; }
        [XmlElement(ElementName = "Individual_Target_Percent", Namespace = "urn:com.workday/bsvc")]
        public string? Individual_Target_Percent { get; set; }
        [XmlElement(ElementName = "Currency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Currency_Reference? Currency_Reference { get; set; }
        [XmlElement(ElementName = "Individual_Target_Shares", Namespace = "urn:com.workday/bsvc")]
        public string? Individual_Target_Shares { get; set; }
    }

    [XmlRoot(ElementName = "Stock_Plan_Data", Namespace = "urn:com.workday/bsvc")]
    public class Stock_Plan_Data
    {
        [XmlElement(ElementName = "Stock_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Stock_Plan_Sub_Data>? Stock_Plan_Sub_Data { get; set; }
    }

    [XmlRoot(ElementName = "Requisition_Compensation_Data", Namespace = "urn:com.workday/bsvc")]
    public class Requisition_Compensation_Data
    {
        [XmlElement(ElementName = "Primary_Compensation_Basis", Namespace = "urn:com.workday/bsvc")]
        public string? Primary_Compensation_Basis { get; set; }
        [XmlElement(ElementName = "Compensatable_Guidelines_Data", Namespace = "urn:com.workday/bsvc")]
        public Compensatable_Guidelines_Data? Compensatable_Guidelines_Data { get; set; }
        [XmlElement(ElementName = "Pay_Plan_Data", Namespace = "urn:com.workday/bsvc")]
        public Pay_Plan_Data? Pay_Plan_Data { get; set; }
        [XmlElement(ElementName = "Bonus_Plan_Data", Namespace = "urn:com.workday/bsvc")]
        public Bonus_Plan_Data? Bonus_Plan_Data { get; set; }
        [XmlElement(ElementName = "Merit_Plan_Data", Namespace = "urn:com.workday/bsvc")]
        public Merit_Plan_Data? Merit_Plan_Data { get; set; }
        [XmlElement(ElementName = "Stock_Plan_Data", Namespace = "urn:com.workday/bsvc")]
        public Stock_Plan_Data? Stock_Plan_Data { get; set; }
        [XmlElement(ElementName = "Allowance_Plan_Unit_Based_Data", Namespace = "urn:com.workday/bsvc")]
        public Allowance_Plan_Unit_Based_Data? Allowance_Plan_Unit_Based_Data { get; set; }
        [XmlElement(ElementName = "Commission_Plan_Data", Namespace = "urn:com.workday/bsvc")]
        public Commission_Plan_Data? Commission_Plan_Data { get; set; }
        [XmlElement(ElementName = "Allowance_Plan_Non-Unit_Based_Data", Namespace = "urn:com.workday/bsvc")]
        public Allowance_Plan_NonUnit_Based_Data? Allowance_Plan_NonUnit_Based_Data { get; set; }
        [XmlElement(ElementName = "Calculated_Plan_Data", Namespace = "urn:com.workday/bsvc")]
        public Calculated_Plan_Data? Calculated_Plan_Data { get; set; }
    }

    [XmlRoot(ElementName = "Company_Assignment_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Company_Assignment_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Cost_Center_Assignment_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Cost_Center_Assignment_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Business_Unit_Assignment_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Business_Unit_Assignment_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Organization_Assignments_Data", Namespace = "urn:com.workday/bsvc")]
    public class Organization_Assignments_Data
    {
        [XmlElement(ElementName = "Company_Assignment_Reference", Namespace = "urn:com.workday/bsvc")]
        public Company_Assignment_Reference? Company_Assignment_Reference { get; set; }

        [XmlElement(ElementName = "Cost_Center_Assignment_Reference", Namespace = "urn:com.workday/bsvc")]
        public Cost_Center_Assignment_Reference? Cost_Center_Assignment_Reference { get; set; }

        [XmlElement(ElementName = "Business_Unit_Assignment_Reference", Namespace = "urn:com.workday/bsvc")]
        public Business_Unit_Assignment_Reference? Business_Unit_Assignment_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Organization_Data", Namespace = "urn:com.workday/bsvc")]
    public class Organization_Data
    {
        [XmlElement(ElementName = "Organization_Assignments_Data", Namespace = "urn:com.workday/bsvc")]
        public Organization_Assignments_Data? Organization_Assignments_Data { get; set; }
    }

    [XmlRoot(ElementName = "Job_Requisition_Data", Namespace = "urn:com.workday/bsvc")]
    public class Job_Requisition_Data
    {
        [XmlElement(ElementName = "Job_Requisition_Status_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Job_Requisition_Status_Reference Job_Requisition_Status_Reference { get; set; }
        [XmlElement(ElementName = "Job_Requisition_Detail_Data", Namespace = "urn:com.workday/bsvc")]
        public required Job_Requisition_Detail_Data Job_Requisition_Detail_Data { get; set; }
        [XmlElement(ElementName = "Hiring_Requirement_Data", Namespace = "urn:com.workday/bsvc")]
        public Hiring_Requirement_Data? Hiring_Requirement_Data { get; set; }
        [XmlElement(ElementName = "Position_Data", Namespace = "urn:com.workday/bsvc")]
        public Position_Data? Position_Data { get; set; }
        [XmlElement(ElementName = "Supervisory_Organization_Reference", Namespace = "urn:com.workday/bsvc")]
        public Supervisory_Organization_Reference? Supervisory_Organization_Reference { get; set; }
        [XmlElement(ElementName = "Organization_Data", Namespace = "urn:com.workday/bsvc")]
        public Organization_Data? Organization_Data { get; set; }
        [XmlElement(ElementName = "Requisition_Compensation_Data", Namespace = "urn:com.workday/bsvc")]
        public Requisition_Compensation_Data? Requisition_Compensation_Data { get; set; }
        [XmlElement(ElementName = "Questionnaire_Reference", Namespace = "urn:com.workday/bsvc")]
        public Questionnaire_Reference? Questionnaire_Reference { get; set; }
        [XmlElement(ElementName = "Assessment_Data", Namespace = "urn:com.workday/bsvc")]
        public Assessment_Data? Assessment_Data { get; set; }
        [XmlElement(ElementName = "Qualification_Data", Namespace = "urn:com.workday/bsvc")]
        public Qualification_Data? Qualification_Data { get; set; }

        public override string ToString() => this.Job_Requisition_Detail_Data.Job_Posting_Title;
    }

    [XmlRoot(ElementName = "Job_Requisition", Namespace = "urn:com.workday/bsvc")]
    public class Job_Requisition
    {
        [XmlElement(ElementName = "Job_Requisition_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Job_Requisition_Reference Job_Requisition_Reference { get; set; }
        [XmlElement(ElementName = "Job_Requisition_Data", Namespace = "urn:com.workday/bsvc")]
        public required Job_Requisition_Data Job_Requisition_Data { get; set; }
    }

    [XmlRoot(ElementName = "Remote_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Remote_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Work_Shift_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Work_Shift_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Questionnaire_for_External_Career_Site_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Questionnaire_for_External_Career_Site_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Questionnaire_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Questionnaire_Reference
    {
        [XmlElement(ElementName = "Questionnaire_for_External_Career_Site_Reference", Namespace = "urn:com.workday/bsvc")]
        public Questionnaire_for_External_Career_Site_Reference? Questionnaire_for_External_Career_Site_Reference { get; set; }
        [XmlElement(ElementName = "Questionnaire_for_Internal_Career_Site_Reference", Namespace = "urn:com.workday/bsvc")]
        public Questionnaire_for_Internal_Career_Site_Reference? Questionnaire_for_Internal_Career_Site_Reference { get; set; }
        [XmlElement(ElementName = "Secondary_Questionnaire_for_Internal_Career_Site_Reference", Namespace = "urn:com.workday/bsvc")]
        public Secondary_Questionnaire_for_Internal_Career_Site_Reference? Secondary_Questionnaire_for_Internal_Career_Site_Reference { get; set; }
        [XmlElement(ElementName = "Secondary_Questionnaire_for_External_Career_Site_Reference", Namespace = "urn:com.workday/bsvc")]
        public Secondary_Questionnaire_for_External_Career_Site_Reference? Secondary_Questionnaire_for_External_Career_Site_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Inline_Assessment_Test_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Inline_Assessment_Test_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Assessment_Data", Namespace = "urn:com.workday/bsvc")]
    public class Assessment_Data
    {
        [XmlElement(ElementName = "Inline_Assessment_Test_Reference", Namespace = "urn:com.workday/bsvc")]
        public Inline_Assessment_Test_Reference? Inline_Assessment_Test_Reference { get; set; }
        [XmlElement(ElementName = "Default_Assessment_Tests_Reference", Namespace = "urn:com.workday/bsvc")]
        public Default_Assessment_Tests_Reference? Default_Assessment_Tests_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Unit_Allowance_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Unit_Allowance_Plan_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Unit_Allowance_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
    public class Unit_Allowance_Plan_Sub_Data
    {
        [XmlElement(ElementName = "Unit_Allowance_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
        public Unit_Allowance_Plan_Reference? Unit_Allowance_Plan_Reference { get; set; }
        [XmlElement(ElementName = "Number_of_Units", Namespace = "urn:com.workday/bsvc")]
        public string? Number_of_Units { get; set; }
        [XmlElement(ElementName = "Frequency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Frequency_Reference? Frequency_Reference { get; set; }
        [XmlElement(ElementName = "Per_Unit_Amount", Namespace = "urn:com.workday/bsvc")]
        public string? Per_Unit_Amount { get; set; }
        [XmlElement(ElementName = "Currency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Currency_Reference? Currency_Reference { get; set; }
        [XmlElement(ElementName = "Fixed_for_Manage_by_Basis_Total", Namespace = "urn:com.workday/bsvc")]
        public string? Fixed_for_Manage_by_Basis_Total { get; set; }
    }

    [XmlRoot(ElementName = "Allowance_Plan_Unit_Based_Data", Namespace = "urn:com.workday/bsvc")]
    public class Allowance_Plan_Unit_Based_Data
    {
        [XmlElement(ElementName = "Unit_Allowance_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
        public Unit_Allowance_Plan_Sub_Data? Unit_Allowance_Plan_Sub_Data { get; set; }
    }

    [XmlRoot(ElementName = "Additional_Locations_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Additional_Locations_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Employee_Contract_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Employee_Contract_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Questionnaire_for_Internal_Career_Site_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Questionnaire_for_Internal_Career_Site_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Secondary_Questionnaire_for_Internal_Career_Site_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Secondary_Questionnaire_for_Internal_Career_Site_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Secondary_Questionnaire_for_External_Career_Site_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Secondary_Questionnaire_for_External_Career_Site_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Commission_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Commission_Plan_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Draw_Frequency_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Draw_Frequency_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Commission_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
    public class Commission_Plan_Sub_Data
    {
        [XmlElement(ElementName = "Commission_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
        public Commission_Plan_Reference? Commission_Plan_Reference { get; set; }
        [XmlElement(ElementName = "Target_Amount", Namespace = "urn:com.workday/bsvc")]
        public string? Target_Amount { get; set; }
        [XmlElement(ElementName = "Currency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Currency_Reference? Currency_Reference { get; set; }
        [XmlElement(ElementName = "Frequency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Frequency_Reference? Frequency_Reference { get; set; }
        [XmlElement(ElementName = "Draw_Amount", Namespace = "urn:com.workday/bsvc")]
        public string? Draw_Amount { get; set; }
        [XmlElement(ElementName = "Draw_Frequency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Draw_Frequency_Reference? Draw_Frequency_Reference { get; set; }
        [XmlElement(ElementName = "Recoverable", Namespace = "urn:com.workday/bsvc")]
        public string? Recoverable { get; set; }
        [XmlElement(ElementName = "Fixed_for_Manage_by_Basis_Total", Namespace = "urn:com.workday/bsvc")]
        public string? Fixed_for_Manage_by_Basis_Total { get; set; }
    }

    [XmlRoot(ElementName = "Commission_Plan_Data", Namespace = "urn:com.workday/bsvc")]
    public class Commission_Plan_Data
    {
        [XmlElement(ElementName = "Commission_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
        public Commission_Plan_Sub_Data? Commission_Plan_Sub_Data { get; set; }
    }

    [XmlRoot(ElementName = "Competency_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Competency_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Competency_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Competency_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Proficiency_Rating_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Proficiency_Rating_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Competency_Profile_Data", Namespace = "urn:com.workday/bsvc")]
    public class Competency_Profile_Data
    {
        [XmlElement(ElementName = "Competency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Competency_Reference? Competency_Reference { get; set; }
        [XmlElement(ElementName = "Proficiency_Rating_Reference", Namespace = "urn:com.workday/bsvc")]
        public Proficiency_Rating_Reference? Proficiency_Rating_Reference { get; set; }
        [XmlElement(ElementName = "Required", Namespace = "urn:com.workday/bsvc")]
        public string? Required { get; set; }
    }

    [XmlRoot(ElementName = "Competency_Data", Namespace = "urn:com.workday/bsvc")]
    public class Competency_Data
    {
        [XmlElement(ElementName = "Competency_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Competency_Profile_Reference? Competency_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Competency_Profile_Data", Namespace = "urn:com.workday/bsvc")]
        public Competency_Profile_Data? Competency_Profile_Data { get; set; }
    }

    [XmlRoot(ElementName = "Certification_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Certification_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Certification_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Certification_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Qualification_Source_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Qualification_Source_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Certification_Profile_Data", Namespace = "urn:com.workday/bsvc")]
    public class Certification_Profile_Data
    {
        [XmlElement(ElementName = "Certification_Reference", Namespace = "urn:com.workday/bsvc")]
        public Certification_Reference? Certification_Reference { get; set; }
        [XmlElement(ElementName = "Certification_Name", Namespace = "urn:com.workday/bsvc")]
        public string? Certification_Name { get; set; }
        [XmlElement(ElementName = "Certification_Issuer", Namespace = "urn:com.workday/bsvc")]
        public string? Certification_Issuer { get; set; }
        [XmlElement(ElementName = "Required", Namespace = "urn:com.workday/bsvc")]
        public string? Required { get; set; }
        [XmlElement(ElementName = "Qualification_Source_Reference", Namespace = "urn:com.workday/bsvc")]
        public Qualification_Source_Reference? Qualification_Source_Reference { get; set; }
        [XmlElement(ElementName = "Country_Reference", Namespace = "urn:com.workday/bsvc")]
        public Country_Reference? Country_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Certification_Data", Namespace = "urn:com.workday/bsvc")]
    public class Certification_Data
    {
        [XmlElement(ElementName = "Certification_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Certification_Profile_Reference? Certification_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Certification_Profile_Data", Namespace = "urn:com.workday/bsvc")]
        public Certification_Profile_Data? Certification_Profile_Data { get; set; }
    }

    [XmlRoot(ElementName = "Education_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Education_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Degree_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Degree_Reference: IDList
    {
    }

    [XmlRoot(ElementName = "Education_Profile_Data", Namespace = "urn:com.workday/bsvc")]
    public class Education_Profile_Data
    {
        [XmlElement(ElementName = "Degree_Reference", Namespace = "urn:com.workday/bsvc")]
        public Degree_Reference? Degree_Reference { get; set; }
        [XmlElement(ElementName = "Required", Namespace = "urn:com.workday/bsvc")]
        public string? Required { get; set; }
        [XmlElement(ElementName = "Field_Of_Study_Reference", Namespace = "urn:com.workday/bsvc")]
        public Field_Of_Study_Reference? Field_Of_Study_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Education_Data", Namespace = "urn:com.workday/bsvc")]
    public class Education_Data
    {
        [XmlElement(ElementName = "Education_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Education_Profile_Reference? Education_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Education_Profile_Data", Namespace = "urn:com.workday/bsvc")]
        public Education_Profile_Data? Education_Profile_Data { get; set; }
    }

    [XmlRoot(ElementName = "Field_Of_Study_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Field_Of_Study_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Responsibility_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Responsibility_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Responsibility_Profile_Data", Namespace = "urn:com.workday/bsvc")]
    public class Responsibility_Profile_Data
    {
        [XmlElement(ElementName = "Responsibility", Namespace = "urn:com.workday/bsvc")]
        public string? Responsibility { get; set; }
        [XmlElement(ElementName = "Required", Namespace = "urn:com.workday/bsvc")]
        public string? Required { get; set; }
        [XmlElement(ElementName = "Qualification_Source_Reference", Namespace = "urn:com.workday/bsvc")]
        public Qualification_Source_Reference? Qualification_Source_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Responsibility_Data", Namespace = "urn:com.workday/bsvc")]
    public class Responsibility_Data
    {
        [XmlElement(ElementName = "Responsibility_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Responsibility_Profile_Reference? Responsibility_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Responsibility_Profile_Data", Namespace = "urn:com.workday/bsvc")]
        public Responsibility_Profile_Data? Responsibility_Profile_Data { get; set; }
    }

    [XmlRoot(ElementName = "Worker_Experience_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Worker_Experience_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Work_Experience_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Work_Experience_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Work_Experience_Rating_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Work_Experience_Rating_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Work_Experience_Data", Namespace = "urn:com.workday/bsvc")]
    public class Work_Experience_Data
    {
        [XmlElement(ElementName = "Work_Experience_Reference", Namespace = "urn:com.workday/bsvc")]
        public Work_Experience_Reference? Work_Experience_Reference { get; set; }
        [XmlElement(ElementName = "Work_Experience_Rating_Reference", Namespace = "urn:com.workday/bsvc")]
        public Work_Experience_Rating_Reference? Work_Experience_Rating_Reference { get; set; }
        [XmlElement(ElementName = "Required", Namespace = "urn:com.workday/bsvc")]
        public bool Required { get; set; }
        [XmlElement(ElementName = "Qualification_Source_Reference", Namespace = "urn:com.workday/bsvc")]
        public Qualification_Source_Reference? Qualification_Source_Reference { get; set; }
        [XmlElement(ElementName = "Worker_Experience_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Worker_Experience_Profile_Reference? Worker_Experience_Profile_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Skill_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Skill_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Skill_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Skill_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Skill_Profile_Data", Namespace = "urn:com.workday/bsvc")]
    public class Skill_Profile_Data
    {
        [XmlElement(ElementName = "Skill_Reference", Namespace = "urn:com.workday/bsvc")]
        public Skill_Reference? Skill_Reference { get; set; }
        [XmlElement(ElementName = "Name", Namespace = "urn:com.workday/bsvc")]
        public string? Name { get; set; }
        [XmlElement(ElementName = "Required", Namespace = "urn:com.workday/bsvc")]
        public bool Required { get; set; }
    }

    [XmlRoot(ElementName = "Skill_Data", Namespace = "urn:com.workday/bsvc")]
    public class Skill_Data
    {
        [XmlElement(ElementName = "Skill_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Skill_Profile_Reference? Skill_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Skill_Profile_Data", Namespace = "urn:com.workday/bsvc")]
        public Skill_Profile_Data? Skill_Profile_Data { get; set; }
    }

    [XmlRoot(ElementName = "Qualification_Data", Namespace = "urn:com.workday/bsvc")]
    public class Qualification_Data
    {
        [XmlElement(ElementName = "Competency_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Competency_Data>? Competency_Data { get; set; }
        [XmlElement(ElementName = "Certification_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Certification_Data>? Certification_Data { get; set; }
        [XmlElement(ElementName = "Education_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Education_Data>? Education_Data { get; set; }
        [XmlElement(ElementName = "Responsibility_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Responsibility_Data>? Responsibility_Data { get; set; }
        [XmlElement(ElementName = "Work_Experience_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Work_Experience_Data>? Work_Experience_Data { get; set; }
        [XmlElement(ElementName = "Skill_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Skill_Data>? Skill_Data { get; set; }
        [XmlElement(ElementName = "Language_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Language_Data>? Language_Data { get; set; }
        [XmlElement(ElementName = "Training_Data", Namespace = "urn:com.workday/bsvc")]
        public Training_Data? Training_Data { get; set; }
    }

    [XmlRoot(ElementName = "Language_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Language_Profile_Reference : IDList
    {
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

    [XmlRoot(ElementName = "Language_Profile_Data", Namespace = "urn:com.workday/bsvc")]
    public class Language_Profile_Data
    {
        [XmlElement(ElementName = "Language_Reference", Namespace = "urn:com.workday/bsvc")]
        public Language_Reference? Language_Reference { get; set; }
        [XmlElement(ElementName = "Language_Ability_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Language_Ability_Data>? Language_Ability_Data { get; set; }
        [XmlElement(ElementName = "Required", Namespace = "urn:com.workday/bsvc")]
        public bool Required { get; set; }
        [XmlElement(ElementName = "Qualification_Source_Reference", Namespace = "urn:com.workday/bsvc")]
        public Qualification_Source_Reference? Qualification_Source_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Language_Data", Namespace = "urn:com.workday/bsvc")]
    public class Language_Data
    {
        [XmlElement(ElementName = "Language_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Language_Profile_Reference? Language_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Language_Profile_Data", Namespace = "urn:com.workday/bsvc")]
        public Language_Profile_Data? Language_Profile_Data { get; set; }
    }

    [XmlRoot(ElementName = "Allowance_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Allowance_Plan_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Allowance_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
    public class Allowance_Plan_Sub_Data
    {
        [XmlElement(ElementName = "Allowance_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
        public Allowance_Plan_Reference? Allowance_Plan_Reference { get; set; }
        [XmlElement(ElementName = "Percent", Namespace = "urn:com.workday/bsvc")]
        public string? Percent { get; set; }
        [XmlElement(ElementName = "Currency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Currency_Reference? Currency_Reference { get; set; }
        [XmlElement(ElementName = "Frequency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Frequency_Reference? Frequency_Reference { get; set; }
        [XmlElement(ElementName = "Fixed_for_Manage_by_Basis_Total", Namespace = "urn:com.workday/bsvc")]
        public string? Fixed_for_Manage_by_Basis_Total { get; set; }
        [XmlElement(ElementName = "Amount", Namespace = "urn:com.workday/bsvc")]
        public string? Amount { get; set; }
    }

    [XmlRoot(ElementName = "Allowance_Plan_Non-Unit_Based_Data", Namespace = "urn:com.workday/bsvc")]
    public class Allowance_Plan_NonUnit_Based_Data
    {
        [XmlElement(ElementName = "Allowance_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Allowance_Plan_Sub_Data>? Allowance_Plan_Sub_Data { get; set; }
    }

    [XmlRoot(ElementName = "Additional_Job_Posting_Location_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Additional_Job_Posting_Location_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Compensation_Step_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Compensation_Step_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Default_Assessment_Tests_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Default_Assessment_Tests_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Country_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Country_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Calculated_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Calculated_Plan_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Calculated_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
    public class Calculated_Plan_Sub_Data
    {
        [XmlElement(ElementName = "Calculated_Plan_Reference", Namespace = "urn:com.workday/bsvc")]
        public Calculated_Plan_Reference? Calculated_Plan_Reference { get; set; }
        [XmlElement(ElementName = "Currency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Currency_Reference? Currency_Reference { get; set; }
        [XmlElement(ElementName = "Frequency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Frequency_Reference? Frequency_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Calculated_Plan_Data", Namespace = "urn:com.workday/bsvc")]
    public class Calculated_Plan_Data
    {
        [XmlElement(ElementName = "Calculated_Plan_Sub_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Calculated_Plan_Sub_Data>? Calculated_Plan_Sub_Data { get; set; }
    }

    [XmlRoot(ElementName = "Replacement_for_Worker_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Replacement_for_Worker_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Training_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Training_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Training_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Training_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Training_Profile_Data", Namespace = "urn:com.workday/bsvc")]
    public class Training_Profile_Data
    {
        [XmlElement(ElementName = "Training_Name", Namespace = "urn:com.workday/bsvc")]
        public string? Training_Name { get; set; }
        [XmlElement(ElementName = "Description", Namespace = "urn:com.workday/bsvc")]
        public string? Description { get; set; }
        [XmlElement(ElementName = "Training_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Training_Type_Reference? Training_Type_Reference { get; set; }
        [XmlElement(ElementName = "Required", Namespace = "urn:com.workday/bsvc")]
        public bool Required { get; set; }
        [XmlElement(ElementName = "Qualification_Source_Reference", Namespace = "urn:com.workday/bsvc")]
        public Qualification_Source_Reference? Qualification_Source_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Training_Data", Namespace = "urn:com.workday/bsvc")]
    public class Training_Data
    {
        [XmlElement(ElementName = "Training_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Training_Profile_Reference? Training_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Training_Profile_Data", Namespace = "urn:com.workday/bsvc")]
        public Training_Profile_Data? Training_Profile_Data { get; set; }
    }

    [XmlRoot(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
    public class Response_Data
    {
        [XmlElement(ElementName = "Job_Requisition", Namespace = "urn:com.workday/bsvc")]
        public List<Job_Requisition> Job_Requisition { get; set; } = [];
    }

    [XmlRoot(ElementName = "Get_Job_Requisitions_Response", Namespace = "urn:com.workday/bsvc")]
    public class Get_Job_Requisitions_Response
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
        public required string Wd { get; set; }
        [XmlAttribute(AttributeName = "version", Namespace = "urn:com.workday/bsvc")]
        public required string Version { get; set; }
    }

    [XmlRoot(ElementName = "Body", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
    public class Body
    {
        [XmlElement(ElementName = "Get_Job_Requisitions_Response", Namespace = "urn:com.workday/bsvc")]
        public required Get_Job_Requisitions_Response Get_Job_Requisitions_Response { get; set; }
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
