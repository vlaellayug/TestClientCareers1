namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Reports per-provider import capabilities to the dashboard so the UI can hide options that
    /// aren&apos;t applicable to the configured ATS.
    /// </summary>
    /// <remarks>
    /// This is a small non-generic surface intentionally — the dashboard service is non-generic and
    /// can&apos;t cast <see cref="IExternalDataService{N}"/> against <see cref="IExternalDataWithSignals{N}"/>
    /// without knowing <c>N</c>. Each ATS composer registers its own implementation overriding the
    /// default (which reports no signal support). Mirrors the <c>IAtsConfigService</c> /
    /// <c>IRawAtsResponseService</c> pattern.
    /// </remarks>
    public interface IImportCapabilitiesService
    {
        /// <summary>
        /// True when the configured ATS exposes a per-job &quot;source modified&quot; signal that the import pipeline
        /// can use to skip detail fetches for unchanged jobs (i.e. the registered <c>IExternalDataService&lt;N&gt;</c>
        /// also implements <c>IExternalDataWithSignals&lt;N&gt;</c>).
        /// </summary>
        bool SupportsSummarySkip { get; }
    }
}
