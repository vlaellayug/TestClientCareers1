using System.Text.Json.Serialization;
using Azure.Core.Serialization;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Microsoft.Spatial;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Represents the most common basic fields for a vacancy. See <see cref="AzureJob"/> for all fields.
    /// This is what you would normally return in search results and related vacancies etc.
    /// </summary>
    public class AzureJobResult : AzureJobBase
    {
        private string? _teamDisplay;
        private string? _locationDisplay;

        /// <summary>
        /// Gets or sets the Spanish language version of the job title.
        /// Searchable with the Spanish analyzer for proper stemming and tokenisation —
        /// kept as a dedicated suffixed property because <see cref="LocalizedFields"/> uses
        /// a single default analyzer and would lose per-language search quality.
        /// Sites that need additional searchable cultures (e.g. <c>Title_De</c>) declare
        /// suffixed properties on a derived model; they are resolved automatically by
        /// <see cref="Extensions.AzureJobCultureExtensions"/>.
        /// </summary>
        /// <remarks>This should be removed if not needed before index creation</remarks>
        [SearchableField(AnalyzerName = LexicalAnalyzerName.Values.EsMicrosoft)]
        public string Title_Es { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the localised values for any non-searchable filterable fields
        /// (e.g. <c>ContractType</c>, <c>EmploymentType</c>) supplied by the import pipeline.
        /// Empty by default; populated only when a site enables multilingual content.
        /// Searchable display fields (Title, Description) use dedicated suffixed properties
        /// instead so they can carry language-specific analyzers.
        /// See <see cref="MultilingualSearchOptions"/> and <see cref="Extensions.AzureJobCultureExtensions"/>.
        /// </summary>
        /// <remarks>This is safe to leave even when no localisation configured</remarks>
        public AzureJobLocalizedField[] LocalizedFields { get; set; } = [];

        /// <summary>
        /// Gets the job publish date (this should be from the ATS)
        /// </summary>
        [SimpleField(IsSortable = true, IsFilterable = true)]
        public DateTime DisplayDate { get; set; }

        /// <summary>
        /// Gets the date the job was updated (in our index)
        /// </summary>
        [SimpleField]
        public DateTime? UpdateDate { get; set; }

        /// <summary>
        /// Gets the ATS reference (which could be the same as the <see cref="AzureJobBase.Id"/> but this is searchable
        /// </summary>
        [SearchableField()]
        [SimpleField(IsFilterable = true)]
        public string Reference { get; set; } = string.Empty;

        /// <summary>
        /// Gets the teams / categories
        /// </summary>
        public AzureJobTeam[] Teams { get; set; } = [];

        /// <summary>
        /// Gets the primary team / category
        /// </summary>
        [JsonIgnore]
        public AzureJobTeam PrimaryTeam
        {
            get
            {
                if (Teams != null && Teams.Length > 0)
                {
                    return Teams[0];
                }
                else
                {
                    return AzureJobTeam.Empty();
                }
            }
        }

        /// <summary>
        /// Gets the contract type
        /// </summary>
        [SimpleField(IsFilterable = true, IsFacetable = true)]
        public string? ContractType { get; set; }

        /// <summary>
        /// Gets the employment type
        /// </summary>
        [SimpleField(IsFilterable = true, IsFacetable = true)]
        public string? EmploymentType { get; set; }

        /// <summary>
        /// Gets the working pattern eg. Hybrid, Remote
        /// </summary>
        [SimpleField(IsFilterable = true, IsFacetable = true)]
        public string? WorkPattern { get; set; }

        /// <summary>
        /// Gets the level of experience required
        /// </summary>
        [SimpleField(IsFilterable = true, IsFacetable = true)]
        public string? ExperienceLevel { get; set; }

        /// <summary>
        /// Gets the company or brand
        /// </summary>
        [SimpleField(IsFilterable = true, IsFacetable = true)]
        public string? Company { get; set; }

        /// <summary>
        /// Gets the division (e.g., Sales, Operations, Technology)
        /// </summary>
        [SimpleField(IsFilterable = true, IsFacetable = true)]
        public string? Division { get; set; }

        /// <summary>
        /// Gets whether the job is remote
        /// </summary>
        [SimpleField(IsFilterable = true)]
        public bool Remote { get; set; }

        /// <summary>
        /// Gets the list of locations the job is available at
        /// </summary>
        public AzureJobLocation[] Locations { get; set; } = [];

        /// <summary>
        /// Gets the primary location
        /// </summary>
        [JsonIgnore]
        public AzureJobLocation PrimaryLocation
        {
            get
            {
                if (Locations != null && Locations.Length > 0)
                {
                    return Locations[0];
                }
                else
                {
                    return AzureJobLocation.Empty();
                }
            }
        }

        /// <summary>
        /// When using geolocation search this holds the lat/lng of the primary location
        /// </summary>
        /// <remarks>This is used for ordering by distance</remarks>
        [JsonConverter(typeof(MicrosoftSpatialGeoJsonConverter))]
        [SimpleField(IsFilterable = true, IsSortable = true)]
        public GeographyPoint? PrimaryLocationPoint { get; set; }

        /// <summary>
        /// Gets the text to display as the location(s)
        /// </summary>
        [JsonIgnore]
        public string LocationDisplay
        {
            get
            {
                _locationDisplay ??= GetLocationDisplay(this.Locations, 2);
                return _locationDisplay;
            }
        }

        [JsonIgnore]
        public bool HasLocation => !string.IsNullOrEmpty(this.LocationDisplay);

        /// <summary>
        /// Gets the text to display for the team(s)
        /// </summary>
        [JsonIgnore]
        public string TeamDisplay
        {
            get
            {
                _teamDisplay ??= string.Join(", ", this.Teams.Select(t => t.Name));
                return _teamDisplay;
            }
        }

        [JsonIgnore]
        public bool HasTeam => !string.IsNullOrEmpty(this.TeamDisplay);

        /// <summary>
        /// Used to determine if the job has been saved (this is set manually)
        /// </summary>
        [JsonIgnore]
        public bool IsSaved { get; set; }

        /// <summary>
        /// Used to track internal identifier
        /// </summary>
        [JsonIgnore]
        public string InternalName { get; set; } = string.Empty;

        /// <summary>
        /// Simple method to format a location for display
        /// </summary>
        /// <param name="loc">The location to format</param>
        /// <returns>A formatted string</returns>
        public static string GetLocationFormatted(AzureJobLocation loc)
        {
            if (!string.IsNullOrEmpty(loc.City) && !string.IsNullOrEmpty(loc.Country))
            {
                return $"{loc.City}, {loc.Country}";
            }
            else if (!string.IsNullOrEmpty(loc.City))
            {
                return $"{loc.City}";
            }
            else if (!string.IsNullOrEmpty(loc.Region))
            {
                return $"{loc.Region}";
            }
            else
            {
                return loc.Identifier;
            }
        }

        public static string GetLocationDisplay(AzureJobLocation[] locations, int max, string label = "and {number} other locations")
        {
            if (locations.Length > max)
            {
                return string.Join(Delimiter, locations.Take(max).Select(static loc => GetLocationFormatted(loc))) + $" {label.Replace("{number}", (locations.Length - max).ToString())}";
            }
            else
            {
                return string.Join(Delimiter, locations.Take(max).Select(static loc => GetLocationFormatted(loc)));
            }
        }

        /// <summary>
        /// Simple method to format a team for display
        /// </summary>
        /// <param name="team">The team to format</param>
        /// <returns>A formatted string</returns>
        public static string GetTeamFormatted(AzureJobTeam team)
        {
            if (!string.IsNullOrEmpty(team.Name) && !string.IsNullOrEmpty(team.SubTeam))
            {
                return $"{team.Name}, {team.SubTeam}";
            }
            else if (!string.IsNullOrEmpty(team.Name))
            {
                return $"{team.Name}";
            }
            else if (!string.IsNullOrEmpty(team.SubTeam))
            {
                return $"{team.SubTeam}";
            }
            else
            {
                return string.Empty;
            }
        }

        public static string GetTeamDisplay(AzureJobTeam[] teams, int max, string label = "and {number} other teams")
        {
            return JoinTeams(teams, max, label, GetTeamFormatted);
        }

        /// <summary>
        /// Formats the team array to a display string using only the team <see cref="AzureJobTeam.Name"/>,
        /// excluding any sub team. Use <see cref="GetSubTeamDisplay"/> to surface sub teams separately.
        /// </summary>
        public static string GetTeamNameDisplay(AzureJobTeam[] teams, int max, string label = "and {number} other teams")
        {
            return JoinTeams(teams, max, label, static team => team.Name ?? string.Empty);
        }

        /// <summary>
        /// Formats the sub team array to a display string, including only teams that have a sub team.
        /// Returns an empty string when no team has a sub team.
        /// </summary>
        public static string GetSubTeamDisplay(AzureJobTeam[] teams, int max, string label = "and {number} other teams")
        {
            var subTeams = teams.Where(static team => !string.IsNullOrEmpty(team.SubTeam)).ToArray();
            return JoinTeams(subTeams, max, label, static team => team.SubTeam ?? string.Empty);
        }

        private static string JoinTeams(AzureJobTeam[] teams, int max, string label, Func<AzureJobTeam, string> formatter)
        {
            var displayValues = teams
                .Select(formatter)
                .Where(static value => !string.IsNullOrWhiteSpace(value))
                .ToArray();

            var joined = string.Join(Delimiter, displayValues.Take(max));

            if (displayValues.Length > max)
            {
                return joined + $" {label.Replace("{number}", (displayValues.Length - max).ToString())}";
            }

            return joined;
        }

        /// <summary>
        /// Gets the list of field names to pass to the search service for this instance
        /// </summary>
        public static readonly new List<string> FieldNames =
        [
            nameof(Id), nameof(Title), nameof(Urls), nameof(Reference), nameof(Teams), nameof(ContractType), nameof(EmploymentType),
            nameof(WorkPattern), nameof(ExperienceLevel), nameof(Company), nameof(Division), nameof(Remote), nameof(Locations), nameof(DisplayDate)
        ];
    }
}
