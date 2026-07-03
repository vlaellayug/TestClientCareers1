using Lucene.Net.Documents;
using System.Globalization;
using System.Web;

namespace Ph.Examine.Searcher
{
    /// <summary>
    /// Creates an instance of a DateRange used for date range searches
    /// </summary>
    public sealed class DateRange
    {
        /// <summary>
        /// Get the field name of the field which is used in the date range search
        /// </summary>
        public string DateField { get; private set; }

        /// <summary>
        /// Get the from date
        /// </summary>
        public DateTime FromDate { get; private set; }

        /// <summary>
        /// Get the to date
        /// </summary>
        public DateTime ToDate { get; private set; }

        /// <summary>
        /// Initialise a new DateRange with a date field and a from and to date
        /// </summary>
        /// <param name="dateField">The field name which is used in the date range search</param>
        /// <param name="fromDate">The from date</param>
        /// <param name="toDate">The to date</param>
        public DateRange(string dateField, DateTime fromDate, DateTime toDate)
        {
            /*
			if (String.IsNullOrWhiteSpace(dateField))
				throw new ArgumentException("DateField cannot be null or empty", "dateField");

			if (fromDate > toDate)
				throw new ArgumentOutOfRangeException("FromDate cannot be later than ToDate", "fromDate");
			 */

            this.DateField = dateField;
            this.FromDate = fromDate;
            this.ToDate = toDate;
        }

        /// <summary>
        /// Initialise a new DateRange with an Umbraco date field and a from and to date
        /// </summary>
        /// <param name="dateField">A standard Umbraco date field</param>
        /// <param name="fromDate">The from date</param>
        /// <param name="toDate">The to date</param>
        public DateRange(UmbracoDateField dateField, DateTime fromDate, DateTime toDate)
            : this(dateField.ToString(), fromDate, toDate)
        {
        }

        /// <summary>
        /// Initialise a new DateRange with a datefield and the date from to the current Date
        /// </summary>
        /// <param name="dateField">The field name which is used in the date range search</param>
        /// <param name="fromDate">The from date</param>
        public DateRange(string dateField, DateTime fromDate)
            : this(dateField, fromDate, DateTime.Now.Date)
        {
        }

        /// <summary>
        /// Initialise a new DateRange with an Umbraco date field and the date from to the current Date
        /// </summary>
        /// <param name="dateField">A standard Umbraco date field</param>
        /// <param name="fromDate">The from date</param>
        public DateRange(UmbracoDateField dateField, DateTime fromDate)
            : this(dateField.ToString(), fromDate, DateTime.Now.Date)
        {
        }

        /// <summary>
        /// Initialise a new DateRange with a datefield and the number of days in the past to search from
        /// </summary>
        /// <param name="dateField">The field name which is used in the date range search</param>
        /// <param name="daysOld">A number representing how many days ago to search back</param>
        public DateRange(string dateField, int daysOld)
            : this(dateField, DateTime.Now.AddDays(0 - daysOld), DateTime.Now.Date)
        {
        }

        /// <summary>
        /// Initialise a new DateRange with an Umbraco date field and the number of days in the past to search from
        /// </summary>
        /// <param name="dateField">A standard Umbraco date field</param>
        /// <param name="daysOld">A number representing how many days ago to search back</param>
        public DateRange(UmbracoDateField dateField, int daysOld)
            : this(dateField.ToString(), DateTime.Now.AddDays(0 - daysOld), DateTime.Now.Date)
        {
        }

        /// <summary>
        /// Generates a DateRange from a URL encoded query-string
        /// </summary>
        /// <param name="qs">The query string parameter</param>
        /// <returns>A DateRange</returns>
        public static DateRange FromQueryStringValue(string qs)
        {
            string dateField = UmbracoDateField.updateDate.ToString();

            DateTime fromDate = DateTime.MinValue.Date;
            DateTime toDate = DateTime.Now.Date;

            if (!string.IsNullOrEmpty(qs))
            {
                var parts = HttpUtility.UrlDecode(qs).Split(',');
                if (parts != null && parts.Length == 3)
                {
                    dateField = parts[0];
                    DateTime.TryParseExact(parts[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fromDate);
                    DateTime.TryParseExact(parts[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out toDate);
                }
            }

            return new DateRange(dateField, fromDate, toDate);
        }

        /// <summary>
        /// Converts the date range to a Lucene range search using the specified resolution for rounding
        /// </summary>
        /// <returns>A string containing a part of a Lucene query</returns>
        public string ToLuceneDateRange(DateResolution resolution)
        {
            return string.Format("({0}:[{1} TO {2}])", this.DateField, DateTools.Round(this.FromDate, resolution).Ticks, DateTools.Round(this.ToDate.AddDays(1), resolution).Ticks);
        }

        /// <summary>
        /// Converts the date range to a Lucene range search using the default resolution
        /// </summary>
        /// <returns>A string containing a part of a Lucene query</returns>
        public string ToLuceneDateRange()
        {
            return ToLuceneDateRange(DateResolution.MILLISECOND);
        }

        /// <summary>
        /// Converts the date range to a value suitable for passing as a query string parameter
        /// </summary>
        /// <returns>A URL encoded string</returns>
        public string ToQueryString()
        {
            return HttpUtility.UrlEncode(string.Format("{0},{1},{2}", this.DateField, this.FromDate.ToString("yyyy-MM-dd"), this.ToDate.ToString("yyyy-MM-dd")));
        }

        /// <summary>
        /// Outputs the date range as a human-readbale string
        /// </summary>
        /// <returns>A formatted date range string</returns>
		public override string ToString()
        {
            return string.Format("{0}: {1} to {2}", this.DateField, this.FromDate.ToShortDateString(), this.ToDate.ToShortDateString());
        }
    }
}