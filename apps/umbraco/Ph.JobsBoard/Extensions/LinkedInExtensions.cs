using Ph.BasePackage.Helpers;
using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Extensions
{
    /// <summary>
    /// These all do "best guess" conversions based on common values and might need tweaking based on what actual data we get from ATS
    /// </summary>
    public static class LinkedInExtensions
    {
        // Define mappings as static data ---

        private static readonly IReadOnlyList<(string keyword, string linkedInValue)> JobTypeMappings = new List<(string, string)>
        {
            ("Full", "FULL_TIME"), ("Permanent", "FULL_TIME"),
            ("Part", "PART_TIME"),
            ("Contract", "CONTRACT"),
            ("Volunt", "VOLUNTEER"),
            ("Intern", "INTERNSHIP"), ("Work Experience", "INTERNSHIP")
        }.AsReadOnly();

        private static readonly IReadOnlyList<(string keyword, string linkedInValue)> WorkplaceTypeMappings = new List<(string, string)>
        {
            ("Hybrid", "Hybrid"),
            ("Remote", "Remote")
        }.AsReadOnly();

        private static readonly IReadOnlyList<(string keyword, string linkedInValue)> SalaryPeriodMappings = new List<(string, string)>
        {
            ("annual", "YEARLY"), ("year", "YEARLY"),
            ("month", "MONTHLY"),
            ("hour", "HOURLY"),
            ("day", "DAILY"), ("daily", "DAILY")
        }.AsReadOnly();

        private static readonly IReadOnlyList<(string keyword, string linkedInValue)> ExperienceLevelMappings = new List<(string, string)>
        {
            ("Director", "DIRECTOR"),
            ("Executive", "EXECUTIVE"), ("Exec", "EXECUTIVE"),
            ("Intern", "INTERNSHIP"),
            ("Associate", "ASSOCIATE"),
            ("Senior", "MID_SENIOR_LEVEL"), ("Mid", "MID_SENIOR_LEVEL"),
            ("Entry", "ENTRY_LEVEL"),
            ("Not Applicable", "NOT_APPLICABLE"), ("N/A", "NOT_APPLICABLE")
        }.AsReadOnly();

        public static string ToLinkedInJobType(this AzureJob job) => ToLinkedInJobType(job.ContractType ?? job.EmploymentType);

        /// <summary>
        /// Maps the job contract type to the LinkedIn feed job type
        /// </summary>
        /// <remarks>See https://learn.microsoft.com/en-us/linkedin/shared/references/reference-tables/job-type-codes</remarks>
        public static string ToLinkedInJobType(string? contractType)
        {
            if (string.IsNullOrEmpty(contractType)) return string.Empty;
            return JobTypeMappings.FirstOrDefault(m => contractType.Contains(m.keyword, StringComparison.OrdinalIgnoreCase)).linkedInValue ?? string.Empty;
        }

        public static string ToLinkedInCountryCode(this AzureJob job) => ToLinkedInCountryCode(job.PrimaryLocation?.Country);

        /// <summary>
        /// Maps the job country to the LinkedIn feed country code
        /// Doesn't do everything, so you may need to customise, but it's a start...
        /// </summary>
        /// <remarks>
        /// https://learn.microsoft.com/en-us/linkedin/shared/references/reference-tables/country-codes
        /// </remarks>
        public static string ToLinkedInCountryCode(string? country)
        {
            return LocationHelper.ToTwoLetterCountryCode(country).ToUpperInvariant();
        }

        public static string ToLinkedInWorkplaceType(this AzureJob job) => ToLinkedInWorkplaceType(job.WorkPattern);

        /// <summary>
        /// Maps the working pattern to the LinekdIn workplace type eg. Hybrid, Remote etc.
        /// </summary>
        /// <remarks>
        /// See https://learn.microsoft.com/en-us/linkedin/talent/job-postings/xml-feeds-development-guide#remote-and-workplace-type-fields
        /// </remarks>
        public static string ToLinkedInWorkplaceType(string? workPattern, string defaultValue = "")
        {
            if (string.IsNullOrEmpty(workPattern)) return defaultValue;
            return WorkplaceTypeMappings.FirstOrDefault(m => workPattern.Contains(m.keyword, StringComparison.OrdinalIgnoreCase)).linkedInValue ?? "On-site";
        }

        /// <summary>
        /// Converts the salary period to a linked in salary period
        /// </summary>
        /// <param name="salary">The job salary</param>
        public static string ToLinkedInSalaryPeriod(this AzureJobSalary salary, string defaultValue = "YEARLY")
        {
            if (string.IsNullOrEmpty(salary?.Period)) return defaultValue;
            return SalaryPeriodMappings.FirstOrDefault(m => salary.Period.InvariantContains(m.keyword)).linkedInValue ?? defaultValue;
        }

        public static string ToLinkedInExperienceLevel(this AzureJob job, string defaultValue = "") => ToLinkedInExperienceLevel(job.ExperienceLevel, defaultValue);

        public static string ToLinkedInExperienceLevel(string? experienceLevel, string defaultValue = "")
        {
            if (string.IsNullOrEmpty(experienceLevel)) return defaultValue;
            return ExperienceLevelMappings.FirstOrDefault(m => experienceLevel.Contains(m.keyword, StringComparison.OrdinalIgnoreCase)).linkedInValue ?? defaultValue;
        }
    }
}