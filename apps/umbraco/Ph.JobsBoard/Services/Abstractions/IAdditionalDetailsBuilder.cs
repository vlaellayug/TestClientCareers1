using Ph.JobsBoard.Content;
using Ph.JobsBoard.Models;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Builds the labelled rows rendered in a job's "Additional Details" section, resolving each
    /// label against the Umbraco dictionary for the supplied culture. Centralises the row
    /// composition so the labels can be localised, which is not possible on the culture-agnostic
    /// <see cref="JobDetail"/> content model itself.
    /// </summary>
    public interface IAdditionalDetailsBuilder
    {
        /// <summary>
        /// Builds the additional-detail rows for the supplied job.
        /// </summary>
        /// <param name="job">The mapped job detail. Reads <see cref="JobDetail.PrimaryTeam"/> and <see cref="JobDetail.Salary"/>.</param>
        /// <param name="culture">The request culture used to resolve dictionary labels. When null/empty the English fallback is used.</param>
        /// <returns>The localised detail rows, in display order.</returns>
        IReadOnlyList<AdditionalDetailItem> Build(JobDetail job, string? culture);
    }
}
