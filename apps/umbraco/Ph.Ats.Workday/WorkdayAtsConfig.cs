using Ph.BasePackage.Helpers;
using Ph.Rest;

namespace Ph.Ats.Workday
{
    /// <summary>
    /// Workday ATS Configuration
    /// </summary>
    public sealed class WorkdayAtsConfig : IRestConfig
    {
        public const string ConfigSectionName = "Workday";

        /// <summary>
        /// The name for logging etc.
        /// </summary>
        public string ServiceName => "Workday";

        /// <summary>
        /// The API base URL
        /// </summary>
        public Uri ApiBaseUri { get; set; } = UriHelper.EmptyUri;

        /// <summary>
        /// Gets the job report (RaaS) endpoint URL
        /// </summary>
        public string JobReportUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets the endpoint to call regardless of how set
        /// </summary>
        public string GetEndpointUrl()
        {
            if (Uri.TryCreate(JobReportUrl, UriKind.Absolute, out var uri))
            {
                return uri.ToString();
            }
            else
            {
                throw new InvalidOperationException("You need to configure the report URL in the Workday section of appSettings.json");
            }
        }

        /// <summary>
        /// Gets the report username
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets the report password
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Basic Auth by default, set to true to use oAuth flow
        /// Basic Auth requires Username and Password to be set
        /// OAuth requires ClientId, ClientSecret and RefreshToken to be set
        /// </summary>
        public bool IsOAuth { get; set; } = false;

        /// <summary>
        /// Gets the report clientId (oAuth flow)
        /// </summary>
        public string ClientId { get; set; } = string.Empty;

        /// <summary>
        /// Gets the report client Secret (oAuth flow)
        /// </summary>
        public string ClientSecret { get; set; } = string.Empty;

        /// <summary>
        /// Gets the report client refresh token (oAuth flow)
        /// </summary>
        public string RefreshToken { get; set; } = string.Empty;

        /// <summary>
        /// Gets the timeout (in minutes) for HTTP client requests to Workday
        /// </summary>
        public int TimeoutMinutes { get; set; } = 5;

        /// <summary>
        /// Gets the relative path to the test XML response file, used when UseTestXml is true to simulate a response without making an actual HTTP call
        /// </summary>
        public string TestXmlResponsePath { get; set; } = "Workday/response.xml";

        /// <summary>
        /// Gets whether to use the Text XML read from a file path to simulate a response
        /// </summary>
        public bool UseTestXml { get; set; } = false;

        /// <summary>
        /// Determines the authentication mode to use based on the current configuration.
        /// </summary>
        /// <remarks>Returns <see cref="WorkdayAuthenticationMode.OAuth"/> if OAuth is enabled or a client
        /// ID is specified; otherwise, returns <see cref="WorkdayAuthenticationMode.Basic"/>.</remarks>
        /// <returns>A value of the <see cref="WorkdayAuthenticationMode"/> enumeration indicating whether OAuth or Basic
        /// authentication should be used.</returns>
        public WorkdayAuthenticationMode GetAuthenticationMode()
        {
            if (this.IsOAuth || !string.IsNullOrWhiteSpace(this.ClientId))
            {
                return WorkdayAuthenticationMode.OAuth;
            }

            return WorkdayAuthenticationMode.Basic;
        }

        /// <summary>
        /// Determines the appropriate Workday report client mode based on configuration settings and caller preference.
        /// This method prioritizes test XML usage, then authentication mode, and finally the preferred data format when using OAuth.
        /// </summary>
        /// <param name="preference">
        /// The caller's preference for the report client mode, specifically for choosing between JSON or XML
        /// when OAuth authentication is in use. Defaults to <see cref="WorkdayReportClientPreference.PreferXml"/>.
        /// </param>
        /// <returns>
        /// A <see cref="WorkdayReportClientMode"/> value indicating how Workday reports should be fetched and parsed.
        /// </returns>
        public WorkdayReportClientMode GetReportClientMode(WorkdayReportClientPreference preference = WorkdayReportClientPreference.PreferXml)
        {
            // If 'UseTestXml' is enabled, bypass actual HTTP calls and use a local XML file.
            // This is typically for development, testing, or debugging purposes to avoid external dependencies.
            if (this.UseTestXml)
            {
                return WorkdayReportClientMode.XmlFile;
            }

            // If the configured authentication mode is Basic, use the client mode designed for Basic Auth with XML.
            // Workday integrations often use Basic Auth for older or simpler XML-based report services.
            if (this.GetAuthenticationMode() == WorkdayAuthenticationMode.Basic)
            {
                return WorkdayReportClientMode.XmlHttpBasic;
            }

            // For all other cases (implicitly OAuth authentication), determine the client mode based on the
            // caller's preference for data format (JSON or XML). OAuth-based integrations often support both.
            // This allows for flexibility in consuming modern Workday APIs.
            return preference == WorkdayReportClientPreference.PreferJsonWhenOAuth
                ? WorkdayReportClientMode.JsonHttpOAuth // Prefer JSON when OAuth is active and requested.
                : WorkdayReportClientMode.XmlHttpOAuth; // Otherwise, default to XML with OAuth.
        }

