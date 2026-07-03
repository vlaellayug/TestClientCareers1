using Umbraco.Cms.Web.BackOffice.Security;

namespace Ph.Auth.Configuration
{
    /// <summary>
    /// Bindable options shared by every SSO provider section (back office or member).
    /// Extends the back-office options class to inherit ButtonColor / ButtonLook / Icon /
    /// DenyLocalLogin shape; the same values are projected onto the member-side options class
    /// at registration time so a single config section drives both audiences.
    /// </summary>
    internal sealed class SsoProviderOptions : BackOfficeExternalLoginProviderOptions
    {
        /// <summary>Label rendered on the login button.</summary>
        public string DisplayName { get; set; } = "SSO";

        /// <summary>Culture assigned to auto-linked accounts on first sign-in.</summary>
        public string DefaultCulture { get; set; } = "en-US";

        /// <summary>Back-office user group aliases assigned to auto-linked users.</summary>
        public string[] DefaultUserGroups { get; set; } = ["editor"];

        /// <summary>Member group names assigned to auto-linked members.</summary>
        public string[] DefaultMemberGroups { get; set; } = [];

        /// <summary>
        /// If non-empty, sign-in is rejected unless the principal's email ends with one of these
        /// suffixes. Suffixes should include the leading '@' (e.g. "@example.com").
        /// </summary>
        public string[] AllowedEmailDomains { get; set; } = [];

        /// <summary>Whether to auto-create a local account on first external sign-in.</summary>
        public bool AutoLinkExternalAccount { get; set; } = true;

        /// <summary>Whether an already-signed-in user/member can manually link an external account.</summary>
        public bool? AllowManualLinking { get; set; }
    }
}
