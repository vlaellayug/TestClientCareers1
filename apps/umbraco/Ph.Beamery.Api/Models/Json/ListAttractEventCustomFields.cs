using System.Text.Json.Serialization;

namespace Ph.Beamery.Api.Models.Json
{
    /// <summary>
    /// Response from the Beamery custom fields endpoint (<c>/attractEvents/customfields</c>).
    /// </summary>
    /// <remarks>
    /// Contains all custom field definitions configured for Attract Events in the Beamery instance.
    /// Used by <see cref="Ph.Modules.Events.Beamery.EventLookupGenerationService"/> to generate
    /// lookup files for each custom field's options.
    /// </remarks>
    public class ListAttractEventCustomFields
    {
        /// <summary>Array of custom field definitions with their available options.</summary>
        [JsonPropertyName("customFields")]
        public Customfield[]? CustomFields { get; set; }

        /// <summary>Total count of custom fields.</summary>
        [JsonPropertyName("total")]
        public int TotalCount { get; set; }
    }
}