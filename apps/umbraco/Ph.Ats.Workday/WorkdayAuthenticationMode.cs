namespace Ph.Ats.Workday
{
    /// <summary>
    /// Represents the authentication mode to use when connecting to Workday. The default is Basic, which uses a username and password. OAuth is also supported, which uses an access token for authentication.
    /// </summary>
    public enum WorkdayAuthenticationMode
    {
        /// <summary>
        /// Basic authentication using a username and password. This is the default authentication mode.
        /// </summary>
        Basic = 0,

        /// <summary>
        /// Oauth authentication using an access token..
        /// </summary>
        OAuth = 1
    }
}
