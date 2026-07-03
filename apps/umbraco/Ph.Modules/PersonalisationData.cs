using System.Collections.Concurrent;
using System.Text.Json.Serialization;

namespace Ph.Modules
{
    /// <summary>
    /// Represents a collection of data used for personalising a candidate's experience
    /// </summary>
    public sealed class PersonalisationData
    {
        public PersonalisationData()
        {
            this.ViewedLocationIds ??= new ConcurrentDictionary<int, int>();
            this.ViewedTeamIds ??= new ConcurrentDictionary<int, int>();
            this.ViewJobIds ??= new ConcurrentDictionary<string, int>();
            this.LastWriteDateTime = DateTime.Now;
        }

        /// <summary>
        /// Get or set the unique visitor Identifier (this isn't serialised)
        /// </summary>
        [JsonIgnore]
        public string? VisitorId { get; set; }

        /// <summary>
        /// Gets whether a unique ID has been set
        /// </summary>
        [JsonIgnore]
        public bool HasVisitorId => !string.IsNullOrEmpty(this.VisitorId);

        /// <summary>
        /// Get or set the location page Ids that have been viewed along with how many times
        /// </summary>
        [JsonPropertyName("l")]
        public ConcurrentDictionary<int, int> ViewedLocationIds { get; set; }

        /// <summary>
        /// Gets whether any locations have been viewed
        /// </summary>
        public bool HasViewedLocations()
        {
            return this.ViewedLocationIds != null && !ViewedLocationIds.IsEmpty;
        }

        /// <summary>
        /// Gets the top N viewed Location IDs in order
        /// </summary>
        /// <param name="max">The maximum to return</param>
        public IEnumerable<int> GetTopViewLocationIds(int max)
        {
            if (!HasViewedLocations())
            {
                return [];
            }

            return ViewedLocationIds.OrderByDescending(x => x.Value).ThenByDescending(x => x.Key).Take(max).Select(x => x.Key);
        }

        /// <summary>
        /// Get or set the team page Ids that have been viewed along with how many times
        /// </summary>
        [JsonPropertyName("t")]
        public ConcurrentDictionary<int, int> ViewedTeamIds { get; set; }

        /// <summary>
        /// Gets whether any teams have been viewed
        /// </summary>
        public bool HasViewedTeams()
        {
            return this.ViewedTeamIds != null && !this.ViewedTeamIds.IsEmpty;
        }

        /// <summary>
        /// Gets the top N viewed Team IDs in order
        /// </summary>
        /// <param name="max">The maximum to return</param>
        public IEnumerable<int> GetTopViewTeamIds(int max)
        {
            if (!HasViewedTeams())
            {
                return [];
            }

            return ViewedTeamIds.OrderByDescending(x => x.Value).ThenByDescending(x => x.Key).Take(max).Select(x => x.Key);
        }

        /// <summary>
        /// Get or set the job Ids that have been viewed
        /// </summary>
        [JsonPropertyName("j")]
        public ConcurrentDictionary<string, int> ViewJobIds { get; set; }

        /// <summary>
        /// Gets whether any jobs have been viewed
        /// </summary>
        public bool HasViewedJobs => this.ViewJobIds != null && !this.ViewJobIds.IsEmpty;

        /// <summary>
        /// Gets the most frequently viewed jobs then the last view jobs up to a given maximum
        /// </summary>
        /// <param name="max">The max amount to take</param>
        /// <returns>A list of job Ids</returns>
        public IEnumerable<string> GetTopViewJobIds(int max)
        {
            if (!HasViewedJobs)
            {
                return [];
            }

            return ViewJobIds.OrderByDescending(x => x.Value).ThenByDescending(x => x.Key).Take(max).Select(x => x.Key);
        }

        /// <summary>
        /// Get or set the datetime the data was last persisted to a cookie
        /// </summary>
        [JsonIgnore]
        public DateTime LastWriteDateTime { get; set; }

        /// <summary>
        /// Gets whether any personalisation data has been stored
        /// </summary>
        /// <returns>True if it has; otherwise false</returns>
        public bool HasData()
        {
            return this.ViewedLocationIds.IsEmpty || this.ViewedTeamIds.IsEmpty || this.HasViewedJobs;
        }
    }
}
