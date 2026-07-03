using Ph.ContentApi.Contracts.Models;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Response wrapper for job detail endpoint that includes display metadata
    /// </summary>
    public class JobDetailWithMetadata
    {
        /// <summary>
        /// The complete job detail with all content
        /// </summary>
        public ApiContent Job { get; set; } = new();
    }
}
