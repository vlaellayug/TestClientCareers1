using System.Text.Json.Serialization;
using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Slim job entry for the geo endpoint — title, all URLs, team, location display, posted date,
    /// and per-job location detail (including lat/lng for map rendering).
    /// </summary>
    public sealed class AllJobsGeoItem
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// All culture-keyed URLs. Callers should pick the locale-appropriate URL rather than
        /// relying on a pre-resolved string — required for map popups that need locale-aware links.
        /// </summary>
        [JsonPropertyName("urls")]
        public AzureJobUrl[] Urls { get; set; } = [];

        [JsonPropertyName("teams")]
        public string? Teams { get; set; }

        /// <summary>
        /// Sub teams display string, surfaced separately from <see cref="Teams"/>.
        /// Null when no team has a sub team.
        /// </summary>
        [JsonPropertyName("subTeams")]
        public string? SubTeams { get; set; }

        [JsonPropertyName("locations")]
        public string? Locations { get; set; }

        [JsonPropertyName("displayDate")]
        public DateTime DisplayDate { get; set; }

        /// <summary>
        /// Full location objects for this job including lat/lng coordinates.
        /// Used by map components to place markers and group jobs by physical location.
        /// </summary>
        [JsonPropertyName("locationDetails")]
        public List<AllJobsGeoLocation> LocationDetails { get; set; } = [];

        /// <summary>
        /// Converts an <see cref="AzureJobResult"/> to an <see cref="AllJobsGeoItem"/>, extracting and formatting
        /// </summary>
        /// <param name="job">The Azure job result to convert</param>
        /// <returns>The geo item</returns>
        public static AllJobsGeoItem FromAzureJobResult(AzureJobResult job)
        {
            ArgumentNullException.ThrowIfNull(job);

            var teams = job.Teams ?? [];
            var locations = job.Locations ?? [];
            var teamDisplay = teams.Length > 0 ? AzureJobResult.GetTeamNameDisplay(teams, 2) : null;
            var subTeamDisplay = teams.Length > 0 ? AzureJobResult.GetSubTeamDisplay(teams, 2) : null;

            return new AllJobsGeoItem
            {
                Id = job.Id,
                Title = job.Title,
                Urls = job.Urls ?? [],
                Teams = string.IsNullOrWhiteSpace(teamDisplay) ? null : teamDisplay,
                SubTeams = string.IsNullOrWhiteSpace(subTeamDisplay) ? null : subTeamDisplay,
                Locations = locations.Length > 0
                    ? AzureJobResult.GetLocationDisplay(locations, 2)
                    : null,
                DisplayDate = job.DisplayDate,
                LocationDetails = locations
                    .Select(AllJobsGeoLocation.FromAzureJobLocation)
                    .ToList()
            };
        }
    }
}
