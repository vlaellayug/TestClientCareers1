using System.Text.Json;
using System.Text.Json.Serialization;
using Ph.BasePackage.Core;

namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// Represents the full Ashby job posting returned by <c>jobPosting.info</c>.
    /// </summary>
    public sealed class AshbyJob : AshbyJobBase, INewContent, ISourceChangeSignal
    {
        [JsonPropertyName("descriptionPlain")]
        public string? DescriptionPlain { get; set; }

        [JsonPropertyName("descriptionHtml")]
        public string? DescriptionHtml { get; set; }

        [JsonPropertyName("descriptionSocial")]
        public string? DescriptionSocial { get; set; }

        [JsonPropertyName("descriptionParts")]
        public AshbyDescriptionParts? DescriptionParts { get; set; }

        [JsonPropertyName("teamNameHierarchy")]
        public IReadOnlyList<string>? TeamNameHierarchy { get; set; }

        /// <summary>
        /// Schema.org JobPosting payload. Held as raw JSON; not currently consumed.
        /// </summary>
        [JsonPropertyName("linkedData")]
        [JsonIgnore]
        public JsonElement? LinkedData { get; set; }

        [JsonPropertyName("address")]
        public AshbyAddress? Address { get; set; }

        [JsonPropertyName("isRemote")]
        public bool? IsRemote { get; set; }

        [JsonPropertyName("suppressDescriptionOpening")]
        public bool SuppressDescriptionOpening { get; set; }

        [JsonPropertyName("suppressDescriptionClosing")]
        public bool SuppressDescriptionClosing { get; set; }

        [JsonPropertyName("compensation")]
        public AshbyCompensation? Compensation { get; set; }

        /// <summary>
        /// Resolved locations for this job, populated after deserialisation by joining
        /// <see cref="AshbyJobBase.LocationIds"/> against the <c>location.list</c> response. The first item
        /// is the primary location; subsequent items are secondary locations in source order.
        /// Not part of the Ashby JSON shape.
        /// </summary>
        [JsonIgnore]
        public List<AshbyLocation> Locations { get; set; } = [];

        public string Identifier => this.Id;

        public bool IsDeleted { get; set; }

        /// <summary>
        /// Maps Ashby&apos;s <see cref="AshbyJobBase.UpdatedAt"/> onto the cross-ATS change-signal contract.
        /// </summary>
        [JsonIgnore]
        DateTimeOffset? ISourceChangeSignal.SourceUpdatedAt => UpdatedAt == default ? null : new DateTimeOffset(DateTime.SpecifyKind(UpdatedAt, DateTimeKind.Utc), TimeSpan.Zero);
    }
}
