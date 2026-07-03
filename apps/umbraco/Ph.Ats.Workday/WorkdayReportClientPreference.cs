namespace Ph.Ats.Workday
{
    /// <summary>
    /// Configures the client's preference for report retrieval format when using OAuth authentication. 
    /// This is used to determine whether to request the report in XML or JSON format when connecting to Workday with OAuth. 
    /// The default is PreferXml, which requests the report in XML format. If PreferJsonWhenOAuth is selected, the client will request the report in JSON format when using OAuth authentication. 
    /// This allows for more efficient parsing and processing of the report data when using OAuth, while still allowing for XML retrieval when using Basic authentication or other modes.
    /// </summary>
    public enum WorkdayReportClientPreference
    {
        /// <summary>
        /// We prefer XML
        /// </summary>
        PreferXml = 0,

        /// <summary>
        /// We prefer JSON
        /// </summary>
        PreferJsonWhenOAuth = 1
    }
}
