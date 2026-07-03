using System.ComponentModel.DataAnnotations;

namespace Ph.EasyApply.Api.Models
{
    /// <summary>
    /// Route binding model for a generic validation key.
    /// </summary>
    public sealed class ApplicationValidationRoute
    {
        [Required(ErrorMessage = "A validatorKey is required.")]
        public string ValidatorKey { get; init; } = string.Empty;
    }
}
