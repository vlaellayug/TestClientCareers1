using System.Globalization;

namespace Ph.OpenAI.Models
{
    /// <summary>
    /// Represents the sum of tokens used by year and month
    /// </summary>
    public class TokenLogGroup
    {
        /// <summary>
        /// Get the year number
        /// </summary>
        public int Year { get; set; }

        // Get the month number
        public int Month { get; set; }

        /// <summary>
        /// Gets the month name
        /// </summary>
        public string MonthName => CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(this.Month);

        /// <summary>
        /// Get the token count
        /// </summary>
        public int TotalTokens { get; set; }
    }
}
