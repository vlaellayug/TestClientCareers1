namespace Ph.Ats.Workday
{
    /// <summary>
    /// Represents the mode to use when connecting to Workday for report retrieval. 
    /// The default is XmlFile, which retrieves the report as an XML file from local storage (for testing etc.).
    /// The other modes use HTTP to retrieve the report, with different authentication methods and response formats.
    /// </summary>
    public enum WorkdayReportClientMode
    {
        /// <summary>
        /// Local XML file retrieval mode. This is the default mode and is typically used for testing and development purposes. In this mode, the client retrieves the report as an XML file from local storage, rather than connecting to Workday over HTTP. This allows for easier testing and debugging without needing to connect to a live Workday instance.
        /// </summary>
        XmlFile = 0,

        /// <summary>
        /// HTTP retrieval mode using Basic authentication. In this mode, the client connects to Workday over HTTP and uses Basic authentication to retrieve the report in XML format.
        /// </summary>
        XmlHttpBasic = 1,

        /// <summary>
        /// HTTP retrieval mode using OAuth authentication. In this mode, the client connects to Workday over HTTP and uses OAuth authentication to retrieve the report in XML format.
        /// </summary>
        XmlHttpOAuth = 2,

        /// <summary>
        /// HTTP retrieval mode using JSON content with OAuth authentication.
        /// </summary>
        JsonHttpOAuth = 3
    }
}
