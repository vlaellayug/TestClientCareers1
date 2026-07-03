namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Configuration for hiding fields and content nodes based on user roles
    /// </summary>
    /// <remarks>
    /// This allows administrators to configure which properties and content tree nodes
    /// should be hidden from non-admin users in the Umbraco backoffice.
    /// </remarks>
    public sealed class RoleBasedHidingConfig
    {
        public const string ConfigSectionName = "RoleBasedHiding";

        /// <summary>
        /// User group aliases that are considered "admin" and can see all fields/nodes.
        /// Default: ["admin"] (Umbraco's built-in admin group)
        /// </summary>
        public string[] AdminGroups { get; set; } = [];

        /// <summary>
        /// Property aliases to hide from non-admin users.
        /// Format: "docTypeAlias:propertyAlias" or "*:propertyAlias" for all doc types
        /// </summary>
        /// <example>
        /// ["*:footerSeoTextLabel", "blogPost:internalNotes"]
        /// </example>
        public string[] HiddenProperties { get; set; } = [];

        /// <summary>
        /// Content node IDs to hide from non-admin users in the content tree
        /// </summary>
        public int[] HiddenNodeIds { get; set; } = [];

        /// <summary>
        /// Document type aliases whose nodes should be hidden from non-admin users
        /// </summary>
        public string[] HiddenDocTypeAliases { get; set; } = [];
    }
}
