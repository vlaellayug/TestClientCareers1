using Google.Cloud.Talent.V4;
using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Represents a GTS job with it's related jobs
    /// </summary>
    public sealed class GtsJobWithRelated
    {
        /// <summary>
        /// The GTS job
        /// </summary>
        public Job? GtsJob { get; internal set; }

        /// <summary>
        /// The related jobs to the <see cref="Job"/>
        /// </summary>
        public IEnumerable<AzureJobResult>? RelatedJobs { get; internal set; }
    }
}
