namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Represents settings for the EmailBuilder class
    /// </summary>
    /// <remarks>These are defaults that will be overriden by anything in appSettings.json</remarks>
    public sealed class EmailBuilderConfig
    {
        public const string ConfigSectionName = "EmailBuilder";

        /// <summary>
        /// Create a new instance of the settings using defaults
        /// </summary>
        public EmailBuilderConfig()
        {
            FontFamily = "Arial,Verdana,sans-serif";
            FontSize = "14px";
            PrimaryColour = "#666666";
            SecondaryColour = "#333333";
            HeadingColour = "#111111";
            HeadingFontSize = "18px";
            HorizontalRuleColour = "#DDDDDD";
            TemplatePath = "/App_Plugins/Ph.EmailTemplates/Default.html";
        }

        /// <summary>
        /// Get or set the font-family used for the email
        /// </summary>
        public string FontFamily { get; set; }

        /// <summary>
        /// Get or set the font size used for the email
        /// </summary>
        public string FontSize { get; set; }

        /// <summary>
        /// Get or set the primary text colour
        /// </summary>
        public string PrimaryColour { get; set; }

        /// <summary>
        /// Get or set the secondary text colour
        /// </summary>
        public string SecondaryColour { get; set; }

        /// <summary>
        /// Get or set the heading colour
        /// </summary>
        public string HeadingColour { get; set; }

        /// <summary>
        /// Get or set the heading font size
        /// </summary>
        public string HeadingFontSize { get; set; }

        /// <summary>
        /// Get or set the horizontal rule (line break) colour
        /// </summary>
        public string HorizontalRuleColour { get; set; }

        /// <summary>
        /// Get the  relative path to where the email template is stored
        /// </summary>
        public string TemplatePath { get; set; }
    }
}