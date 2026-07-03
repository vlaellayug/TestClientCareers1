using System.ComponentModel.DataAnnotations;

namespace Ph.EasyApply.Api.Models
{
    /// <summary>
    /// Route binding model for a generic lookup source key.
    /// </summary>
    public sealed class ApplicationLookupRoute
    {
        [Required(ErrorMessage = "A sourceKey is required.")]
        public string SourceKey { get; init; } = string.Empty;
    }
}
