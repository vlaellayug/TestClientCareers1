namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Constants for the job search index.
    /// </summary>
    public static class SearchConstants
    {
        /// <summary>
        /// The name of the default scoring profile.
        /// </summary>
        public const string DefaultScoringProfileName = "default-profile";

        /// <summary>
        /// Adds a scoring profile for boosting by distance and title.
        /// </summary>
        public const string DistanceScoringProfileName = "boost-title-distance";

        /// <summary>
        /// The name of the default synonym map.
        /// </summary>
        public const string DefaultSynonymMapName = "default-synonym-map-10";

        /// <summary>
        /// The name of the default autocomplete suggester.
        /// </summary>
        public const string DefaultSuggesterName = "default-suggester";

        /// <summary>
        /// Gets the parameter used for the current location when using a distance scoring profile.
        /// </summary>
        public const string CurrentLocationParameter = "currentLocation";
    }
}
