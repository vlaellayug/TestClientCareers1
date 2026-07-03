using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Represents a job search result with flexible field display
    /// </summary>
    public class JobResult
    {
        /// <summary>
        /// Job ID (always present)
        /// </summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Job title (always present)
        /// </summary>
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Job URL - culture-specific (always present)
        /// </summary>
        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Dynamic fields - all other job properties
        /// These are "flattened" in JSON serialization (not nested under a "fields" key)
        /// </summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> Fields { get; set; } = new();

        /// <summary>
        /// Creates a JobResult from an AzureJobResult with flexible display configuration
        /// </summary>
        /// <param name="job">The Azure job result</param>
        /// <param name="culture">Culture for URL selection</param>
        /// <param name="displayFields">List of fields to include and how to format them</param>
        public static JobResult FromAzureJobResult(AzureJobResult job, string? culture, List<FieldDisplayConfig> displayFields)
        {
            var result = new JobResult
            {
                Id = job.Id,
                Title = job.Title,
                Url = job.Url(culture),
                Fields = new Dictionary<string, JsonElement>()
            };

            // Only include fields specified in display config
            foreach (var fieldConfig in displayFields)
            {
                var value = GetFormattedValue(job, fieldConfig);

                if (value != null)
                {
                    result.Fields[fieldConfig.Field] = JsonSerializer.SerializeToElement(value);
                }
            }

            return result;
        }

        /// <summary>
        /// Gets the field value, with backend formatting applied where appropriate
        /// </summary>
        private static object? GetFormattedValue(AzureJobResult job, FieldDisplayConfig fieldConfig)
        {
            return fieldConfig.Field.ToLowerInvariant() switch
            {
                // Backend formats arrays to strings
                "locations" => FormatLocations(job.Locations),
                "teams" => FormatTeams(job.Teams),

                // Dates - pass through as DateTime (serialized as ISO string)
                "displaydate" => job.DisplayDate,
                "updatedate" => job.UpdateDate,

                // Strings - pass through as-is
                "reference" => job.Reference,
                "contracttype" => job.ContractType,
                "workpattern" => job.WorkPattern,
                "employmenttype" => job.EmploymentType,
                "company" => job.Company,
                "experiencelevel" => job.ExperienceLevel,

                // Boolean
                "remote" => job.Remote,

                // Custom fields via reflection
                _ => GetCustomFieldValue(job, fieldConfig.Field)
            };
        }

        /// <summary>
        /// Formats location array to display string
        /// Uses existing business logic from AzureJobResult
        /// </summary>
        private static string? FormatLocations(AzureJobLocation[] locations)
        {
            if (locations == null || locations.Length == 0) return null;
            return AzureJobResult.GetLocationDisplay(locations, 2);
        }

        /// <summary>
        /// Formats team array to display string
        /// Uses existing business logic from AzureJobResult
        /// </summary>
        private static string? FormatTeams(AzureJobTeam[] teams)
        {
            if (teams == null || teams.Length == 0) return null;
            return AzureJobResult.GetTeamDisplay(teams, 2);
        }

        /// <summary>
        /// Gets custom field value via reflection (for client-specific fields)
        /// </summary>
        private static object? GetCustomFieldValue(AzureJobResult job, string fieldName)
        {
            var propInfo = typeof(AzureJobResult).GetProperty(
                fieldName,
                BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

            return propInfo?.GetValue(job);
        }
    }
}
