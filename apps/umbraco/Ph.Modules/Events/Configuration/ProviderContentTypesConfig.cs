namespace Ph.Modules.Events.Configuration
{
    /// <summary>
    /// Defines the content types associated with an events provider.
    /// These content types will be hidden when this provider is NOT active.
    /// </summary>
    public sealed class ProviderContentTypesConfig
    {
        /// <summary>
        /// Gets or sets the document type aliases to hide from the content tree
        /// when this provider is NOT active.
        /// </summary>
        /// <example>["beameryEventListingPage"]</example>
        public string[] TreeAliases { get; set; } = [];

        /// <summary>
        /// Gets or sets the block content type aliases to hide from block pickers
        /// when this provider is NOT active.
        /// </summary>
        /// <example>["blockBeameryEvents"]</example>
        public string[] BlockAliases { get; set; } = [];
    }
}
