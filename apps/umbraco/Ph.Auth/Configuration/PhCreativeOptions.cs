namespace Ph.Auth.Configuration
{
    /// <summary>
    /// Strongly-typed bindings for the <c>PhCreative</c> root section that affect authentication.
    /// </summary>
    internal sealed class PhCreativeAuthOptions
    {
        public const string SectionKey = "PhCreative";

        /// <summary>
        /// Email domain suffixes treated as internal Ph.Creative / Happydance staff. Used by the
        /// PhCreative back-office provider to gate sign-in and by the password-reset notification
        /// to suppress the default reset email.
        /// </summary>
        public string[] SsoEmailDomains { get; set; } = ["@ph-creative.com", "@happydance.love"];

        /// <summary>
        /// Claim type that carries Umbraco user group aliases for staff (Entra ID app roles).
        /// </summary>
        public string RolesClaimType { get; set; } = "Assigned Roles";

        /// <summary>
        /// Claim type that carries the display name for staff users.
        /// </summary>
        public string DisplayNameClaimType { get; set; } = "Display Name";
    }
}
