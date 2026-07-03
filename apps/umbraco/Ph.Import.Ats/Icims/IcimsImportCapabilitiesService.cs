using Ph.Ats.Icims.Models;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.Icims
{
    /// <summary>
    /// iCIMS exposes <see cref="IcimsJobSearchResult.UpdatedDate"/> on the cheap portal search
    /// response, so the summary-skip import path can avoid detail calls for unchanged jobs.
    /// </summary>
    public sealed class IcimsImportCapabilitiesService : IImportCapabilitiesService
    {
        public bool SupportsSummarySkip => true;
    }
}
