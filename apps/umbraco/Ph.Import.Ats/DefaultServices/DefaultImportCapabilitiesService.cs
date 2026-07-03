using Ph.Import.Core.Services;

namespace Ph.Import.Ats.DefaultServices
{
    /// <summary>
    /// Default capabilities service that reports no signal support. Replaced by a provider-specific
    /// implementation when the configured ATS&apos;s vacancy service implements
    /// <see cref="IExternalDataWithSignals{N}"/>.
    /// </summary>
    public sealed class DefaultImportCapabilitiesService : IImportCapabilitiesService
    {
        public bool SupportsSummarySkip => false;
    }
}
