namespace Ph.Ats.WorkdayDirect.Soap.Models.Recruiting
{
    // NOTE: Generated code may require at least .NET Framework 4.5 or .NET Core/Standard 2.0.

    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "urn:com.workday/bsvc")]
    // The XmlRoot attribute ensures the root element name remains "Server_Timestamp".
    [System.Xml.Serialization.XmlRootAttribute("Server_Timestamp", Namespace = "urn:com.workday/bsvc", IsNullable = false)]
    public partial class ServerTimestamp // Class renamed for better style
    {
        private System.DateTime serverTimestampDataField;
        private string versionField = string.Empty; // Initialized to satisfy 'required'

        /// <remarks/>
        // Maps the C# property to the <Server_Timestamp_Data> XML element.
        [System.Xml.Serialization.XmlElementAttribute("Server_Timestamp_Data")]
        public System.DateTime ServerTimestampData
        {
            get
            {
                return this.serverTimestampDataField;
            }
            set
            {
                this.serverTimestampDataField = value;
            }
        }

        /// <remarks/>
        // Maps the C# property to the "version" XML attribute.
        [System.Xml.Serialization.XmlAttributeAttribute("version", Form = System.Xml.Schema.XmlSchemaForm.Qualified)]
        public required string Version
        {
            get
            {
                return this.versionField;
            }
            set
            {
                this.versionField = value;
            }
        }
    }
}
