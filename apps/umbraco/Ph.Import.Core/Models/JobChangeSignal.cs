namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Lightweight projection of a job summary returned by <see cref="Ph.Import.Core.Services.IExternalDataWithSignals{N}.GetSummariesAsync"/>.
    /// </summary>
    /// <param name="Identifier">The ATS-side job identifier (the same value used as the storage key).</param>
    /// <param name="SourceUpdatedAt">The source-side last-modified timestamp, if the ATS exposes one.</param>
    public sealed record JobChangeSignal(string Identifier, DateTimeOffset? SourceUpdatedAt);
}
