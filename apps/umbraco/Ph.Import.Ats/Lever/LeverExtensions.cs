using Ph.Ats.Lever.Models;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Lever
{
    /// <summary>
    /// Extensions for Lever mapping
    /// </summary>
    public static class LeverExtensions
    {
        /// <summary>
        /// Converts a Lever salary to a Job salary
        /// </summary>
        /// <param name="salaryRange">The Lever salary range object</param>
        /// <param name="salaryDescriptionPlain">The plain text salary description</param>
        /// <returns>A job salary if convertible, otherwise null</returns>
        public static AzureJobSalary? ToSalary(this SalaryRange? salaryRange, string? salaryDescriptionPlain)
        {
            if (salaryRange == null)
            {
                return null;
            }

            if (salaryRange.Min == null && salaryRange.Max == null)
            {
                return null;
            }

            if (salaryRange.Min.HasValue && salaryRange.Min.Value <= 0 && salaryRange.Max.HasValue && salaryRange.Max.Value <= 0)
            {
                return null;
            }

            AzureJobSalary salary = new()
            {
                MinValue = salaryRange.Min,
                MaxValue = salaryRange.Max,
                Currency = salaryRange.Currency,
                Period = salaryRange.Interval,
                Description = salaryDescriptionPlain
            };

            return salary;
        }
    }
}
