using Ph.Import.Core.Services;

namespace Ph.Import.Ats.Ashby
{
    /// <summary>
    /// Ashby exposes <see cref="Ph.Ats.Ashby.Models.AshbyJobBase.UpdatedAt"/> on the cheap
    /// <c>jobPosting.list</c> summary response, which <see cref="AshbyVacancyService"/> projects via
    /// <see cref="IExternalDataWithSignals{AshbyJob}.GetSummariesAsync"/>. So the &quot;Fast&quot; (summary-skip)
    /// dashboard mode is meaningful for Ashby imports.
    /// </summary>
    public sealed class AshbyImportCapabilitiesService : IImportCapabilitiesService
    {
        public bool SupportsSummarySkip => true;
    }
}
