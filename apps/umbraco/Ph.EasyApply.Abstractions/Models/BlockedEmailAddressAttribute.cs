using System.ComponentModel.DataAnnotations;

namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Rejects email addresses that are known to be test or placeholder values and are not accepted by downstream ATS systems.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
    public sealed class BlockedEmailAddressAttribute : ValidationAttribute
    {
        /// <summary>
        /// Local parts that are treated as test addresses regardless of domain (case-insensitive exact match).
        /// "test" alone is never a real candidate address; "testing" is blocked only when paired with a blocked domain (covered above).
        /// </summary>
        private static readonly HashSet<string> BlockedLocalParts = new(StringComparer.OrdinalIgnoreCase)
        {
            "test"
        };

        /// <summary>
        /// Domains that are reserved, example-only, or commonly used for test submissions (case-insensitive exact match).
        /// </summary>
        private static readonly HashSet<string> BlockedDomains = new(StringComparer.OrdinalIgnoreCase)
        {
            "example.com",
            "example.net",
            "example.org",
            "test.com",
            "testing.com",
            "testmail.com"
        };

        /// <inheritdoc />
        public override bool IsValid(object? value)
        {
            if (value is null)
            {
                return true;
            }

            if (value is not string email || string.IsNullOrWhiteSpace(email))
            {
                return true;
            }

            var atIndex = email.LastIndexOf('@');
            if (atIndex < 1 || atIndex == email.Length - 1)
            {
                return true; // Malformed — let [EmailAddress] or required validation handle it
            }

            var localPart = email[..atIndex];
            var domain = email[(atIndex + 1)..];

            // Block any address on a reserved/test domain
            if (BlockedDomains.Contains(domain))
            {
                return false;
            }

            // Block obvious test addresses where both local part and domain signal it's a placeholder
            // (e.g. test@test.com is caught above; this catches test@anydomain.com)
            if (BlockedLocalParts.Contains(localPart))
            {
                return false;
            }

            return true;
        }
    }
}
