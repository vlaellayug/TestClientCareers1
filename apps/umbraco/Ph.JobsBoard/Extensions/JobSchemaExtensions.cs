using Ph.Jobs.Contracts;
using Ph.JobsBoard.Content;

namespace Ph.JobsBoard.Extensions
{
    /// <summary>
    /// Job board extension methods for various classes wrapped in the assembly.
    /// </summary>
    public static class JobSchemaExtensions
    {
        private static readonly Dictionary<string, string> CurrenciesMap = new()
        {
            { "en-GB", "GBP" },
            { "en-US", "USD" },
            { "en-CA", "CAN" },
            { "zh-hk", "HKD" },
            { "zh-cn", "CNY" },
            { "es-ES", "EUR" },
            { "fr-FR", "EUR" },
        };

        /// <summary>
        /// Maps the contract type name to a version suitable for Google schema data 
        /// See https://developers.google.com/search/docs/data-types/job-postings
        /// </summary>
        /// <param name="job">The job</param>
        /// <returns>The equivalent schema value</returns>
        /// <remarks>Extend and tailor this to match client requirements</remarks>
        public static string ToContractTypeSchemaValue(this JobDetail job)
        {
            if (string.IsNullOrEmpty(job.ContractType))
            {
                return "OTHER";
            }

            return job.ContractType switch
            {
                _ when job.ContractType.InvariantContains("full") || job.ContractType.InvariantContains("Permanent") => "FULL_TIME",
                _ when job.ContractType.InvariantContains("part") => "PART_TIME",
                _ when job.ContractType.InvariantContains("per diem") => "PER_DIEM",
                _ when job.ContractType.InvariantContains("contract") => "CONTRACTOR",
                _ when job.ContractType.InvariantContains("temp") => "TEMPORARY",
                _ when job.ContractType.InvariantContains("volunt") => "VOLUNTEER",
                _ when job.ContractType.InvariantContains("intern") => "INTERN",
                _ => "OTHER",
            };
        }

        /// <summary>
        /// Converts a salary payment period to the equivalent Google schema period value
        /// </summary>
        /// <param name="salary">The salary</param>
        /// <param name="defaultPeriod">The default period when there is no match</param>
        /// <returns>A salary period such as YEAR</returns>
        public static string ToSalaryPeriodSchema(this AzureJobSalary salary, string defaultPeriod = "YEAR")
        {
            if (string.IsNullOrEmpty(salary.Period))
            {
                return defaultPeriod;
            }

            return salary.Period switch
            {
                _ when salary.Period.InvariantContains("annual") => "YEAR",
                _ when salary.Period.InvariantContains("year") => "YEAR",
                _ when salary.Period.InvariantContains("month") => "MONTH",
                _ when salary.Period.InvariantContains("day") => "DAY",
                _ when salary.Period.InvariantContains("daily") => "DAY",
                _ => defaultPeriod
            };
        }

        /// <summary>
        /// Converts a salary currency value to the equivalent Google schema currency code
        /// </summary>
        /// <param name="salary">The salary</param>
        /// <param name="defaultCurrency">The default currency code when there is no match</param>
        /// <returns>A currency code such as USD</returns>
        public static string ToSalaryCurrency(this AzureJobSalary salary, string defaultCurrency = "USD")
        {
            if (string.IsNullOrEmpty(salary.Currency))
            {
                return defaultCurrency;
            }

            salary.Currency = salary.Currency.ToUpperInvariant().Trim();

            if (salary.Currency.Length == 3)
            {
                return salary.Currency;
            }

            return salary.Currency switch
            {
                "$" => "USD",
                "£" => "GBP",
                "€" => "EUR",
                _ => defaultCurrency
            };
        }

        public static string CurrencyIso(string culture, string fallback = "USD")
        {
            if (CurrenciesMap.TryGetValue(culture, out string? currency))
            {
                return currency;
            }
            else
            {
                return fallback;
            }
        }
    }
}