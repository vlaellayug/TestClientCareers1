namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// Represents the form model for signing up to alerts
    /// </summary>
    public sealed class SubscriptionFormModel
    {
        /// <summary>
        /// Get or set the email address subscribing
        /// </summary>
        public required string Email { get; set; }

        /// <summary>
        /// Get or set the search query this subscription is for
        /// </summary>
        public required string Query { get; set; }

        /// <summary>
        /// Gets or sets the culture  (eg. "en-US") this subscription is made for
        /// </summary>
        public required string Culture { get; set; }

        internal bool IsValid()
        {
            return IsValidEmailFormat(this.Email) && IsValidQuery(this.Query) && !string.IsNullOrWhiteSpace(this.Culture) & this.Culture.Length > 1 && this.Culture.Length < 10;
        }

        public override string ToString() => $"Email: {Email}, Culture: {Culture}";

        private static bool IsValidEmailFormat(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;

            if (!email.Contains('@')) return false;

            var parts = email.Split('@', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 1) return false;

            if (parts[0].Length < 2 || parts[1].Length < 3) return false;

            return true;
        }

        private static bool IsValidQuery(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return false;

            if (!query.StartsWith('?')) return false;

            return true;
        }
    }
}
