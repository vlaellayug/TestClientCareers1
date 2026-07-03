namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// Workday mapping configuration.
    /// </summary>
    public sealed class WorkdayMapping
    {
        /// <summary>
        /// When there is job requisition data and job posting data, prefer job requisition data.
        /// For instance, if the job requisition has a title of "Software Engineer" and the job posting has a title of "Senior Software Engineer", this setting will prefer the job requisition data.
        /// </summary>
        public bool PreferJobPostingData { get; set; } = true;

        /// <summary>
        /// Includes evergreen requisitions when fetching all requisitions.
        /// </summary>
        public bool IncludeEvergreenReqs { get; set; } = true;

        /// <summary>
        /// When mapping a requisition's locations, prefer the posting location
        /// (<c>Primary_Job_Posting_Location_Reference</c> / <c>Additional_Job_Posting_Location_Reference</c>)
        /// over the regular location (<c>Primary_Location_Reference</c> / <c>Additional_Locations_Reference</c>).
        /// When a posting location is not present, the regular location is used as a fallback.
        /// </summary>
        public bool UsePostingLocation { get; set; } = true;

        /// <summary>
        /// Gets or sets the configuration for collecting personal data by country.
        /// The key is the 2-letter ISO country code, or "*" for the wildcard/default.
        /// </summary>
        public Dictionary<string, PersonalDataCollectionSettings> PersonalDataCollection { get; set; } = [];
    }
}
