using System.Xml.Serialization;

namespace Ph.Ats.WorkdayDirect.Soap.Models.Common
{
    public abstract class Response_Filter_Base
    {
        [XmlElement(ElementName = "Page", Namespace = "urn:com.workday/bsvc")]
        public int Page { get; set; }

        [XmlElement(ElementName = "Count", Namespace = "urn:com.workday/bsvc")]
        public int Count { get; set; }

        public override string ToString() => $"Page: {Page}, Count: {Count}";
    }

    public class Response_Results_Base
    {
        [XmlElement(ElementName = "Total_Results", Namespace = "urn:com.workday/bsvc")]
        public int Total_Results { get; set; }

        [XmlElement(ElementName = "Total_Pages", Namespace = "urn:com.workday/bsvc")]
        public int Total_Pages { get; set; }

        [XmlElement(ElementName = "Page_Results", Namespace = "urn:com.workday/bsvc")]
        public int Page_Results { get; set; }

        [XmlElement(ElementName = "Page", Namespace = "urn:com.workday/bsvc")]
        public int Page { get; set; }

        public override string ToString() => $"Total Results: {Total_Results}, Total Pages: {Total_Pages}, Page Results: {Page_Results}, Page: {Page}";
    }
}
