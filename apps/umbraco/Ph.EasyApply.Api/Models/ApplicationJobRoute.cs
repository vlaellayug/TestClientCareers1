using System.ComponentModel.DataAnnotations;

namespace Ph.EasyApply.Api.Models
{
    /// <summary>
    /// Route binding model for a generic application job identifier.
    /// </summary>
    public sealed class ApplicationJobRoute
    {
        [Required(ErrorMessage = "A jobId is required.")]
        public string JobId { get; init; } = string.Empty;
    }
}
