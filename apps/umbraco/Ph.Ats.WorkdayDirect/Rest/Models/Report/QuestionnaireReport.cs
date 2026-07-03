using System.Xml.Schema;
using System.Xml.Serialization;

namespace Ph.Ats.WorkdayDirect.Rest.Models.Report
{
    internal static class Constants
    {
        /// <summary>
        /// Gets the XML namespace used in the Workday Report API for questionnaire RaaS report.
        /// This is a PLACHOLDER value and is replaced at runtime with the actual namespace set in config at <see cref="Config.RaaSConfig.XmlNamespace"/>.
        /// </summary>
        public const string Namespace = "urn:com.workday.report/Questionnaire";
    }

    [XmlType(Namespace = Constants.Namespace)]
    public abstract class ID_Descriptor_Base
    {
        [XmlElement(ElementName = "ID", Namespace = Constants.Namespace)]
        public List<ID> ID { get; set; } = [];

        [XmlAttribute(Form = XmlSchemaForm.Qualified)]
        public string? Descriptor { get; set; }

        public override string ToString() => $"{Descriptor}";
    }

    [XmlRoot(ElementName = "Q_Type", Namespace = Constants.Namespace)]
    public class Q_Type : ID_Descriptor_Base
    {
    }

    [XmlRoot(ElementName = "Q_Display", Namespace = Constants.Namespace)]
    public class Q_Display : ID_Descriptor_Base
    {
    }

    [XmlRoot(ElementName = "ID", Namespace = Constants.Namespace)]
    public class ID
    {
        [XmlAttribute(AttributeName = "type", Namespace = Constants.Namespace, Form = XmlSchemaForm.Qualified)]
        public required string Type { get; set; }

        [XmlText]
        public required string Text { get; set; }

        public override string ToString() => $"{Type}: {Text}";
    }

    [XmlRoot(ElementName = "Q_Answers", Namespace = Constants.Namespace)]
    public class Q_Answers : ID_Descriptor_Base
    {
    }

    // Branching answer wrapper (same structure as Q_Answers)
    [XmlRoot(ElementName = "Q_Branch_Answers", Namespace = Constants.Namespace)]
    public class Q_Branch_Answers : ID_Descriptor_Base
    {
    }

    // Parent branching question (holds the parent question WID)
    [XmlRoot(ElementName = "Q_Parent_Branch", Namespace = Constants.Namespace)]
    public class Q_Parent_Branch : ID_Descriptor_Base
    {
    }

    [XmlRoot(ElementName = "Questions", Namespace = Constants.Namespace)]
    public class Questions
    {
        [XmlElement(ElementName = "Q_ID", Namespace = Constants.Namespace)]
        public required string QuestionID { get; set; }

        [XmlElement(ElementName = "Q_Name", Namespace = Constants.Namespace)]
        public required string QuestionName { get; set; }

        [XmlElement(ElementName = "Q_Type", Namespace = Constants.Namespace)]
        public required Q_Type QuestionType { get; set; }

        [XmlElement(ElementName = "Q_Body", Namespace = Constants.Namespace)]
        public string? QuestionBody { get; set; }

        [XmlElement(ElementName = "Q_Answers", Namespace = Constants.Namespace)]
        public List<Q_Answers> QuestionAnswers { get; set; } = [];

        [XmlElement(ElementName = "Q_Required", Namespace = Constants.Namespace)]
        public bool Required { get; set; }

        [XmlElement(ElementName = "Q_Display", Namespace = Constants.Namespace)]
        public Q_Display? Display { get; set; }

        [XmlElement(ElementName = "Q_Order", Namespace = Constants.Namespace)]
        public required string Order { get; set; }

        [XmlElement(ElementName = "Q_Is_Branching", Namespace = Constants.Namespace)]
        public bool IsBranching { get; set; }

        // Which answers on the parent question trigger this question
        [XmlElement(ElementName = "Q_Branch_Answers", Namespace = Constants.Namespace)]
        public List<Q_Branch_Answers> BranchAnswers { get; set; } = [];

        // Parent branching question (its WID is inside ID list)
        [XmlElement(ElementName = "Q_Parent_Branch", Namespace = Constants.Namespace)]
        public Q_Parent_Branch? ParentBranch { get; set; }

        public override string ToString() => $"{QuestionID}: {QuestionName} ({QuestionType.Descriptor})";
    }

    [XmlRoot(ElementName = "Report_Entry", Namespace = Constants.Namespace)]
    public class QuestionnaireEntry
    {
        [XmlElement(ElementName = "Questionnaire_ID", Namespace = Constants.Namespace)]
        public required string QuestionnaireID { get; set; }

        [XmlElement(ElementName = "Name", Namespace = Constants.Namespace)]
        public required string Name { get; set; } = string.Empty;

        [XmlElement(ElementName = "Questions", Namespace = Constants.Namespace)]
        public List<Questions> Questions { get; set; } = [];

        [XmlElement(ElementName = "Instructions", Namespace = Constants.Namespace)]
        public string? Instructions { get; set; }

        [XmlElement(ElementName = "Display_Name", Namespace = Constants.Namespace)]
        public string? DisplayName { get; set; }

        public override string ToString() => $"{QuestionnaireID}: {Name} ({DisplayName}) - {Questions.Count} Questions";
    }

    [XmlRoot(ElementName = "Report_Data", Namespace = Constants.Namespace)]
    public class QuestionnairesReport
    {
        [XmlElement(ElementName = "Report_Entry", Namespace = Constants.Namespace)]
        public List<QuestionnaireEntry> Questionnaires { get; set; } = [];
    }
}
