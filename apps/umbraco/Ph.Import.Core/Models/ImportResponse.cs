using Ph.BasePackage.Models;

namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Represents the response from the import service
    /// </summary>
    public sealed class ImportResponse
    {
        public ImportResponse()
        {
        }

        /// <summary>
        /// Gets the result details
        /// </summary>
        public ContentUpdateResult Result { get; set; } = new ContentUpdateResult();

        /// <summary>
        /// Gets the messages as JSON
        /// </summary>
        public string MessagesJson { get; set; } = string.Empty;
    }
}
