namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Matches a recipient email against the staging allowlist configured in <see cref="JobAlertConfig.RecipientAllowlist"/>.
    /// </summary>
    /// <remarks>
    /// Two pattern forms are supported, both case-insensitive:
    /// <list type="bullet">
    ///   <item><description><c>*@happydance.love</c> — leading-star wildcard, matches any address ending in <c>@happydance.love</c>.</description></item>
    ///   <item><description><c>alice@example.com</c> — exact full-address match.</description></item>
    /// </list>
    /// A null or empty allowlist means "everyone is allowed" (production default).
    /// </remarks>
    public static class RecipientAllowlist
    {
        /// <summary>
        /// Returns <c>true</c> if <paramref name="email"/> passes the allowlist (or the allowlist is unset).
        /// </summary>
        public static bool Allows(string? email, string[]? patterns)
        {
            if (patterns is null || patterns.Length == 0)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            var trimmedEmail = email.Trim();

            foreach (var raw in patterns)
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                var pattern = raw.Trim();

                if (pattern.StartsWith('*'))
                {
                    var suffix = pattern[1..];
                    if (trimmedEmail.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                else if (string.Equals(trimmedEmail, pattern, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
