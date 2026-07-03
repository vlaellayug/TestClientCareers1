using System.Globalization;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Helper class for dealing with dates and date formatting
    /// </summary>
    public static class DateHelper
    {
        public static string FormatDateRange(DateTime startDate, DateTime? endDateValue = null, string? cultureCode = null)
        {
            if (!string.IsNullOrEmpty(cultureCode))
            {
                CultureInfo culture = new CultureInfo(cultureCode);
                return FormatDateRange(culture, startDate, endDateValue);
            }

            return FormatDateRange(CultureInfo.CurrentCulture, startDate, endDateValue);
        }


        public static string FormatDateRange(CultureInfo culture, DateTime startDate, DateTime? endDateValue = null, string yearToken = "yyyy", string monthToken = "MMMM", string dayToken = "d")
        {
            var dtfi = culture.DateTimeFormat;
            string shortPattern = dtfi.ShortDatePattern;

            // Determine the order based on the short date pattern.
            bool isYearFirst = shortPattern.IndexOf('y') < shortPattern.IndexOf('M') && shortPattern.IndexOf('y') < shortPattern.IndexOf('d');
            bool isDayFirst = shortPattern.IndexOf('d') < shortPattern.IndexOf('M');

            // Build format strings based on the ordering.
            string fullFormat, monthDayFormat;
            if (isYearFirst)
            {
                // e.g. "2025 May 5"
                fullFormat = $"{yearToken} {monthToken} {dayToken}";
                // When merging, you might not want to repeat the year.
                monthDayFormat = $"{monthToken} {dayToken}";
            }
            else if (isDayFirst)
            {
                // e.g. "5 May 2025"
                fullFormat = $"{dayToken} {monthToken} {yearToken}";
                monthDayFormat = $"{dayToken} {monthToken}";
            }
            else
            {
                // Default to month-first: e.g. "May 5, 2025"
                fullFormat = $"{monthToken} {dayToken}, {yearToken}";
                monthDayFormat = $"{monthToken} {dayToken}";
            }

            // If no end date is provided, just return the full date.
            if (!endDateValue.HasValue)
            {
                return startDate.ToString(fullFormat, culture);
            }

            DateTime endDate = endDateValue.Value;
            if (startDate.Year == endDate.Year && startDate.Month == endDate.Month)
            {
                // Same month and year.
                if (isYearFirst)
                {
                    // E.g. "2025 May 5-7"
                    return $"{startDate.ToString($"{yearToken} {monthToken}", culture)} {startDate.Day}-{endDate.Day}";
                }
                else if (isDayFirst)
                {
                    // E.g. "5-7 May 2025"
                    return $"{startDate.Day}-{endDate.Day} {startDate.ToString($"{monthToken} {yearToken}", culture)}";
                }
                else
                {
                    // E.g. "May 5-7, 2025"
                    return $"{startDate.ToString(monthToken, culture)} {startDate.Day}-{endDate.Day}, {startDate.Year}";
                }
            }
            else if (startDate.Year == endDate.Year)
            {
                // Same year, different months.
                return $"{startDate.ToString(monthDayFormat, culture)} - {endDate.ToString(fullFormat, culture)}";
            }
            else
            {
                // Different years.
                return $"{startDate.ToString(fullFormat, culture)} - {endDate.ToString(fullFormat, culture)}";
            }
        }

        /// <summary>
        /// Formats a time range string
        /// </summary>
        /// <param name="startTime">The start time</param>
        /// <param name="endTime">The end time</param>
        /// <returns>A string containing the time</returns>
        public static string FormatTimeRange(string startTime, string endTime)
        {
            if (string.IsNullOrEmpty(startTime))
            {
                return string.Empty;
            }

            string time = startTime;

            if (!string.IsNullOrEmpty(endTime))
            {
                time = time + " - " + endTime;
            }

            return time;
        }

        private static string GetOrdinalIfTrue(int num, bool flag)
        {
            return flag ? GetOrdinal(num) : num.ToString();
        }

        private static string GetOrdinal(int num)
        {
            return (num % 100) switch
            {
                11 or 12 or 13 => string.Format("{0}th", num),
                _ => (num % 10) switch
                {
                    1 => string.Format("{0}st", num),
                    2 => string.Format("{0}nd", num),
                    3 => string.Format("{0}rd", num),
                    _ => string.Format("{0}th", num),
                },
            };
        }

        /// <summary>
        /// Gets a random date within a date range
        /// </summary>
        /// <param name="startDate">The start date</param>
        /// <param name="endDate">The end date</param>
        /// <param name="rnd">The random seed</param>
        /// <returns>A random date</returns>
        public static DateTime GetRandomDate(DateTime startDate, DateTime endDate, Random rnd)
        {
            TimeSpan timeSpan = endDate - startDate;
            TimeSpan newSpan = new TimeSpan(0, rnd.Next(0, (int)timeSpan.TotalMinutes), 0);
            DateTime newDate = startDate + newSpan;

            return newDate;
        }

        /// <summary>
        /// Formats a time span in more human readable form
        /// </summary>
        /// <param name="timeSpan">The timespan</param>
        /// <returns>A human readable string</returns>
        public static string FormatTimeSpan(TimeSpan timeSpan)
        {
            static string tupleFormatter(Tuple<int, string> t) => string.Format("{0} {1}{2}", t.Item1, t.Item2, (t.Item1 == 1 ? string.Empty : "s"));
            var components = new List<Tuple<int, string>>
                {
                    Tuple.Create((int) timeSpan.TotalDays, "day"),
                    Tuple.Create(timeSpan.Hours, "hour"),
                    Tuple.Create(timeSpan.Minutes, "minute"),
                    Tuple.Create(timeSpan.Seconds, "second"),
                };

            components.RemoveAll(i => i.Item1 == 0);

            string extra = "";

            if (components.Count > 1)
            {
                var finalComponent = components[components.Count - 1];
                components.RemoveAt(components.Count - 1);
                extra = string.Format(" and {0}", tupleFormatter(finalComponent));
            }

            return string.Format("{0}{1}", string.Join(", ", components.Select(tupleFormatter)), extra);
        }

        /// <summary>
        /// Formats a date as how long ago it was in simple days, following the Workday model
        /// So Today, Yesterday, x Days ago or Over 30 days ago
        /// </summary>
        /// <param name="date">The date you want to format</param>
        /// <param name="now">The optional comparison date. Defaults to current date.</param>
        /// <returns>A friendly "days ago" value</returns>
        public static string DaysAgo(DateTime date, DateTime? now = null)
        {
            now ??= DateTime.Today;

            TimeSpan diff = now.Value - date;

            return diff switch
            {
                _ when diff.Days < 1 => "Today",
                _ when diff.Days == 1 => "Yesterday",
                _ when diff.Days <= 30 => $"{diff.Days} days ago",
                _ => "Over 30 days ago"
            };
        }
    }
        }