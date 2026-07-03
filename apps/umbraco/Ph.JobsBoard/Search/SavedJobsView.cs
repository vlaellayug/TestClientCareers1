using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services;

namespace Ph.JobsBoard.Search
{
    public sealed class SavedJobsView
    {
        /// <summary>
        /// Gets the saved job count
        /// </summary>
        public int SavedJobCount { get; set; }

        /// <summary>
        /// Gets the saved jobs page, if set
        /// </summary>
        public JobSaved? SavedJobsPage { get; set; }

        /// <summary>
        /// Gets the maximum number of jobs that can be saved
        /// </summary>
        public int MaxSavedJobs => JobSaveCookieServiceBase.MaxSaveJobs;

        /// <summary>
        /// Gets whether the saved jobs page exists
        /// </summary>
        public bool HasSavedJobsPage => this.SavedJobsPage != null;
    }
}
