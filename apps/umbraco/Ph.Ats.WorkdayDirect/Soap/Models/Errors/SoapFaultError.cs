namespace Ph.Ats.WorkdayDirect.Soap.Models.Errors
{
    // NOTE: Generated code may require at least .NET Framework 4.5 or .NET Core/Standard 2.0.
    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "http://schemas.xmlsoap.org/soap/envelope/", IsNullable = false)]
    public partial class Envelope
    {

        private EnvelopeBody? bodyField;

        /// <remarks/>
        public EnvelopeBody Body
        {
            get
            {
                return this.bodyField ?? new();
            }
            set
            {
                this.bodyField = value;
            }
        }
    }

    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
    public partial class EnvelopeBody
    {

        private EnvelopeBodyFault? faultField;

        /// <remarks/>
        public EnvelopeBodyFault Fault
        {
            get
            {
                return this.faultField ?? new();
            }
            set
            {
                this.faultField = value;
            }
        }
    }

    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
    public partial class EnvelopeBodyFault
    {
        private string? faultcodeField;
        private string? faultstringField;
        private Detail? detailField;

        /// <remarks/>
        // This attribute maps the 'FaultCode' property to the <faultcode> XML element.
        [System.Xml.Serialization.XmlElementAttribute("faultcode", Namespace = "")]
        public string FaultCode
        {
            get
            {
                return this.faultcodeField ?? string.Empty;
            }
            set
            {
                this.faultcodeField = value;
            }
        }

        /// <remarks/>
        // This attribute maps the 'FaultString' property to the <faultstring> XML element.
        [System.Xml.Serialization.XmlElementAttribute("faultstring", Namespace = "")]
        public string FaultString
        {
            get
            {
                return this.faultstringField ?? string.Empty;
            }
            set
            {
                this.faultstringField = value;
            }
        }

        /// <remarks/>
        // This attribute maps the 'Detail' property to the <detail> XML element.
        [System.Xml.Serialization.XmlElementAttribute("detail", Namespace = "")]
        public Detail? Detail
        {
            get
            {
                return this.detailField;
            }
            set
            {
                this.detailField = value;
            }
        }
    }

    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true)]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "", IsNullable = false)]
    public partial class Detail
    {

        private Validation_Fault? validation_FaultField;

        /// <remarks/>
        [System.Xml.Serialization.XmlElementAttribute(Namespace = "urn:com.workday/bsvc")]
        public Validation_Fault Validation_Fault
        {
            get
            {
                return this.validation_FaultField ?? new();
            }
            set
            {
                this.validation_FaultField = value;
            }
        }
    }

    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "urn:com.workday/bsvc")]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "urn:com.workday/bsvc", IsNullable = false)]
    public partial class Validation_Fault
    {

        private Validation_FaultValidation_Error[]? validation_ErrorField;

        /// <remarks/>
        [System.Xml.Serialization.XmlElementAttribute("Validation_Error", Namespace = "urn:com.workday/bsvc")]
        public Validation_FaultValidation_Error[] Validation_Error
        {
            get
            {
                return this.validation_ErrorField ?? [];
            }
            set
            {
                this.validation_ErrorField = value;
            }
        }
    }

    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "urn:com.workday/bsvc")]
    public partial class Validation_FaultValidation_Error
    {

        private string? messageField;

        private string? detail_MessageField;

        private string? xpathField;

        /// <remarks/>
        public string Message
        {
            get
            {
                return this.messageField ?? string.Empty;
            }
            set
            {
                this.messageField = value;
            }
        }

        /// <remarks/>
        public string Detail_Message
        {
            get
            {
                return this.detail_MessageField ?? string.Empty;
            }
            set
            {
                this.detail_MessageField = value;
            }
        }

        /// <remarks/>
        public string Xpath
        {
            get
            {
                return this.xpathField ?? string.Empty;
            }
            set
            {
                this.xpathField = value;
            }
        }
    }
}
