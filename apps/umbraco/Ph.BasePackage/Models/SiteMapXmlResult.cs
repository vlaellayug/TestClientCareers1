namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents the result of a generated sitemap.xml file
    /// </summary>
	public sealed class SiteMapXmlResult
    {
        /// <summary>
        /// Get whether sitemap succesfully generated
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Get the time taken to generate the sitemap.xml file
        /// </summary>
		public TimeSpan TimeToGenerate { get; set; }

        /// <summary>
        /// Get the number of pages added
        /// </summary>
		public int PagesAdded { get; set; }

        /// <summary>
        /// Get a message saying how long it took and how many pages
        /// </summary>
		public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets the message
        /// </summary>
        public override string ToString() => this.Message ?? string.Empty;
    }
}
