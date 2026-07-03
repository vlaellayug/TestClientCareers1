namespace Ph.ContentApi.Contracts.Models.CultureHq
{
    /// <summary>
    /// The campaign a CultureHQ story was collected under.
    /// </summary>
    public sealed class Campaign
    {
        /// <summary>
        /// Gets or sets the campaign id.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the campaign name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the campaign purpose, when available.
        /// </summary>
        public string? Purpose { get; set; }
    }
}
