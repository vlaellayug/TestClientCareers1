using System.ComponentModel.DataAnnotations;

namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Configuration values for personalisation
    /// </summary>
    /// <remarks>
    /// These should be overriden in appSettings.json if you need to change them globally
    /// </remarks>
    public sealed class PersonalisationConfig
    {
        public const string ConfigSectionName = "Personalisation";

        /// <summary>
        /// Whether personalisation is enabled
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Whether personalisation persists data in database
        /// </summary>
        public bool PersistInDb { get; set; }

        /// <summary>
        /// Gets the number of days to retain data for when <see cref="PersistInDb"/> is true
        /// </summary>
        public int RetentionDays { get; set; } = 90;

        /// <summary>
        /// Gets the maximum number of jobs viewed by a candidate to consider when personalising job recommendations
        /// </summary>
        [Range(1, 10, ErrorMessage = "Value for {0} must be between {1} and {2}.")]
        public int MaxJobsToConsider { get; set; } = 5;

        /// <summary>
        /// Gets the maximum number of search terms to consider when personalising job recommendations
        /// </summary>
        [Range(1, 10, ErrorMessage = "Value for {0} must be between {1} and {2}.")]
        public int MaxTermsToConsider { get; set; } = 5;

        /// <summary>
        /// Gets the maximum number of recently viewed jobs to store (and show)
        /// </summary>
        [Range(1, 10, ErrorMessage = "Value for {0} must be between {1} and {2}.")]
        public int MaxRecentlyViewedJobs { get; set; } = 3;

        /// <summary>
        /// Gets the maximum number of times a category (team or location) must be viewed before we consider personalising the list
        /// </summary>
        [Range(1, 20, ErrorMessage = "Value for {0} must be between {1} and {2}.")]
        public int ListCategoryViewThreshold { get; set; } = 2;

        /// <summary>
        /// Gets the name of the cookie used for personalisation for candidates etc.
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string VisitorIdCookie { get; set; } = "__Host-vId";
    }
}
