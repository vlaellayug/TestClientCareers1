using System.Text.Json.Serialization;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Minimal payload used to partial-update only the persisted <see cref="AzureJob.SourceUpdatedAt"/> field on
    /// an existing Azure Search document. Used by the summary-skip pipeline when a job&apos;s source-side timestamp
    /// has moved but its content hash hasn&apos;t — we want to record the new timestamp so the next import doesn&apos;t
    /// keep re-fetching the unchanged job, but we explicitly do NOT want to rewrite any other field, trigger a
    /// webhook, or invalidate the frontend cache.
    /// </summary>
    /// <remarks>
    /// The Azure Search SDK serialises the model and merges into the existing document. Only the properties on
    /// this DTO are sent — everything else on <see cref="AzureJob"/> stays untouched on the server side.
    /// <see cref="SourceUpdatedAt"/> is serialised as <c>null</c> only if it&apos;s actually null (in which case the
    /// stored value is cleared — intentional, mirrors the field&apos;s nullable semantics on <c>AzureJob</c>).
    /// </remarks>
    public sealed class AzureJobTimestampPatch
    {
        /// <summary>The Azure Search document key.</summary>
        [JsonPropertyName("Id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>The new source-side timestamp to persist.</summary>
        [JsonPropertyName("SourceUpdatedAt")]
        public DateTimeOffset? SourceUpdatedAt { get; set; }
    }
}
