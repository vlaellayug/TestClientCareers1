using System.Xml.Schema;
using System.Xml.Serialization;

// These are the models used to generate the Put_Candidate_Request SOAP XML
// Note we disable nullable refs on this as it really confuses the serializer!

namespace Ph.Ats.WorkdayDirect.Soap.Models.Apply
{
#nullable disable

    public static class XmlNamespaces
    {
        public const string SoapEnv = "http://schemas.xmlsoap.org/soap/envelope/";
        public const string WorkdayBsvc = "urn:com.workday/bsvc";
    }

    public class WorkdayId
    {
        [XmlAttribute("type", Namespace = XmlNamespaces.WorkdayBsvc, Form = XmlSchemaForm.Qualified)]
        public string Type { get; set; }

        [XmlText]
        public string Value { get; set; }

        public WorkdayId()
        {
            Type = "WID";
            Value = "";
        }

        public WorkdayId(string type, string value)
        {
            Type = type;
            Value = value;
        }

        public WorkdayId(string value)
        {
            Type = "WID";
            Value = value;
        }

        public override string ToString() => $"{Type}: {Value}";
    }

    public class NameDetailData
    {
        [XmlElement("First_Name")]
        public string FirstName { get; set; }

        [XmlElement("Last_Name")]
        public string LastName { get; set; }
    }

    public class LegalName
    {
        [XmlElement("Name_Detail_Data")]
        public NameDetailData NameDetail { get; set; }
    }

    public class PreferredName
    {
        [XmlElement("Name_Detail_Data")]
        public NameDetailData NameDetail { get; set; }
    }

    public class NameData
    {
        [XmlElement("Legal_Name")]
        public LegalName LegalName { get; set; }

        [XmlElement("Preferred_Name")]
        public PreferredName PreferredName { get; set; }

        /// <summary>
        /// Tells the XmlSerializer to only include the Preferred_Name element when it is populated.
        /// Workday rejects the request if a Preferred_Name is sent while the tenant's "Collect Preferred
        /// Names" setting is off, so the element must be omitted entirely when no preferred name applies.
        /// </summary>
        /// <returns>True if PreferredName should be serialized, otherwise false.</returns>
        public bool ShouldSerializePreferredName()
        {
            return PreferredName != null;
        }
    }

    public class CountryReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public CountryReference()
        {
            ID = new WorkdayId();
        }

