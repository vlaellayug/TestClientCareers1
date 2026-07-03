namespace Ph.Cognition.Services
{
    /// <summary>
    /// Reponse from the media classifier
    /// </summary>
    public sealed class MediaClassifierResponse
    {
        /// <summary>
        /// The time it took
        /// </summary>
        public TimeSpan TimeTaken { get; set; }

        /// <summary>
        /// How many media were succesfully updated
        /// </summary>
        public int MediaUpdated { get; set; }

        /// <summary>
        /// How many media had warnings
        /// </summary>
        public int Warnings { get; set; }

        /// <summary>
        /// How many errors were reported
        /// </summary>
        public int Errors { get; set; }

        /// <summary>
        /// The total media looked at
        /// </summary>
        public int TotalMedia { get; set; }

        /// <summary>
        /// Gets the updated message
        /// </summary>
        public string Message => this.ToString();

        public override string ToString() => $"Updated {MediaUpdated} Media items out of a possible {TotalMedia}. There were {Warnings} warnings and {Errors} errors. Time taken: {TimeTaken}.";
    }
}
