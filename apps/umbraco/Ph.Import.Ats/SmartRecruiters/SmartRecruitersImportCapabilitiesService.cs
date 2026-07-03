using Ph.Import.Core.Services;

namespace Ph.Import.Ats.SmartRecruiters
{
    /// <summary>
    /// SmartRecruiters Jobs API is a two-pass integration: the cheap list call returns an
    /// <c>updatedOn</c> value that can act as a change signal, so the summary-skip import path
    /// can avoid the per-job detail fan-out for unchanged jobs.
    /// </summary>
    /// <remarks>
    /// Registered by <see cref="JobsApi.SmartComposer"/> only. The public Posting API exposes
    /// <c>releasedDate</c>, not a reliable last-updated timestamp, so it must stay on the full-fetch path.
    /// </remarks>
    public sealed class SmartRecruitersImportCapabilitiesService : IImportCapabilitiesService
    {
        public bool SupportsSummarySkip => true;
    }
}