        /// <summary>
        /// Determines if basic authentication credentials (username and password) are configured and valid for use.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if both the <see cref="Username"/> and <see cref="Password"/>
        /// properties are provided and are not null, empty, or whitespace; otherwise, <see langword="false"/>.
        /// </returns>
        public bool HasBasicCredentials() => !string.IsNullOrWhiteSpace(this.Username) && !string.IsNullOrWhiteSpace(this.Password);
        
        /// <summary>
        /// Determines if OAuth authentication credentials (ClientId, ClientSecret, and RefreshToken) are configured and valid for use.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if the <see cref="ClientId"/>, <see cref="ClientSecret"/>, and <see cref="RefreshToken"/>
        /// properties are provided and are not null, empty, or whitespace; otherwise, <see langword="false"/>.
        /// </returns>
        public bool HasOAuthCredentials() => !string.IsNullOrWhiteSpace(this.ClientId) && !string.IsNullOrWhiteSpace(this.ClientSecret) && !string.IsNullOrWhiteSpace(this.RefreshToken);

        /// <summary>
        /// Returns a display string describing the current authentication mode and associated identifier.
        /// </summary>
        /// <returns>A string indicating the authentication mode and the relevant identifier. Returns a string in the format
        /// "Basic (Username)" if using basic authentication, or "OAuth (ClientId)" if using OAuth authentication.</returns>
        public string GetAuthenticationDisplay()
        {
            return this.GetAuthenticationMode() == WorkdayAuthenticationMode.Basic
                ? $"Basic ({this.Username})"
                : $"OAuth ({this.ClientId})";
        }

        /// <summary>
        /// Retrieves the primary identifier configured for Workday authentication.
        /// This method provides the appropriate credential identifier based on the
        /// currently selected authentication mode, ensuring the correct value is used
        /// for the specific authentication flow (e.g., Basic vs. OAuth).
        /// </summary>
        /// <returns>
        /// A <see cref="string"/> representing either the username (when <see cref="WorkdayAuthenticationMode.Basic"/> is used)
        /// or the client ID (for other authentication modes like OAuth Client Credentials).
        /// </returns>
        public string GetConfiguredIdentity()
        {
            // When Workday authentication is configured for Basic mode, the username is the primary identifier
            // required for constructing the Authorization header.
            // For other authentication modes (e.g., OAuth 2.0 Client Credentials flow), the ClientId
            // serves as the primary identifier to request an access token.
            return this.GetAuthenticationMode() == WorkdayAuthenticationMode.Basic
                ? this.Username // Return the username as the identifier for Basic authentication.
                : this.ClientId; // Return the client ID as the identifier for non-Basic authentication modes.
        }

        public void ValidateFor(WorkdayReportClientMode mode)
        {
            if (string.IsNullOrWhiteSpace(this.JobReportUrl))
            {
                throw new InvalidOperationException("The Workday Job Report URL cannot be empty - please check Workday section of appSettings.json");
            }

            switch (mode)
            {
                case WorkdayReportClientMode.XmlFile:
                    if (string.IsNullOrWhiteSpace(this.TestXmlResponsePath))
                    {
                        throw new InvalidOperationException("The ATS TestXmlResponsePath cannot be empty - check Workday in appSettings.json");
                    }
                    break;

                case WorkdayReportClientMode.XmlHttpBasic:
                    if (!this.HasBasicCredentials())
                    {
                        throw new InvalidOperationException("The ATS Username and Password cannot be empty - check Workday section of appSettings.json");
                    }
                    break;

                case WorkdayReportClientMode.XmlHttpOAuth:
                case WorkdayReportClientMode.JsonHttpOAuth:
                    if (!this.HasOAuthCredentials())
                    {
                        throw new InvalidOperationException("The ATS ClientId, ClientSecret and RefreshToken cannot be empty - check Workday in appSettings.json");
                    }
                    break;

                default:
                    throw new InvalidOperationException($"Unsupported Workday report mode {mode}");
            }
        }
    }
}
