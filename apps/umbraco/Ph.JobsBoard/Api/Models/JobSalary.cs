using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Represents job salary information
    /// </summary>
    public class JobSalary
    {
        /// <summary>
        /// Minimum salary value
        /// </summary>
        public double? MinValue { get; set; }

        /// <summary>
        /// Maximum salary value
        /// </summary>
        public double? MaxValue { get; set; }

        /// <summary>
        /// Currency code (e.g., USD, GBP)
        /// </summary>
        public string? Currency { get; set; }

        /// <summary>
        /// Salary period (e.g., "Annual", "Hourly")
        /// </summary>
        public string? Period { get; set; }

        /// <summary>
        /// Free-text description of salary
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Creates a JobSalary from an Azure JobSalary model
        /// </summary>
        public static JobSalary? FromJobSalary(AzureJobSalary? salary)
        {
            if (salary == null)
            {
                return null;
            }

            return new JobSalary
            {
                MinValue = salary.MinValue,
                MaxValue = salary.MaxValue,
                Currency = salary.Currency,
                Period = salary.Period,
                Description = salary.Description
            };
        }
    }
}
