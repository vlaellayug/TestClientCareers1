using Ph.Ats.Workday.Models;
using Ph.SignalR.Hubs;
using System.Data.SqlTypes;
using System.Globalization;

namespace Ph.Ats.Workday.Services
{
    /// <summary>
    /// Base class for mapping a Workday report to job import models.
    /// You can use either <see cref="Xml.XmlJobMapperService"/> or <see cref="Json.JsonJobMapperService"/>
    /// </summary>
    /// <typeparam name="T">The "raw" report class returned by Workday report</typeparam>
    public abstract class ReportMapperBase<T> where T : class
    {
        protected readonly IImportHubClientService hubClientService;

        public ReportMapperBase(IImportHubClientService hubClientService)
        {
            this.hubClientService = hubClientService;
        }

        /// <summary>
        /// Implement this method to map the job report entry to the job model we use in the import
        /// </summary>
        /// <param name="entry">The Workday report entry</param>
        /// <param name="cancellationToken">A cancellation token</param>
        /// <returns>An import model or null if cannot be mapped</returns>
        public abstract Task<WorkdayImportModel?> ConvertToJobImportModelAsync(T entry, CancellationToken cancellationToken = default);


        /// <summary>
        /// Ensures the date is a valid date and falls within an acceptable range
        /// </summary>
        /// <param name="date">The date</param>
        /// <param name="defaultTo">The fallback value, when not valid</param>
        /// <param name="fieldName">The name of the date field</param>
        /// <param name="id">The ID of the job this is from (for logging)</param>
        /// <returns>A nullable date</returns>
        protected async Task<DateTime?> EnsureValidDateRangeAsync(DateTime date, DateTime? defaultTo, string fieldName, string id, CancellationToken cancellationToken = default)
        {
            try
            {
                if (date == default || date <= SqlDateTime.MinValue || date >= SqlDateTime.MaxValue)
                {
                    await hubClientService.SendWarningAlertAsync($"Job {id} didn't have a date ({date}) on {fieldName} within a valid date range - falling back to default...", cancellationToken);
                    return defaultTo;
                }

                return date;
            }
            catch (Exception ex)
            {
                await hubClientService.SendErrorAlertAsync($"Job {id} didn't have a valid date ({date}) on {fieldName}: {ex.Message} - falling back to default...", ex, cancellationToken);
                return defaultTo;
            }
        }

        /// <summary>
        /// Tries to extract the posting date from the report job entry
        /// </summary>
        /// <param name="culture">The culture the data is expected to be in</param>
        /// <returns>A date</returns>
        protected static DateTime ToPostingDate(string reportDate, string expectedFormat, CultureInfo culture)
        {
            if (string.IsNullOrEmpty(reportDate))
            {
                return DateTime.Today;
            }

            reportDate = reportDate.Replace("Posting Date: ", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();

            if (DateTime.TryParseExact(reportDate, expectedFormat, culture, DateTimeStyles.AllowWhiteSpaces, out DateTime postingDate))
            {
                return postingDate.Date;
            }

            return DateTime.Today;
        }
    }
}
