namespace Ph.Modules.HeadlessPreview.Models
{
    /// <summary>
    /// Configuration options for Headless Preview functionality.
    /// Automatically configured when AddHeadlessPreview() is called in Program.cs.
    /// </summary>
    public sealed class HeadlessPreviewOptions
    {
        /// <summary>
        /// Whether headless preview is enabled.
        /// Automatically set to true when AddHeadlessPreview() is called.
        /// When false, the standard Umbraco preview is used instead.
        /// </summary>
        public bool Enabled { get; set; }
    }
}
