using Microsoft.AspNetCore.Mvc.Rendering;
using Ph.BasePackage.Helpers;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extension methods for dates, times etc.
    /// </summary>
    public static class DateTimeExtensions
    {
        /// <summary>
        /// Returns a date in the schema.org format
        /// </summary>
        /// <param name="date">The date to parse</param>
        /// <returns>A formatted schema compatible date</returns>
        public static string ToSchemaDate(this DateTime date)
        {
            return date.ToString("yyyy-MM-dd");
        }

        /// <summary>
        /// Displays a timespan in human-readable format
        /// </summary>
        /// <param name="timespan">The timespan</param>
        /// <returns>A human readable string representation</returns>
        public static string ToHumanReadableString(this TimeSpan timespan)
        {
            return DateHelper.FormatTimeSpan(timespan);
        }

        /// <summary>
        /// Converts a list of dates to a select list
        /// </summary>
        /// <param name="dates">The dates</param>
        /// <param name="selected">The selected date</param>
        /// <returns>A select list of dates</returns>
        public static SelectList ToSelectList(this IEnumerable<DateTime> dates, DateTime? selected = null, string valueFormat = "yyyy-MM-dd", string textFormat = "MMMM yyyy")
        {
            return dates != null ? new SelectList(dates.Select(item => new { Value = item.ToString(valueFormat), Text = item.ToString(textFormat) }), "Value", "Text", selected) : new SelectList(Enumerable.Empty<DateTime>());
        }
    }
}