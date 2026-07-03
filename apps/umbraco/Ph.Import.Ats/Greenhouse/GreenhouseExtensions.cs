using Ph.Ats.Greenhouse.Models;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Greenhouse
{
    /// <summary>
    /// Extensions for Greenhouse models
    /// </summary>
    public static class GreenhouseExtensions
    {
        /// <summary>
        /// Converts a Greenhouse Currency range to our Job Salary model
        /// </summary>
        /// <param name="currencyRange">The GH curreny range</param>
        /// <returns>A job salary or null if not converted</returns>
        public static AzureJobSalary? ToSalary(this CurrencyRange? currencyRange)
        {
            if (currencyRange == null)
            {
                return null;
            }

            if (string.IsNullOrEmpty(currencyRange.MinValue) && string.IsNullOrEmpty(currencyRange.MaxValue))
            {
                return null;
            }

            _ = double.TryParse(currencyRange.MaxValue, out var max);
            _ = double.TryParse(currencyRange.MinValue, out var min);

            if (min == 0 && max == 0)
            {
                return null;
            }

            var salary = new AzureJobSalary()
            {
                MinValue = min,
                MaxValue = max,
                Currency = currencyRange.Unit
            };

            return salary;
        }
    }
}
