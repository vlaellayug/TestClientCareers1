using System.Text.Json.Serialization;

namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// Candidate personal data collection settings for a specific country.
    /// </summary>
    public sealed class PersonalDataCollectionSettings
    {
        /// <summary>
        /// Whether to collect disability status information.
        /// </summary>
        [JsonPropertyName("veteranStatus")]
        public bool VeteranStatus { get; set; }

        /// <summary>
        /// Whether to collect gender information.
        /// </summary>
        [JsonPropertyName("gender")]
        public bool Gender { get; set; }

        /// <summary>
        /// Whether to collect ethnicity information.
        /// </summary>
        [JsonPropertyName("ethnicity")]
        public bool Ethnicity { get; set; }

        /// <summary>
        /// Gets whether any of the personal data collection settings are enabled.
        /// </summary>
        /// <returns>True if they are; otherwise false</returns>
        [JsonPropertyName("anyEnabled")]
        public bool AnyEnabled => VeteranStatus || Gender || Ethnicity;

        public override string ToString() => $"VeteranStatus: {VeteranStatus}, Ethnicity: {Ethnicity}, Gender: {Gender}";
    }
}
