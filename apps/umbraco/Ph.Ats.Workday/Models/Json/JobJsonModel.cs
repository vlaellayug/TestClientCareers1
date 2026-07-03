using System.Text.Json.Serialization;

namespace Ph.Ats.Workday.Models.Json
{
    /// <summary>
    /// Represents the raw collection of job vacancies returned from the Workday report
    /// </summary>
    public class JsonReportData
    {
        [JsonPropertyName("Report_Entry")]
        public ReportEntry[] ReportEntries { get; set; } = [];
    }

    /// <summary>
    /// Represents an individual Workday job vacancy
    /// </summary>
    public class ReportEntry
    {
        [JsonPropertyName("primaryLocation")]
        public string Primarylocation { get; set; } = string.Empty;

        [JsonPropertyName("locationCountry")]
        public string LocationCountry { get; set; } = string.Empty;

        [JsonPropertyName("JobType")]
        public string JobType { get; set; } = string.Empty;

        [JsonPropertyName("Job_Function")]
        public string Job_Function { get; set; } = string.Empty;

        [JsonPropertyName("applyURL")]
        public string ApplyURL { get; set; } = string.Empty;

        [JsonPropertyName("Job_Posting_Start_Date")]
        public string JobPostingStartDate { get; set; } = string.Empty;

        [JsonPropertyName("jobDescription")]
        public string JobDescription { get; set; } = string.Empty;

        [JsonPropertyName("locations ")]
        public string Locations { get; set; } = string.Empty;

        [JsonPropertyName("JobTitle")]
        public string JobTitle { get; set; } = string.Empty;

        [JsonPropertyName("JobID")]
        public string JobID { get; set; } = string.Empty;

        [JsonPropertyName("endDate")]
        public string EndDate { get; set; } = string.Empty;
    }
}
