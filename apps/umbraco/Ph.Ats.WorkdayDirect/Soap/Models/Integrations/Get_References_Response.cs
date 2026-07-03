using System.Xml.Serialization;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;

namespace Ph.Ats.WorkdayDirect.Soap.Models.Integrations.GetReferencesResponse
{
    [XmlRoot(ElementName = "Request_Criteria", Namespace = "urn:com.workday/bsvc")]
    public class Request_Criteria
    {
        [XmlElement(ElementName = "Reference_ID_Type", Namespace = "urn:com.workday/bsvc")]
        public required string Reference_ID_Type { get; set; }

        [XmlElement(ElementName = "Include_Defaulted_Values_Only", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Defaulted_Values_Only { get; set; }
    }

    [XmlRoot(ElementName = "Response_Filter", Namespace = "urn:com.workday/bsvc")]
    public class Response_Filter : Response_Filter_Base
    {
    }

    [XmlRoot(ElementName = "Response_Results", Namespace = "urn:com.workday/bsvc")]
    public class Response_Results : Response_Results_Base
    {
    }

    [XmlRoot(ElementName = "Reference_ID_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Reference_ID_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Reference_ID_Data", Namespace = "urn:com.workday/bsvc")]
    public class Reference_ID_Data
    {
        [XmlElement(ElementName = "ID", Namespace = "urn:com.workday/bsvc")]
        public required string ID { get; set; }
        [XmlElement(ElementName = "Reference_ID_Type", Namespace = "urn:com.workday/bsvc")]
        public required string Reference_ID_Type { get; set; }
        [XmlElement(ElementName = "Referenced_Object_Descriptor", Namespace = "urn:com.workday/bsvc")]
        public string? Referenced_Object_Descriptor { get; set; }
    }

    [XmlRoot(ElementName = "Reference_ID", Namespace = "urn:com.workday/bsvc")]
    public class Reference_ID
    {
        [XmlElement(ElementName = "Reference_ID_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Reference_ID_Reference Reference_ID_Reference { get; set; }
        [XmlElement(ElementName = "Reference_ID_Data", Namespace = "urn:com.workday/bsvc")]
        public required Reference_ID_Data Reference_ID_Data { get; set; }
        [XmlAttribute(AttributeName = "Descriptor", Namespace = "urn:com.workday/bsvc")]
        public string? Descriptor { get; set; }
    }

    [XmlRoot(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
    public class Response_Data
    {
        [XmlElement(ElementName = "Reference_ID", Namespace = "urn:com.workday/bsvc")]
        public List<Reference_ID> Reference_ID { get; set; } = [];
    }

    [XmlRoot(ElementName = "Get_References_Response", Namespace = "urn:com.workday/bsvc")]
    public class Get_References_Response
    {
        [XmlElement(ElementName = "Request_Criteria", Namespace = "urn:com.workday/bsvc")]
        public required Request_Criteria Request_Criteria { get; set; }
        [XmlElement(ElementName = "Response_Filter", Namespace = "urn:com.workday/bsvc")]
        public required Response_Filter Response_Filter { get; set; }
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
        [XmlElement(ElementName = "Get_References_Response", Namespace = "urn:com.workday/bsvc")]
        public required Get_References_Response Get_References_Response { get; set; }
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
