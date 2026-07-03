using Ph.BasePackage.Models;

namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Represents the results of a content update request
    /// </summary>
    public sealed class ContentUpdateResult
    {
        public ContentUpdateResult()
        {
            Messages = new List<AlertModel>();
        }

        /// <summary>
        /// Gets whether there were any content changes (ie. updates, insertions or deletions)
        /// </summary>
        public bool HasChanges { get; set; }

        /// <summary>
        /// Gets the messages related to the request
        /// </summary>
        public List<AlertModel> Messages { get; set; }

        public int UpdateCount { get; set; }

        public int DeleteCount { get; set; }

        public int CreateCount { get; set; }

        public bool HasErrors { get; set; } = false;

        public DateTime DateStarted { get; set; } = DateTime.Now;

        public DateTime? DateEnded { get; set; }

        public bool Force { get; set; } = false;

        public string? User { get; set; }

        /// <summary>
        /// Whether this import bypassed the summary-skip optimization and fetched detail for every job
        /// (because the periodic refresh window had elapsed, <see cref="Force"/> was set, or a partial
        /// <c>fromDate</c> import was requested). Hash compare still runs, so this does not imply every
        /// job was rewritten.
        /// </summary>
        public bool WasFullRefresh { get; set; } = false;
    }
}
