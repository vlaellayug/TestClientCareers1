using Ph.BasePackage.Core;

namespace Ph.Gts.Api.Models
{
    /// <summary>
    /// Represents a Google job URL
    /// </summary>
    public sealed class JobUrl : IJobUrl
    {
        public string? Culture { get; set; }

        public bool IsDefault { get; set; }

        public string Url { get; set; } = string.Empty;

        public override string ToString() => $"{Url} ({Culture}) [{IsDefault}]";

        /// <summary>
        /// Gets an empty Job URL as a fallback
        /// </summary>
        public static JobUrl Empty => new()
        {
            Culture = null,
            IsDefault = true,
            Url = "#"
        };
    }
}
