using System.ComponentModel.DataAnnotations;

namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Validates that a string contains a base64-encoded payload.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
    public sealed class Base64StringAttribute : ValidationAttribute
    {
        /// <inheritdoc />
        public override bool IsValid(object? value)
        {
            if (value is null)
            {
                return true;
            }

            if (value is not string stringValue || string.IsNullOrWhiteSpace(stringValue))
            {
                return false;
            }

            var buffer = new byte[(stringValue.Length * 3) / 4];
            return Convert.TryFromBase64String(stringValue, buffer, out _);
        }
    }
}
