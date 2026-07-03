using Umbraco.Cms.Core.PropertyEditors;

namespace Ph.BasePackage.Converters.EnhancedLinkPicker
{
    /// <summary>
    /// Strongly-typed configuration for the <c>Ph.EnhancedLinkPicker</c> data editor.
    /// The field keys are what the Angular editor view reads from <c>model.config</c>.
    /// </summary>
    public class EnhancedLinkPickerConfiguration
    {
        /// <summary>Gets or sets the configurable fields shown on each link.</summary>
        [ConfigurationField(
            "fields",
            "Fields",
            "~/App_Plugins/Ph.EnhancedLinkPicker/fields.prevalue.html",
            Description = "The configurable fields shown on each link (key, label, type, options, required, default).")]
        public object? Fields { get; set; }

        /// <summary>Gets or sets the minimum number of links.</summary>
        [ConfigurationField("minNumber", "Minimum number of links", "number")]
        public int MinNumber { get; set; }

        /// <summary>Gets or sets the maximum number of links (0 = unlimited, 1 = single link).</summary>
        [ConfigurationField(
            "maxNumber",
            "Maximum number of links",
            "number",
            Description = "0 = unlimited. 1 = single link (returned as a single object).")]
        public int MaxNumber { get; set; }

        /// <summary>Gets or sets the link picker overlay size (small, medium or large).</summary>
        [ConfigurationField("overlaySize", "Overlay size", "textstring", Description = "small, medium or large.")]
        public string? OverlaySize { get; set; }

        /// <summary>Gets or sets a value indicating whether the anchor / query string field is hidden.</summary>
        [ConfigurationField("hideAnchor", "Hide anchor / query string", "boolean")]
        public bool HideAnchor { get; set; }

        /// <summary>Gets or sets a value indicating whether user start nodes are ignored.</summary>
        [ConfigurationField("ignoreUserStartNodes", "Ignore user start nodes", "boolean")]
        public bool IgnoreUserStartNodes { get; set; }
    }
}
