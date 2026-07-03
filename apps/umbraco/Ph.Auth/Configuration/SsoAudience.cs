namespace Ph.Auth.Configuration
{
    /// <summary>
    /// Who the SSO is targeted at
    /// </summary>
    internal enum SsoAudience
    {
        /// <summary>
        /// Backoffice Umbraco users
        /// </summary>
        BackOffice,

        /// <summary>
        /// Front-end website members
        /// </summary>
        Member
    }
}
