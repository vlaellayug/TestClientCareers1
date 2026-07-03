using System.Xml.Serialization;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;

namespace Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetQuestionnairesResponse
{
    [XmlRoot(ElementName = "Response_Filter", Namespace = "urn:com.workday/bsvc")]
    public class Response_Filter : Response_Filter_Base
    {
    }

    [XmlRoot(ElementName = "Response_Results", Namespace = "urn:com.workday/bsvc")]
    public class Response_Results : Response_Results_Base
    {
    }

    [XmlRoot(ElementName = "Questionnaire_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Questionnaire_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Questionnaire_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Questionnaire_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Question_Setup_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Question_Setup_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Question_Multiple_Choice_Answer_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Question_Multiple_Choice_Answer_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Score_for_Question_Multiple_Choice_Answers", Namespace = "urn:com.workday/bsvc")]
    public class Score_for_Question_Multiple_Choice_Answers
    {
        [XmlElement(ElementName = "Question_Multiple_Choice_Answer_Reference", Namespace = "urn:com.workday/bsvc")]
        public Question_Multiple_Choice_Answer_Reference? Question_Multiple_Choice_Answer_Reference { get; set; }

        [XmlElement(ElementName = "Score", Namespace = "urn:com.workday/bsvc")]
        public int? Score { get; set; }

        public override string ToString() => $"{Question_Multiple_Choice_Answer_Reference} ({Score})";
    }

    [XmlRoot(ElementName = "Questions_for_Questionnaire_Data", Namespace = "urn:com.workday/bsvc")]
    public class Questions_for_Questionnaire_Data
    {
        [XmlElement(ElementName = "Question_Setup_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Question_Setup_Reference Question_Setup_Reference { get; set; }

        [XmlElement(ElementName = "Order", Namespace = "urn:com.workday/bsvc")]
        public string? Order { get; set; }

        [XmlElement(ElementName = "Required", Namespace = "urn:com.workday/bsvc")]
        public bool Required { get; set; }

        [XmlElement(ElementName = "Score_for_Question_Multiple_Choice_Answers", Namespace = "urn:com.workday/bsvc")]
        public List<Score_for_Question_Multiple_Choice_Answers> Score_for_Question_Multiple_Choice_Answers { get; set; } = [];

        public override string ToString() => $"{Question_Setup_Reference}: {string.Join(", ", Score_for_Question_Multiple_Choice_Answers)}";
    }

    [XmlRoot(ElementName = "Questionnaire_Data", Namespace = "urn:com.workday/bsvc")]
    public class Questionnaire_Data
    {
        [XmlElement(ElementName = "Questionnaire_ID", Namespace = "urn:com.workday/bsvc")]
        public required string Questionnaire_ID { get; set; }

        [XmlElement(ElementName = "Questionnaire_Name", Namespace = "urn:com.workday/bsvc")]
        public required string Questionnaire_Name { get; set; } = string.Empty;

        [XmlElement(ElementName = "Questionnaire_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Questionnaire_Type_Reference Questionnaire_Type_Reference { get; set; }

        [XmlElement(ElementName = "Inactive", Namespace = "urn:com.workday/bsvc")]
        public bool Inactive { get; set; }

        [XmlElement(ElementName = "Questions_for_Questionnaire_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Questions_for_Questionnaire_Data> Questions_for_Questionnaire_Data { get; set; } = [];

        [XmlElement(ElementName = "Business_Process_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Business_Process_Type_Reference? Business_Process_Type_Reference { get; set; }

        [XmlElement(ElementName = "Questionnaire_Instructions", Namespace = "urn:com.workday/bsvc")]
        public string? Questionnaire_Instructions { get; set; }

        [XmlElement(ElementName = "Questionnaire_Display_Name", Namespace = "urn:com.workday/bsvc")]
        public string? Questionnaire_Display_Name { get; set; }

        public override string ToString() => $"{Questionnaire_ID} - {Questionnaire_Name} ({Questionnaire_Type_Reference})";
    }

    [XmlRoot(ElementName = "Questionnaire", Namespace = "urn:com.workday/bsvc")]
    public class Questionnaire
    {
        [XmlElement(ElementName = "Questionnaire_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Questionnaire_Reference Questionnaire_Reference { get; set; }
        [XmlElement(ElementName = "Questionnaire_Data", Namespace = "urn:com.workday/bsvc")]
        public required Questionnaire_Data Questionnaire_Data { get; set; }
    }

    [XmlRoot(ElementName = "Business_Process_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Business_Process_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
    public class Response_Data
    {
        [XmlElement(ElementName = "Questionnaire", Namespace = "urn:com.workday/bsvc")]
        public List<Questionnaire> Questionnaire { get; set; } = [];
    }

    [XmlRoot(ElementName = "Get_Questionnaires_Response", Namespace = "urn:com.workday/bsvc")]
    public class Get_Questionnaires_Response
    {
        [XmlElement(ElementName = "Response_Filter", Namespace = "urn:com.workday/bsvc")]
        public Response_Filter? Response_Filter { get; set; }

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
        [XmlElement(ElementName = "Get_Questionnaires_Response", Namespace = "urn:com.workday/bsvc")]
        public required Get_Questionnaires_Response Get_Questionnaires_Response { get; set; }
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