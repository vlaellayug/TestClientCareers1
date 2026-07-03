using Ph.Import.Core.Services;

namespace Ph.Import.Ats.FakeAts
{
    /// <summary>
    /// MockAts implements <see cref="IExternalDataWithSignals{FakeVacancy}"/> on its vacancy service, so the
    /// dashboard&apos;s &quot;Fast&quot; (summary-skip) mode is meaningful. The drift simulator (see
    /// <c>MockAtsDriftConfig</c>) is what makes this useful for integration testing: bump the tick in config and
    /// the next import will see real deltas without needing a live ATS sandbox.
    /// </summary>
    public sealed class MockAtsImportCapabilitiesService : IImportCapabilitiesService
    {
        public bool SupportsSummarySkip => true;
    }
}
