using System.Text.Json.Serialization;

namespace Ph.Ats.Lever.Models
{
    /// <summary>
    /// Represents a job category in Lever
    /// </summary>
    public class LeverCategory
    {
        [JsonPropertyName("department")]
        public string Department { get; set; } = string.Empty;

        [JsonPropertyName("location")]
        public string Location { get; set; } = string.Empty;

        [JsonPropertyName("team")]
        public string Team { get; set; } = string.Empty;

        [JsonPropertyName("commitment")]
        public string Commitment { get; set; } = string.Empty;

        public override string ToString()
        {
            return string.Format("D:{0}, L:{1}, T:{2}, C:{3}", Department, Location, Team, Commitment);
        }
    }
}