        public CountryReference(string value)
        {
            ID = new WorkdayId("ISO_3166-1_Alpha-3_Code", value);
        }
    }

    public class PhoneDeviceTypeReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }
    }

    public class CountryPhoneCodeReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public CountryPhoneCodeReference()
        {
            ID = new WorkdayId();
        }

        public CountryPhoneCodeReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class LocationData
    {
        [XmlElement("Country_Reference")]
        public CountryReference CountryReference { get; set; }

        [XmlElement("Address_Line_1")]
        public string AddressLine1 { get; set; }

        [XmlElement("Address_Line_2")]
        public string AddressLine2 { get; set; }

        [XmlElement("Address_Line_3")]
        public string AddressLine3 { get; set; }

        [XmlElement("Address_Line_4")]
        public string AddressLine4 { get; set; }

        [XmlElement("Address_Line_5")]
        public string AddressLine5 { get; set; }

        [XmlElement("Address_Line_6")]
        public string AddressLine6 { get; set; }

        [XmlElement("Address_Line_7")]
        public string AddressLine7 { get; set; }

        [XmlElement("Address_Line_8")]
        public string AddressLine8 { get; set; }

        [XmlElement("Address_Line_9")]
        public string AddressLine9 { get; set; }

        [XmlElement("City")]
        public string City { get; set; }

        [XmlElement("City_-_Local")]
        public string CityLocal { get; set; }

        [XmlElement("City_Subdivision_1")]
        public string CitySubdivision1 { get; set; }

        [XmlElement("City_Subdivision_2")]
        public string CitySubdivision2 { get; set; }

        [XmlElement("City_Subdivision_1_-_Local")]
        public string CitySubdivision1Local { get; set; }

        [XmlElement("City_Subdivision_2_-_Local")]
        public string CitySubdivision2Local { get; set; }

        [XmlElement("Country_City_Reference")]
        public CountryCityReference CountryCityReference { get; set; }

        [XmlElement("Country_Region_Reference")]
        public CountryRegionReference CountryRegionReference { get; set; }

        [XmlElement("Postal_Code")]
        public string PostalCode { get; set; }

        /// <summary>
        /// Tells the XmlSerializer to only include Address_Line_1 when a value is present, so an empty
        /// street address is omitted rather than sent as an empty element that Workday may reject on its
        /// per-country address validation.
        /// </summary>
        /// <returns>True if Address_Line_1 should be serialized, otherwise false.</returns>
        public bool ShouldSerializeAddressLine1()
        {
            return !string.IsNullOrWhiteSpace(AddressLine1);
        }
    }

    public class ContactData
    {
        [XmlElement("Email_Address")]
        public string EmailAddress { get; set; }

        [XmlElement("Phone_Number")]
        public string PhoneNumber { get; set; }

        [XmlElement("Phone_Device_Type_Reference")]
        public PhoneDeviceTypeReference PhoneDeviceTypeReference { get; set; }

        [XmlElement("Country_Phone_Code_Reference")]
        public CountryPhoneCodeReference CountryPhoneCodeReference { get; set; }

        [XmlElement("Location_Data")]
        public LocationData LocationData { get; set; }

        [XmlElement("Website_Data")]
        public WebsiteData WebsiteData { get; set; }

        /// <summary>
        /// This method tells the XmlSerializer to only include the LocationData element 
        /// if the LocationData object is not null.
        /// </summary>
        /// <returns>True if LocationData should be serialized, otherwise false.</returns>
        public bool ShouldSerializeLocationData()
        {
            return LocationData != null;
        }

        /// <summary>
        /// This method tells the XmlSerializer to only include the WebsiteData element
        /// if the WebsiteData object is not null and its UrlAddress list is not empty.
        /// </summary>
        /// <returns>True if WebsiteData should be serialized, otherwise false.</returns>
        public bool ShouldSerializeWebsiteData()
        {
            return WebsiteData != null && WebsiteData.UrlAddress != null && WebsiteData.UrlAddress.Count > 0;
        }
    }

    public class JobRequisitionReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public JobRequisitionReference()
        {
            ID = new WorkdayId();
        }

        public JobRequisitionReference(string value)
        {
            ID = new WorkdayId("Job_Requisition_ID", value);
        }
    }

    public class StageReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public StageReference()
        {
            ID = new WorkdayId();
        }
        public StageReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class JobAppliedToData
    {
        [XmlElement("Job_Requisition_Reference")]
        public JobRequisitionReference JobRequisitionReference { get; set; }

        [XmlElement("Stage_Reference")]
        public StageReference StageReference { get; set; }

        [XmlElement("Job_Application_ID")]
        public string JobApplicationID { get; set; }

        [XmlElement("Job_Application_Date", DataType = "dateTime")]
        public DateTime JobApplicationDate { get; set; } = DateTime.Now;

        [XmlElement("Workflow_Step_Reference")]
        public WorkflowStepReference WorkflowStepReference { get; set; }

        [XmlElement("Disposition_Reference")]
        public DispositionReference DispositionReference { get; set; }

        [XmlElement("Status_Timestamp", DataType = "dateTime")]
        public DateTime? StatusTimestamp { get; set; }

        [XmlElement("Source_Reference")]
        public SourceReference SourceReference { get; set; }

        [XmlElement("Referred_By_Worker_Reference")]
        public ReferredByWorkerReference ReferredByWorkerReference { get; set; }

        [XmlElement("Added_By_Worker_Reference")]
        public AddedByWorkerReference AddedByWorkerReference { get; set; }

        [XmlElement("Criteria_Match_Score_Reference")]
        public CriteriaMatchScoreReference CriteriaMatchScoreReference { get; set; }

        [XmlElement("Personal_Information_Data")]
        public PersonalInformationData PersonalInformationData { get; set; }
    }

    public class ResumeAttachmentData
    {
        [XmlElement("Filename")]
        public string Filename { get; set; }

        [XmlElement("File_Content")]
        public string FileContent { get; set; }

        [XmlElement("ID")]
        public string ID { get; set; }

        [XmlElement("Mime_Type_Reference")]
        public MimeTypeReference MimeTypeReference { get; set; }

        [XmlElement("Comment")]
        public string Comment { get; set; }

        public ResumeAttachmentData()
        {
            Filename = "";
            FileContent = "";
        }

        public ResumeAttachmentData(string filename, string base64Content)
        {
            Filename = filename;
            FileContent = base64Content;
        }
    }


    public class JobApplicationData
    {
        [XmlElement("Job_Applied_To_Data")]
        public JobAppliedToData JobAppliedToData { get; set; }

        [XmlElement("Resume_Data")]
        public ResumeData ResumeData { get; set; }

        [XmlElement("Resume_Attachment_Data", IsNullable = false)]
        public ResumeAttachmentData ResumeAttachmentData { get; set; }
    }

    public class CandidateData
    {
        [XmlElement("Name_Data")]
        public NameData NameData { get; set; }

        [XmlElement("Contact_Data")]
        public ContactData ContactData { get; set; }

        [XmlElement("Job_Application_Data")]
        public JobApplicationData JobApplicationData { get; set; }

        [XmlElement("Social_Media_Account_Data")]
        public List<SocialMediaAccountData> SocialMediaAccountData { get; set; }

        [XmlElement("Status_Data")]
        public StatusData StatusData { get; set; }

        [XmlElement("Language_Reference")]
        public List<LanguageReference> LanguageReference { get; set; }

        [XmlElement("Candidate_Tag_Reference")]
        public List<CandidateTagReference> CandidateTagReference { get; set; }
    }

    [XmlRoot("Put_Candidate_Request", Namespace = XmlNamespaces.WorkdayBsvc)]
    public class PutCandidateRequest
    {
        [XmlElement("Candidate_Data")]
        public CandidateData CandidateData { get; set; }

        [XmlAttribute("Add_Only", Namespace = XmlNamespaces.WorkdayBsvc, Form = XmlSchemaForm.Qualified)]
        public bool AddOnly { get; set; } = false;

        [XmlElement("Candidate_Reference")]
        public CandidateReference CandidateReference { get; set; }

        [XmlNamespaceDeclarations]
        public static XmlSerializerNamespaces Xmlns
        {
            get
            {
                var ns = new XmlSerializerNamespaces();
                ns.Add("wd", XmlNamespaces.WorkdayBsvc);
                return ns;
            }
            set { }
        }
    }

    public class SoapBody
    {
        [XmlElement("Put_Candidate_Request", Namespace = XmlNamespaces.WorkdayBsvc)]
        public PutCandidateRequest PutCandidateRequest { get; set; }
    }

    [XmlRoot("Envelope", Namespace = XmlNamespaces.SoapEnv)]
    public class CandidateRequestSoapEnvelope
    {
        [XmlElement("Body", Namespace = XmlNamespaces.SoapEnv)]
        public SoapBody Body { get; set; }

        [XmlNamespaceDeclarations]
        public static XmlSerializerNamespaces Xmlns
        {
            get
            {
                var ns = new XmlSerializerNamespaces();
                ns.Add("env", XmlNamespaces.SoapEnv);
                return ns;
            }
            set { }
        }
    }

    public class CandidateReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public CandidateReference()
        {
            ID = new WorkdayId();
        }

        public CandidateReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class WebsiteData
    {
        [XmlElement("URL_Address")]
        public List<string> UrlAddress { get; set; }
    }

    public class CountryCityReference
    {
        [XmlAttribute("type", Namespace = XmlNamespaces.WorkdayBsvc, Form = XmlSchemaForm.Qualified)]
        public string Type { get; set; }

        [XmlAttribute("parent_id", Namespace = XmlNamespaces.WorkdayBsvc, Form = XmlSchemaForm.Qualified)]
        public string ParentId { get; set; }

        [XmlAttribute("parent_type", Namespace = XmlNamespaces.WorkdayBsvc, Form = XmlSchemaForm.Qualified)]
        public string ParentType { get; set; }

        [XmlText]
        public string Value { get; set; }

        public CountryCityReference()
        {
            Type = "WID";
            Value = "";
        }

        public CountryCityReference(string value)
        {
            Type = "WID";
            Value = value;
        }

        public CountryCityReference(string value, string parentId, string parentType)
        {
            Type = "WID";
            Value = value;
            ParentId = parentId;
            ParentType = parentType;
        }
    }

    public class CountryRegionReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public CountryRegionReference()
        {
            ID = new WorkdayId();
        }

        public CountryRegionReference(string value)
        {
            ID = new WorkdayId("ISO_3166-2_Code", value);
        }
    }

    public class SocialNetworkTypeReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public SocialNetworkTypeReference()
        {
            ID = new WorkdayId();
        }

        public SocialNetworkTypeReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class SocialMediaAccountData
    {
        [XmlElement("Social_Network_Type_Reference")]
        public SocialNetworkTypeReference SocialNetworkTypeReference { get; set; }

        [XmlElement("Social_Network_Account_URL")]
        public string SocialNetworkAccountUrl { get; set; }

        [XmlElement("Social_Network_Account_User_Name")]
        public string SocialNetworkAccountUserName { get; set; }
    }

    public class StatusData
    {
        [XmlElement("Do_Not_Hire")]
        public bool DoNotHire { get; set; }

        [XmlElement("Withdrawn")]
        public bool Withdrawn { get; set; }
    }

    public class JobApplicationReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public JobApplicationReference()
        {
            ID = new WorkdayId();
        }

        public JobApplicationReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class WorkflowStepReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public WorkflowStepReference()
        {
            ID = new WorkdayId();
        }

        public WorkflowStepReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class DispositionReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public DispositionReference()
        {
            ID = new WorkdayId();
        }

        public DispositionReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class SourceReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public SourceReference()
        {
            ID = new WorkdayId();
        }

        public SourceReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }

        public override string ToString() => ID.ToString();
    }

    public class ReferredByWorkerReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public ReferredByWorkerReference()
        {
            ID = new WorkdayId();
        }

        public ReferredByWorkerReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class AddedByWorkerReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public AddedByWorkerReference()
        {
            ID = new WorkdayId();
        }

        public AddedByWorkerReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class CriteriaMatchScoreReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public CriteriaMatchScoreReference()
        {
            ID = new WorkdayId();
        }

        public CriteriaMatchScoreReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class GenderReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public GenderReference()
        {
            ID = new WorkdayId();
        }

        public GenderReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class EthnicityReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public EthnicityReference()
        {
            ID = new WorkdayId();
        }

        public EthnicityReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class VeteransStatusReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public VeteransStatusReference()
        {
            ID = new WorkdayId();
        }

        public VeteransStatusReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class DisabilityStatusReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public DisabilityStatusReference()
        {
            ID = new WorkdayId();
        }

        public DisabilityStatusReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class VeteransPreferenceReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public VeteransPreferenceReference()
        {
            ID = new WorkdayId();
        }

        public VeteransPreferenceReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class PersonalInformationData
    {
        [XmlElement("Gender_Reference")]
        public GenderReference GenderReference { get; set; }

        [XmlElement("Ethnicity_Reference")]
        public EthnicityReference EthnicityReference { get; set; }

        [XmlElement("Veterans_Status_Reference")]
        public VeteransStatusReference VeteransStatusReference { get; set; }

        [XmlElement("Hispanic_or_Latino")]
        public string HispanicOrLatino { get; set; }

        [XmlElement("Disability_Status_Reference")]
        public DisabilityStatusReference DisabilityStatusReference { get; set; }

        [XmlElement("Disability_Status_Last_Updated_On")]
        public string DisabilityStatusLastUpdatedOn { get; set; }

        [XmlElement("Veterans_Preference_Reference")]
        public VeteransPreferenceReference VeteransPreferenceReference { get; set; }

        // Note: Veterans_Preference_Attachment_Data is at the same level as Personal_Information_Data,
    }

    public class MimeTypeReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public MimeTypeReference()
        {
            ID = new WorkdayId();
        }

        public MimeTypeReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class SkillReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public SkillReference()
        {
            ID = new WorkdayId();
        }

        public SkillReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class SkillData
    {
        [XmlElement("Skill_Reference")]
        public SkillReference SkillReference { get; set; }

        [XmlElement("Skill_Name")]
        public string SkillName { get; set; }
    }

    public class CompanyReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public CompanyReference()
        {
            ID = new WorkdayId();
        }

        public CompanyReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class ExperienceData
    {
        [XmlElement("Company_Reference")]
        public CompanyReference CompanyReference { get; set; }

        [XmlElement("Company_Name")]
        public string CompanyName { get; set; }

        [XmlElement("Title")]
        public string Title { get; set; }

        [XmlElement("Location")]
        public string Location { get; set; }

        [XmlElement("Start_Month")]
        public string StartMonth { get; set; }

        [XmlElement("Start_Year")]
        public string StartYear { get; set; }

        [XmlElement("End_Month")]
        public string EndMonth { get; set; }

        [XmlElement("End_Year")]
        public string EndYear { get; set; }

        [XmlElement("Currently_Work_Here")]
        public bool CurrentlyWorkHere { get; set; }

        [XmlElement("Description")]
        public string Description { get; set; }
    }

    public class SchoolReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public SchoolReference()
        {
            ID = new WorkdayId();
        }

        public SchoolReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class DegreeReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public DegreeReference()
        {
            ID = new WorkdayId();
        }

        public DegreeReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class FieldOfStudyReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public FieldOfStudyReference()
        {
            ID = new WorkdayId();
        }

        public FieldOfStudyReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class EducationData
    {
        [XmlElement("School_Reference")]
        public SchoolReference SchoolReference { get; set; }

        [XmlElement("School_Name")]
        public string SchoolName { get; set; }

        [XmlElement("First_Year_Attended")]
        public string FirstYearAttended { get; set; }

        [XmlElement("Last_Year_Attended")]
        public string LastYearAttended { get; set; }

        [XmlElement("Degree_Reference")]
        public DegreeReference DegreeReference { get; set; }

        [XmlElement("Field_of_Study_Reference")]
        public FieldOfStudyReference FieldOfStudyReference { get; set; }

        [XmlElement("Grade_Average")]
        public string GradeAverage { get; set; }
    }

    public class LanguageData
    {
        [XmlElement("Language_Reference")]
        public LanguageReference LanguageReference { get; set; }

        [XmlElement("Language")]
        public Language Language { get; set; }
    }

    public class Language
    {
        [XmlElement("Native")]
        public bool Native { get; set; }

        [XmlElement("Language_Ability")]
        public LanguageAbility LanguageAbility { get; set; }
    }

    public class LanguageReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public LanguageReference()
        {
            ID = new WorkdayId();
        }

        public LanguageReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class LanguageAbility
    {
        [XmlElement("Language_Ability_Data")]
        public LanguageAbilityData LanguageAbilityData { get; set; }
    }

    public class LanguageAbilityData
    {
        [XmlElement("Language_Proficiency_Reference")]
        public LanguageProficiencyReference LanguageProficiencyReference { get; set; }

        [XmlElement("Language_Ability_Type_Reference")]
        public LanguageAbilityTypeReference LanguageAbilityTypeReference { get; set; }
    }

    public class LanguageProficiencyReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public LanguageProficiencyReference()
        {
            ID = new WorkdayId();
        }

        public LanguageProficiencyReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class LanguageAbilityTypeReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public LanguageAbilityTypeReference()
        {
            ID = new WorkdayId();
        }

        public LanguageAbilityTypeReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class MultipleChoiceAnswerReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public MultipleChoiceAnswerReference()
        {
            ID = new WorkdayId();
        }

        public MultipleChoiceAnswerReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class MultipleChoiceAnswerData
    {
        [XmlElement("Multiple_Choice_Answer_Reference")]
        public MultipleChoiceAnswerReference MultipleChoiceAnswerReference { get; set; }

        [XmlElement("Multiple_Choice_Answer_Text")]
        public string MultipleChoiceAnswerText { get; set; }
    }

    public class AnswerAttachment
    {
        [XmlElement("ID")]
        public string ID { get; set; }

        [XmlElement("Filename")]
        public string Filename { get; set; }

        [XmlElement("File_Content")]
        public string FileContent { get; set; }

        [XmlElement("Mime_Type_Reference")]
        public MimeTypeReference MimeTypeReference { get; set; }

        [XmlElement("Comment")]
        public string Comment { get; set; }
    }

    public class AttachmentAnswerData
    {
        [XmlElement("Answer_Attachment")]
        public AnswerAttachment AnswerAttachment { get; set; }
    }

    public class QuestionnaireAnswerData
    {
        [XmlElement("Question_Order")]
        public string QuestionOrder { get; set; }

        [XmlElement("Multiple_Choice_Answer_Data")]
        public List<MultipleChoiceAnswerData> MultipleChoiceAnswerData { get; set; }

        [XmlElement("Answer_Date")]
        public string AnswerDate { get; set; }

        [XmlElement("Answer_Numeric")]
        public string AnswerNumeric { get; set; }

        [XmlElement("Answer_Text")]
        public string AnswerText { get; set; }

        [XmlElement("Attachment_Answer_Data")]
        public List<AttachmentAnswerData> AttachmentAnswerData { get; set; }
    }

    public class QuestionnaireReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public QuestionnaireReference()
        {
            ID = new WorkdayId();
        }

        public QuestionnaireReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

    public class ResponseData
    {
        [XmlElement("Questionnaire_Reference")]
        public QuestionnaireReference QuestionnaireReference { get; set; }

        [XmlElement("Questionnaire_Answer_Data")]
        public List<QuestionnaireAnswerData> QuestionnaireAnswerData { get; set; }
    }

    public class QuestionnaireResponseData
    {
        [XmlElement("Response_Data")]
        public ResponseData ResponseData { get; set; }
    }

    public class ResumeData
    {
        [XmlElement("Summary")]
        public string Summary { get; set; }

        [XmlElement("Skill_Data")]
        public List<SkillData> SkillData { get; set; }

        [XmlElement("Experience_Data")]
        public List<ExperienceData> ExperienceData { get; set; }

        [XmlElement("Education_Data")]
        public List<EducationData> EducationData { get; set; }

        [XmlElement("Language_Data")]
        public List<LanguageData> LanguageData { get; set; }

        [XmlElement("Questionnaire_Response_Data")]
        public List<QuestionnaireResponseData> QuestionnaireResponseData { get; set; }
    }

    public class CandidateTagReference
    {
        [XmlElement("ID")]
        public WorkdayId ID { get; set; }

        public CandidateTagReference()
        {
            ID = new WorkdayId();
        }

        public CandidateTagReference(string value)
        {
            ID = new WorkdayId("WID", value);
        }
    }

#nullable enable
}