namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// The JSON payload for a dictionary CSV import (preview or run).
    /// The file is sent as Base64 to match the back-office upload pattern used elsewhere.
    /// </summary>
    public sealed class DictionaryImportRequest
    {
        /// <summary>
        /// The original file name, used only to validate the .csv extension.
        /// </summary>
        public string? FileName { get; set; }

        /// <summary>
        /// The Base64-encoded CSV file content (without any data-URI prefix).
        /// </summary>
        public string ContentBase64 { get; set; } = string.Empty;

        /// <summary>
        /// Whether existing items should be overwritten.
        /// </summary>
        public bool Overwrite { get; set; }
    }
}
