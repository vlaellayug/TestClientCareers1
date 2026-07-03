namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// Represents configuration for mapping and filtering applicant sources from Workday.
    /// </summary>
    public sealed class WorkdaySourceMapping
    {
        /// <summary>
        /// Gets the default source for the application.
        /// </summary>
        /// <remarks>
        /// This MUST match the name of a recruiting source created in Workday.
        /// </remarks>
        public string? DefaultSource { get; set; }

        /// <summary>
        /// Gets or sets the matching mode used to filter sources.
        /// </summary>
        public MatchingMode Mode { get; set; } = MatchingMode.Auto;

        /// <summary>
        /// Gets or sets the list of official source names to be used for Include/Exclude filtering.
        /// This list is ignored when the mode is Auto.
        /// </summary>
        public List<string> Sources { get; set; } = [];

        /// <summary>
        /// Gets or sets a dictionary for mapping an alias to an official source name.
        /// The Key is the official name, and the Value is the alias. This mapping is applied in all modes.
        /// </summary>
        public Dictionary<string, string> Aliases { get; set; } = [];
    }
}
