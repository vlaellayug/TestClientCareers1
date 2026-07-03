using System.Xml.Serialization;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;

namespace Ph.Ats.WorkdayDirect.Soap.Models.HR.GetLocationsResponse
{
    [XmlRoot(ElementName = "Response_Group", Namespace = "urn:com.workday/bsvc")]
    public class Response_Group
    {
        [XmlElement(ElementName = "Include_Reference", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Reference { get; set; }
        [XmlElement(ElementName = "Include_Location_Data", Namespace = "urn:com.workday/bsvc")]
        public bool Include_Location_Data { get; set; }
    }

    [XmlRoot(ElementName = "Response_Results", Namespace = "urn:com.workday/bsvc")]
    public class Response_Results : Response_Results_Base
    {
    }

    [XmlRoot(ElementName = "Location_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Location_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Location_Usage_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Location_Usage_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Location_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Location_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Time_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Time_Profile_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Locale_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Locale_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Time_Zone_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Time_Zone_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Default_Currency_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Default_Currency_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Country_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Country_Reference : IDList
    {
        [XmlAttribute(AttributeName = "Descriptor", Namespace = "urn:com.workday/bsvc")]
        public string? Descriptor { get; set; }
    }

    [XmlRoot(ElementName = "Address_Line_Data", Namespace = "urn:com.workday/bsvc")]
    public class Address_Line_Data
    {
        [XmlAttribute(AttributeName = "Type", Namespace = "urn:com.workday/bsvc")]
        public required string Type { get; set; }

        [XmlAttribute(AttributeName = "Descriptor", Namespace = "urn:com.workday/bsvc")]
        public string? Descriptor { get; set; }

        [XmlText]
        public string? Text { get; set; }
    }

    [XmlRoot(ElementName = "Country_Region_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Country_Region_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Type_Data", Namespace = "urn:com.workday/bsvc")]
    public class Type_Data
    {
        [XmlElement(ElementName = "Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Type_Reference? Type_Reference { get; set; }
        [XmlAttribute(AttributeName = "Primary", Namespace = "urn:com.workday/bsvc")]
        public string? Primary { get; set; }
    }

    [XmlRoot(ElementName = "Use_For_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Use_For_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Use_For_Tenanted_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Use_For_Tenanted_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Usage_Data", Namespace = "urn:com.workday/bsvc")]
    public class Usage_Data
    {
        [XmlElement(ElementName = "Type_Data", Namespace = "urn:com.workday/bsvc")]
        public Type_Data? Type_Data { get; set; }
        [XmlElement(ElementName = "Use_For_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Use_For_Reference>? Use_For_Reference { get; set; }
        [XmlElement(ElementName = "Use_For_Tenanted_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Use_For_Tenanted_Reference>? Use_For_Tenanted_Reference { get; set; }
        [XmlAttribute(AttributeName = "Public", Namespace = "urn:com.workday/bsvc")]
        public bool Public { get; set; }
    }

    [XmlRoot(ElementName = "Address_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Address_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Address_Data", Namespace = "urn:com.workday/bsvc")]
    public class Address_Data
    {
        [XmlElement(ElementName = "Country_Reference", Namespace = "urn:com.workday/bsvc")]
        public Country_Reference? Country_Reference { get; set; }

        [XmlElement(ElementName = "Last_Modified", Namespace = "urn:com.workday/bsvc")]
        public DateTime? Last_Modified { get; set; }

        [XmlElement(ElementName = "Address_Line_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Address_Line_Data>? Address_Line_Data { get; set; }

        [XmlElement(ElementName = "Municipality", Namespace = "urn:com.workday/bsvc")]
        public string? Municipality { get; set; }

        [XmlElement(ElementName = "Country_Region_Reference", Namespace = "urn:com.workday/bsvc")]
        public Country_Region_Reference? Country_Region_Reference { get; set; }

        [XmlElement(ElementName = "Country_Region_Descriptor", Namespace = "urn:com.workday/bsvc")]
        public string? Country_Region_Descriptor { get; set; }

        [XmlElement(ElementName = "Postal_Code", Namespace = "urn:com.workday/bsvc")]
        public string? Postal_Code { get; set; }

        [XmlElement(ElementName = "Usage_Data", Namespace = "urn:com.workday/bsvc")]
        public Usage_Data? Usage_Data { get; set; }

        [XmlElement(ElementName = "Number_of_Days", Namespace = "urn:com.workday/bsvc")]
        public int Number_of_Days { get; set; }

        [XmlElement(ElementName = "Address_Reference", Namespace = "urn:com.workday/bsvc")]
        public Address_Reference? Address_Reference { get; set; }

        [XmlElement(ElementName = "Address_ID", Namespace = "urn:com.workday/bsvc")]
        public string? Address_ID { get; set; }

        [XmlAttribute(AttributeName = "Address_Format_Type", Namespace = "urn:com.workday/bsvc")]
        public string? Address_Format_Type { get; set; }

        [XmlAttribute(AttributeName = "Formatted_Address", Namespace = "urn:com.workday/bsvc")]
        public string? Formatted_Address { get; set; }

        [XmlAttribute(AttributeName = "Defaulted_Business_Site_Address", Namespace = "urn:com.workday/bsvc")]
        public string? Defaulted_Business_Site_Address { get; set; }

        [XmlElement(ElementName = "Submunicipality_Data", Namespace = "urn:com.workday/bsvc")]
        public Submunicipality_Data? Submunicipality_Data { get; set; }

        [XmlElement(ElementName = "Municipality_Local", Namespace = "urn:com.workday/bsvc")]
        public string? Municipality_Local { get; set; }
    }

    [XmlRoot(ElementName = "Phone_Device_Type_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Phone_Device_Type_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Phone_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Phone_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Phone_Data", Namespace = "urn:com.workday/bsvc")]
    public class Phone_Data
    {
        [XmlElement(ElementName = "Country_ISO_Code", Namespace = "urn:com.workday/bsvc")]
        public string? Country_ISO_Code { get; set; }
        [XmlElement(ElementName = "International_Phone_Code", Namespace = "urn:com.workday/bsvc")]
        public string? International_Phone_Code { get; set; }
        [XmlElement(ElementName = "Phone_Number", Namespace = "urn:com.workday/bsvc")]
        public string? Phone_Number { get; set; }
        [XmlElement(ElementName = "Phone_Device_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public Phone_Device_Type_Reference? Phone_Device_Type_Reference { get; set; }
        [XmlElement(ElementName = "Usage_Data", Namespace = "urn:com.workday/bsvc")]
        public Usage_Data? Usage_Data { get; set; }
        [XmlElement(ElementName = "Phone_Reference", Namespace = "urn:com.workday/bsvc")]
        public Phone_Reference? Phone_Reference { get; set; }
        [XmlElement(ElementName = "ID", Namespace = "urn:com.workday/bsvc")]
        public string? ID { get; set; }
        [XmlAttribute(AttributeName = "Area_Code", Namespace = "urn:com.workday/bsvc")]
        public string? Area_Code { get; set; }
        [XmlAttribute(AttributeName = "Phone_Number_Without_Area_Code", Namespace = "urn:com.workday/bsvc")]
        public string? Phone_Number_Without_Area_Code { get; set; }
        [XmlAttribute(AttributeName = "E164_Formatted_Phone", Namespace = "urn:com.workday/bsvc")]
        public string? E164_Formatted_Phone { get; set; }
        [XmlAttribute(AttributeName = "Workday_Traditional_Formatted_Phone", Namespace = "urn:com.workday/bsvc")]
        public string? Workday_Traditional_Formatted_Phone { get; set; }
        [XmlAttribute(AttributeName = "National_Formatted_Phone", Namespace = "urn:com.workday/bsvc")]
        public string? National_Formatted_Phone { get; set; }
        [XmlAttribute(AttributeName = "International_Formatted_Phone", Namespace = "urn:com.workday/bsvc")]
        public string? International_Formatted_Phone { get; set; }
        [XmlAttribute(AttributeName = "Tenant_Formatted_Phone", Namespace = "urn:com.workday/bsvc")]
        public string? Tenant_Formatted_Phone { get; set; }
    }

    [XmlRoot(ElementName = "Email_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Email_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Email_Address_Data", Namespace = "urn:com.workday/bsvc")]
    public class Email_Address_Data
    {
        [XmlElement(ElementName = "Email_Address", Namespace = "urn:com.workday/bsvc")]
        public string? Email_Address { get; set; }
        [XmlElement(ElementName = "Usage_Data", Namespace = "urn:com.workday/bsvc")]
        public Usage_Data? Usage_Data { get; set; }
        [XmlElement(ElementName = "Email_Reference", Namespace = "urn:com.workday/bsvc")]
        public Email_Reference? Email_Reference { get; set; }
        [XmlElement(ElementName = "ID", Namespace = "urn:com.workday/bsvc")]
        public string? ID { get; set; }
    }

    [XmlRoot(ElementName = "Contact_Data", Namespace = "urn:com.workday/bsvc")]
    public class Contact_Data
    {
        [XmlElement(ElementName = "Address_Data", Namespace = "urn:com.workday/bsvc")]
        public Address_Data? Address_Data { get; set; }
        [XmlElement(ElementName = "Phone_Data", Namespace = "urn:com.workday/bsvc")]
        public List<Phone_Data>? Phone_Data { get; set; }
        [XmlElement(ElementName = "Email_Address_Data", Namespace = "urn:com.workday/bsvc")]
        public Email_Address_Data? Email_Address_Data { get; set; }
    }

    [XmlRoot(ElementName = "Integration_ID_Data", Namespace = "urn:com.workday/bsvc")]
    public class Integration_ID_Data : IDList
    {
    }

    [XmlRoot(ElementName = "Location_Hierarchy_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Location_Hierarchy_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Location_Data", Namespace = "urn:com.workday/bsvc")]
    public class Location_Data
    {
        [XmlElement(ElementName = "Location_ID", Namespace = "urn:com.workday/bsvc")]
        public string? Location_ID { get; set; }
        [XmlElement(ElementName = "Location_Name", Namespace = "urn:com.workday/bsvc")]
        public string? Location_Name { get; set; }
        [XmlElement(ElementName = "Location_Usage_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Location_Usage_Reference>? Location_Usage_Reference { get; set; }
        [XmlElement(ElementName = "Location_Type_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Location_Type_Reference>? Location_Type_Reference { get; set; }
        [XmlElement(ElementName = "Inactive", Namespace = "urn:com.workday/bsvc")]
        public bool Inactive { get; set; }
        [XmlElement(ElementName = "Latitude", Namespace = "urn:com.workday/bsvc")]
        public double? Latitude { get; set; }
        [XmlElement(ElementName = "Longitude", Namespace = "urn:com.workday/bsvc")]
        public double? Longitude { get; set; }
        [XmlElement(ElementName = "Altitude", Namespace = "urn:com.workday/bsvc")]
        public double? Altitude { get; set; }
        [XmlElement(ElementName = "Time_Profile_Reference", Namespace = "urn:com.workday/bsvc")]
        public Time_Profile_Reference? Time_Profile_Reference { get; set; }
        [XmlElement(ElementName = "Locale_Reference", Namespace = "urn:com.workday/bsvc")]
        public Locale_Reference? Locale_Reference { get; set; }
        [XmlElement(ElementName = "Time_Zone_Reference", Namespace = "urn:com.workday/bsvc")]
        public Time_Zone_Reference? Time_Zone_Reference { get; set; }
        [XmlElement(ElementName = "Default_Currency_Reference", Namespace = "urn:com.workday/bsvc")]
        public Default_Currency_Reference? Default_Currency_Reference { get; set; }
        [XmlElement(ElementName = "Contact_Data", Namespace = "urn:com.workday/bsvc")]
        public Contact_Data? Contact_Data { get; set; }
        [XmlElement(ElementName = "Integration_ID_Data", Namespace = "urn:com.workday/bsvc")]
        public Integration_ID_Data? Integration_ID_Data { get; set; }
        [XmlElement(ElementName = "Location_Hierarchy_Reference", Namespace = "urn:com.workday/bsvc")]
        public List<Location_Hierarchy_Reference>? Location_Hierarchy_Reference { get; set; }
        [XmlElement(ElementName = "Display_Language_Reference", Namespace = "urn:com.workday/bsvc")]
        public Display_Language_Reference? Display_Language_Reference { get; set; }
        [XmlElement(ElementName = "Trade_Name", Namespace = "urn:com.workday/bsvc")]
        public string? Trade_Name { get; set; }
        [XmlElement(ElementName = "Worksite_ID_Code", Namespace = "urn:com.workday/bsvc")]
        public string? Worksite_ID_Code { get; set; }
        [XmlElement(ElementName = "Local_Minimum_Wage_Authority_Reference", Namespace = "urn:com.workday/bsvc")]
        public Local_Minimum_Wage_Authority_Reference? Local_Minimum_Wage_Authority_Reference { get; set; }
        [XmlElement(ElementName = "Superior_Location_Reference", Namespace = "urn:com.workday/bsvc")]
        public Superior_Location_Reference? Superior_Location_Reference { get; set; }
    }

    [XmlRoot(ElementName = "Location", Namespace = "urn:com.workday/bsvc")]
    public class Location
    {
        [XmlElement(ElementName = "Location_Reference", Namespace = "urn:com.workday/bsvc")]
        public required Location_Reference Location_Reference { get; set; }
        [XmlElement(ElementName = "Location_Data", Namespace = "urn:com.workday/bsvc")]
        public Location_Data? Location_Data { get; set; }
    }

    [XmlRoot(ElementName = "Display_Language_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Display_Language_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Submunicipality_Data", Namespace = "urn:com.workday/bsvc")]
    public class Submunicipality_Data
    {
        [XmlAttribute(AttributeName = "Type", Namespace = "urn:com.workday/bsvc")]
        public string? Type { get; set; }
        [XmlAttribute(AttributeName = "Address_Component_Name", Namespace = "urn:com.workday/bsvc")]
        public string? Address_Component_Name { get; set; }
        [XmlText]
        public string? Text { get; set; }
    }

    [XmlRoot(ElementName = "Local_Minimum_Wage_Authority_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Local_Minimum_Wage_Authority_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Superior_Location_Reference", Namespace = "urn:com.workday/bsvc")]
    public class Superior_Location_Reference : IDList
    {
    }

    [XmlRoot(ElementName = "Response_Data", Namespace = "urn:com.workday/bsvc")]
    public class Response_Data
    {
        [XmlElement(ElementName = "Location", Namespace = "urn:com.workday/bsvc")]
        public List<Location> Location { get; set; } = [];
    }

    [XmlRoot(ElementName = "Get_Locations_Response", Namespace = "urn:com.workday/bsvc")]
    public class Get_Locations_Response
    {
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
        [XmlElement(ElementName = "Get_Locations_Response", Namespace = "urn:com.workday/bsvc")]
        public required Get_Locations_Response Get_Locations_Response { get; set; }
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
