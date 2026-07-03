using Ph.ContentApi.Contracts.Models;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Response model containing related teams and locations for a job
    /// </summary>
    public class JobRelatedContentResponse
    {
        /// <summary>
        /// Gets or sets the related team pages
        /// </summary>
        public IEnumerable<ApiContent> Teams { get; set; } = [];

        /// <summary>
        /// Gets or sets the related sub team pages
        /// </summary>
        public IEnumerable<ApiContent> SubTeams { get; set; } = [];

        /// <summary>
        /// Gets or sets the related location pages
        /// </summary>
        public IEnumerable<ApiContent> Locations { get; set; } = [];

        /// <summary>
        /// Gets or sets the blog post pages
        /// </summary>
        public IEnumerable<ApiContent> BlogPosts { get; set; } = [];
    }
}
