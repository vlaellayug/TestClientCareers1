namespace Ph.Ats.SuccessFactors.Config
{
    /// <summary>
    /// Represents the authentication type used for SAP SuccessFactors API
    /// </summary>
    /// <remarks>
    /// https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/authentication?locale=en-US
    /// </remarks>
    public enum SapAuthType
    {
        /// <summary>
        /// The auth type has not been set
        /// </summary>
        NotSet,

        /// <summary>
        /// API Key authentication (only for sandbox environments)
        /// </summary>
        ApiKey,

        /// <summary>
        /// Basic Authentication - this is now deprecated by SAP
        /// </summary>
        BasicAuth,

        /// <summary>
        /// Oauth2 authentication
        /// </summary>
        OAuth,

        /// <summary>
        /// OpenID Connect authentication
        /// </summary>
        OIDC
    }
}