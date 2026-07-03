namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Event arguments for the import
    /// </summary>
    public sealed class ImportEventArgs : EventArgs
    {
        /// <summary>
        /// The import response messages
        /// </summary>
        public ImportResponse? Response { get; set; }

        /// <summary>
        /// The base HTTP Request that kicked this off
        /// </summary>
        public string? BaseUrl { get; set; }
    }
}
