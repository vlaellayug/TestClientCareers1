using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

namespace Ph.Ats.WorkdayDirect.Soap.Models.Common
{
    [XmlRoot(ElementName = "ID", Namespace = "urn:com.workday/bsvc")]
    public class ID
    {
        [XmlAttribute(AttributeName = "type", Namespace = "urn:com.workday/bsvc", Form = XmlSchemaForm.Qualified)]
        public required string Type { get; set; }

        [XmlText]
        public string? Text { get; set; }

        public override string ToString() => $"{Type}: {Text}";
    }

    public abstract class IDList
    {
        [XmlElement(ElementName = "ID", Namespace = "urn:com.workday/bsvc")]
        public List<ID> ID { get; set; } = [];

        public override string ToString() => string.Join(", ", ID.Select(i => i.ToString()));
    }
}


