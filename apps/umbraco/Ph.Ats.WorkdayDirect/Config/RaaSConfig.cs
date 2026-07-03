namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// RaaS (Report-as-a-Service) configuration. This is used to configure the Workday RaaS endpoints for fetching data, accessed via <see cref="WorkdayEndpoints"/>>
    /// </summary>
    public sealed class RaaSConfig
    {
        /// <summary>
        /// Gets or sets the URI of the Workday RaaS report endpoint. This is the endpoint from which the questionnaire report will be fetched.
        /// </summary>
        public Uri? QuestionnaireReport { get; set; }

        /// <summary>
        /// Gets or sets the request format for the RaaS report. Supported values are "xml" and "json". Default is "xml".
        /// </summary>
        public string Format { get; set; } = "xml";

        /// <summary>
        /// Gets or sets the XML namespace used by the questionnaire RaaS report payload.
        /// When set and different from the model namespace, the XML is normalized before deserialization.
        /// </summary>
        public string? XmlNamespace { get; set; }

        /// <summary>
        /// Gets or sets the URI of the Workday RaaS Job Posting Supplementary report endpoint.
        /// Provides additional job posting fields (brand, job family group, experience level, travel,
        /// pay range, licensing, drug testing, workplace type, time type, etc.) not exposed by SOAP.
        /// </summary>
        public Uri? JobPostingSupplementaryReport { get; set; }

        /// <summary>
        /// Gets or sets the XML namespace used by the Job Posting Supplementary RaaS report payload
        /// (typically <c>urn:com.workday/bsvc</c>). Normalized before deserialization.
        /// </summary>
        public string? JobPostingSupplementaryXmlNamespace { get; set; }
    }
}
