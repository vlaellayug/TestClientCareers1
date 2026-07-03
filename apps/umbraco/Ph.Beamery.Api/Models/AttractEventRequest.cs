using System.Text.Json.Serialization;

namespace Ph.Beamery.Api.Models
{
    /// <summary>
    /// Request model for searching Beamery Attract Events via <c>/attractEvents/search</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each filter uses an operator-based approach where <c>Op</c> specifies the comparison type
    /// (EQ, GTE, LTE, ANY, FULL_TEXT_PREFIX, FIND) and <c>Value</c> contains the comparison value.
    /// </para>
    /// </remarks>
    /// <seealso href="https://frontier.beamery.com/swagger-ui/#operation--attractEvents-search-post">API Reference</seealso>
    public class AttractEventRequest
    {
        /// <summary>Array of filter criteria. Multiple items are combined with AND logic.</summary>
        [JsonPropertyName("data")]
        public Datum[]? Data { get; set; }

        /// <summary>Maximum number of results to return (page size).</summary>
        [JsonPropertyName("limit")]
        public int Limit { get; set; }

        /// <summary>Number of results to skip for pagination.</summary>
        [JsonPropertyName("skip")]
        public int Skip { get; set; }

        /// <summary>Sort direction: "asc" or "desc".</summary>
        [JsonPropertyName("sortDir")]
        public string? SortDir { get; set; }

        /// <summary>Field ID to sort by (e.g., "name", "start/timestamp").</summary>
        [JsonPropertyName("sortFieldId")]
        public string? SortFieldId { get; set; }
    }

    /// <summary>
    /// Container for filter criteria in an event search request.
    /// </summary>
    /// <remarks>
    /// All non-null filter properties are combined with AND logic. Set only the filters you need.
    /// </remarks>
    public class Datum
    {
        [JsonPropertyName("FULL_TEXT_PREFIX")]
        public FullTextPrefix? FullTextPrefix { get; set; }
        [JsonPropertyName("createdAt")]
        public Createdat? CreatedAt { get; set; }
        [JsonPropertyName("customFields")]
        public Customfields? Customfields { get; set; }
        [JsonPropertyName("deletedAt")]
        public Deletedat? DeletedAt { get; set; }
        [JsonPropertyName("end/timestamp")]
        public EndTimestamp? Endtimestamp { get; set; }
        [JsonPropertyName("location/city")]
        public LocationCity? Locationcity { get; set; }
        [JsonPropertyName("location/county")]
        public LocationCounty? LocationCounty { get; set; }
        [JsonPropertyName("location/country")]
        public LocationCountry? LocationCountry { get; set; }
        [JsonPropertyName("locationType")]
        public LocationType? LocationType { get; set; }
        [JsonPropertyName("owner/id")]
        public OwnerId? Ownerid { get; set; }
        [JsonPropertyName("start/timestamp")]
        public StartTimestamp? Starttimestamp { get; set; }
        [JsonPropertyName("type")]
        public Type? Type { get; set; }
        [JsonPropertyName("updatedAt")]
        public Updatedat? UpdatedAt { get; set; }
    }

    /// <summary>
    /// Full-text prefix search filter. Use Op="FULL_TEXT_PREFIX" with a lowercase search term.
    /// </summary>
    public class FullTextPrefix
    {
        /// <summary>Operator - use "FULL_TEXT_PREFIX" for prefix matching.</summary>
        [JsonPropertyName("op")]
        public string? Op { get; set; }

        /// <summary>Search term (should be lowercase).</summary>
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    /// <summary>Filter by event creation timestamp.</summary>
    public class Createdat
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public DateTime Value { get; set; }
    }

    /// <summary>Filter by event deletion timestamp.</summary>
    public class Deletedat
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public DateTime Value { get; set; }
    }

    /// <summary>Filter by event end timestamp. Common ops: GTE (after), LTE (before).</summary>
    public class EndTimestamp
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public DateTimeOffset Value { get; set; }
    }

    /// <summary>Filter by event city.</summary>
    public class LocationCity
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }
    /// <summary>Filter by event county/region.</summary>
    public class LocationCounty
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    /// <summary>Filter by event country.</summary>
    public class LocationCountry
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    /// <summary>Filter by location type: "virtual", "physical", or "virtual_physical".</summary>
    public class LocationType
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    /// <summary>Filter by event owner ID.</summary>
    public class OwnerId
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public OValue[]? Value { get; set; }
    }

    public class OValue
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    /// <summary>Filter by event start timestamp. Common ops: GTE (on or after), LTE (on or before).</summary>
    public class StartTimestamp
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public DateTime Value { get; set; }
    }

    /// <summary>
    /// Filter by event type. Use Op="ANY" with an array of type values.
    /// </summary>
    /// <remarks>
    /// Event types include: openDay, campus, careerFair, conference, hackathon, meetup, networking, webinar, other.
    /// </remarks>
    public class Type
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public Value1[]? Value { get; set; }
    }

    /// <summary>Individual type value within an ANY filter.</summary>
    public class Value1
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }

        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    public class Updatedat
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }

        [JsonPropertyName("value")]
        public DateTime Value { get; set; }
    }


    public class Rootobject
    {
        [JsonPropertyName("customFields")]
        public Customfields? CustomFields { get; set; }
    }

    /// <summary>
    /// Filter by custom field values. Use Op="FIND" to search within the custom fields array.
    /// </summary>
    /// <remarks>
    /// Custom fields filtering uses nested criteria to match field ID and selected option IDs.
    /// </remarks>
    public class Customfields
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public Value? Value { get; set; }
    }

    /// <summary>Custom field filter criteria containing field ID and option matching.</summary>
    public class Value
    {
        /// <summary>The custom field ID to filter on.</summary>
        [JsonPropertyName("id")]
        public ValueId? Id { get; set; }

        /// <summary>The option IDs to match within the custom field.</summary>
        [JsonPropertyName("optionIds")]
        public Optionids? OptionIds { get; set; }
    }

    public class ValueId
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    public class Optionids
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public OptionIdsValue? Value { get; set; }
    }

    public class OptionIdsValue
    {
        [JsonPropertyName("id")]
        public Id1? Id { get; set; }
    }

    public class Id1
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    public class ValueValue
    {
        [JsonPropertyName("op")]
        public string? Op { get; set; }
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }
}