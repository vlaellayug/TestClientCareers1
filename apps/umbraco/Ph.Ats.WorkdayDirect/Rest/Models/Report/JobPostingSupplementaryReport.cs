using System.Xml.Schema;
using System.Xml.Serialization;

namespace Ph.Ats.WorkdayDirect.Rest.Models.Report.JobPostingSupplementary
{
    internal static class Constants
    {
        /// <summary>
        /// Placeholder XML namespace used by the strongly-typed Job Posting Supplementary RaaS report model.
        /// The actual incoming namespace (e.g. <c>urn:com.workday/bsvc</c>) is configured via
        /// <see cref="Config.RaaSConfig.JobPostingSupplementaryXmlNamespace"/> and rewritten to this value
        /// before deserialization.
        /// </summary>
        public const string Namespace = "urn:com.workday.report/JobPostingSupplementary";
    }

    /* The following is an EXAMPLE of a supplementary RaaS but the actual models will depend on the RaaS XML */
    /* You will need to update these to match the RaaS you get, when set */

    [XmlType(Namespace = Constants.Namespace)]
    public class Id
    {
        [XmlAttribute(AttributeName = "type", Namespace = Constants.Namespace, Form = XmlSchemaForm.Qualified)]
        public required string Type { get; set; }

        [XmlAttribute(AttributeName = "parent_type", Namespace = Constants.Namespace, Form = XmlSchemaForm.Qualified)]
        public string? ParentType { get; set; }

        [XmlAttribute(AttributeName = "parent_id", Namespace = Constants.Namespace, Form = XmlSchemaForm.Qualified)]
        public string? ParentId { get; set; }

        [XmlText]
        public required string Value { get; set; }

        public override string ToString() => $"{Type}: {Value}";
    }

    [XmlType(Namespace = Constants.Namespace)]
    public class IdDescriptor
    {
        [XmlAttribute(AttributeName = "Descriptor", Form = XmlSchemaForm.Qualified)]
        public string? Descriptor { get; set; }

        [XmlElement(ElementName = "ID", Namespace = Constants.Namespace)]
        public List<Id> Ids { get; set; } = [];

        public override string ToString() => $"{Descriptor}";
    }

    [XmlType(Namespace = Constants.Namespace)]
    public class JobRequisitionGroup
    {
        [XmlElement(ElementName = "Job_Req_ID", Namespace = Constants.Namespace)]
        public required string JobReqId { get; set; }

        [XmlElement(ElementName = "Job_Family_Group", Namespace = Constants.Namespace)]
        public IdDescriptor? JobFamilyGroup { get; set; }

        public override string ToString() => $"{JobReqId}";
    }

    [XmlType(Namespace = Constants.Namespace)]
    public class JobPostingGroup
    {
        [XmlElement(ElementName = "startDate", Namespace = Constants.Namespace)]
        public string? StartDate { get; set; }

        public override string ToString() => $"{StartDate}";
    }

    [XmlRoot(ElementName = "Report_Entry", Namespace = Constants.Namespace)]
    public class JobPostingSupplementaryEntry
    {
        [XmlElement(ElementName = "Job_Requisition_group", Namespace = Constants.Namespace)]
        public required JobRequisitionGroup JobRequisitionGroup { get; set; }

        [XmlElement(ElementName = "JobPosting_group", Namespace = Constants.Namespace)]
        public JobPostingGroup? JobPostingGroup { get; set; }

        [XmlElement(ElementName = "url", Namespace = Constants.Namespace)]
        public string? Url { get; set; }

        public override string ToString() => $"{JobRequisitionGroup?.JobReqId}";
    }

    [XmlRoot(ElementName = "Report_Data", Namespace = Constants.Namespace)]
    public class JobPostingSupplementaryReport
    {
        [XmlElement(ElementName = "Report_Entry", Namespace = Constants.Namespace)]
        public List<JobPostingSupplementaryEntry> Entries { get; set; } = [];
    }
}
