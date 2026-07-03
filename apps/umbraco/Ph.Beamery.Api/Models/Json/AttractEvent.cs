using System.Text.Json.Serialization;

namespace Ph.Beamery.Api.Models.Json
{
    /// <summary>
    /// Represents a single Beamery Attract Event from the API.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This DTO maps directly to the JSON response from Beamery's Attract Events API.
    /// Events include scheduling info, location details, custom fields, and related entities.
    /// </para>
    /// <para>
    /// Key properties for filtering/display:
    /// </para>
    /// <list type="bullet">
    ///   <item><description><see cref="Name"/>, <see cref="Description"/> - Event details</description></item>
    ///   <item><description><see cref="Start"/>, <see cref="End"/> - Scheduling</description></item>
    ///   <item><description><see cref="Location"/>, <see cref="LocationType"/> - Where (physical/virtual)</description></item>
    ///   <item><description><see cref="Type"/> - Event category (careerFair, webinar, etc.)</description></item>
    ///   <item><description><see cref="Relations"/> - Publication status (flowReg, page, flowCheckIn)</description></item>
    /// </list>
    /// </remarks>
    public class AttractEvent
    {
        [JsonPropertyName("cancelledAt")]
        public string? CancelledAt { get; set; }
        [JsonPropertyName("cancelledBy")]
        public string? CancelledBy { get; set; }
        [JsonPropertyName("companyId")]
        public string? CompanyId { get; set; }
        [JsonPropertyName("createdAt")]
        public string? CreatedAt { get; set; }
        [JsonPropertyName("createdBy")]
        public string? CreatedBy { get; set; }
        [JsonPropertyName("customFields")]
        public Customfield[]? CustomFields { get; set; }
        [JsonPropertyName("deletedAt")]
        public string? DeletedAt { get; set; }
        [JsonPropertyName("deletedBy")]
        public string? DeletedBy { get; set; }
        [JsonPropertyName("description")]
        public string? Description { get; set; }
        [JsonPropertyName("end")]
        public End? End { get; set; }
        [JsonPropertyName("start")]
        public Start? Start { get; set; }
        [JsonPropertyName("timezone")]
        public Timezone? Timezone { get; set; }
        [JsonPropertyName("id")]
        public string? Id { get; set; }
        [JsonPropertyName("image")]
        public Image? Image { get; set; }
        [JsonPropertyName("location")]
        public EventLocation? Location { get; set; }
        [JsonPropertyName("locationType")]
        public string? LocationType { get; set; }
        [JsonPropertyName("locationUrl")]
        public string? LocationUrl { get; set; }
        [JsonPropertyName("metrics")]
        public AttractEventMetrics? Metrics { get; set; }
        [JsonPropertyName("name")]
        public string? Name { get; set; }
        [JsonPropertyName("owner")]
        public Owner? Owner { get; set; }
        [JsonPropertyName("relations")]
        public Relations? Relations { get; set; }
        [JsonPropertyName("type")]
        public string? Type { get; set; }
    }

    /// <summary>Event end date/time in multiple formats.</summary>
    public class End
    {
        /// <summary>Date portion (e.g., "2024-03-15").</summary>
        [JsonPropertyName("date")]
        public string? Date { get; set; }

        /// <summary>Time portion (e.g., "14:00").</summary>
        [JsonPropertyName("time")]
        public string? Time { get; set; }

        /// <summary>ISO 8601 timestamp combining date and time.</summary>
        [JsonPropertyName("timestamp")]
        public string? Timestamp { get; set; }
    }

    /// <summary>Event start date/time in multiple formats.</summary>
    public class Start
    {
        /// <summary>Date portion (e.g., "2024-03-15").</summary>
        [JsonPropertyName("date")]
        public string? Date { get; set; }

        /// <summary>Time portion (e.g., "09:00").</summary>
        [JsonPropertyName("time")]
        public string? Time { get; set; }

        /// <summary>ISO 8601 timestamp combining date and time.</summary>
        [JsonPropertyName("timestamp")]
        public string? Timestamp { get; set; }
    }

    /// <summary>Event banner/hero image.</summary>
    public class Image
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        /// <summary>URL to the image asset.</summary>
        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }

    /// <summary>Event owner/creator information.</summary>
    public class Owner
    {
        [JsonPropertyName("firstName")]
        public string? FirstName { get; set; }
        [JsonPropertyName("fullName")]
        public string? FullName { get; set; }
        [JsonPropertyName("id")]
        public string? Id { get; set; }
        [JsonPropertyName("lastName")]
        public string? LastName { get; set; }
    }

    /// <summary>
    /// Related Beamery entities for the event (registration flows, landing pages, pools).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Events are considered "published" when at least one of FlowReg, FlowCheckIn, or Page
    /// has a Status of "published". This is used for filtering visible events.
    /// </para>
    /// </remarks>
    public class Relations
    {
        /// <summary>Check-in flow for on-site attendance tracking.</summary>
        [JsonPropertyName("flowCheckIn")]
        public Flowcheckin? FlowCheckIn { get; set; }

        /// <summary>Registration flow for event sign-ups.</summary>
        [JsonPropertyName("flowReg")]
        public Flowreg? FlowReg { get; set; }

        /// <summary>Landing page for the event.</summary>
        [JsonPropertyName("page")]
        public Page? Page { get; set; }

        /// <summary>Talent pool associated with the event.</summary>
        [JsonPropertyName("pool")]
        public Pool? Pool { get; set; }
    }

    /// <summary>Check-in flow for tracking on-site event attendance.</summary>
    public class Flowcheckin
    {
        /// <summary>URL to edit the flow in Beamery builder.</summary>
        [JsonPropertyName("builderUrl")]
        public string? BuilderUrl { get; set; }
        [JsonPropertyName("id")]
        public string? Id { get; set; }
        [JsonPropertyName("metrics")]
        public Metrics1? Metrics { get; set; }

        /// <summary>Public-facing URL for attendee check-in.</summary>
        [JsonPropertyName("publicUrl")]
        public string? PublicUrl { get; set; }

        /// <summary>Publication status: "published" or "draft".</summary>
        [JsonPropertyName("status")]
        public string? Status { get; set; }
    }

    /// <summary>Check-in metrics.</summary>
    public class Metrics1
    {
        [JsonPropertyName("total")]
        public string? Total { get; set; }
    }

    /// <summary>Registration flow for event sign-ups.</summary>
    public class Flowreg
    {
        /// <summary>URL to edit the flow in Beamery builder.</summary>
        [JsonPropertyName("builderUrl")]
        public string? BuilderUrl { get; set; }
        [JsonPropertyName("id")]
        public string? Id { get; set; }
        [JsonPropertyName("metrics")]
        public Metrics2? Metrics { get; set; }

        /// <summary>Public-facing URL for event registration.</summary>
        [JsonPropertyName("publicUrl")]
        public string? PublicUrl { get; set; }

        /// <summary>Publication status: "published" or "draft".</summary>
        [JsonPropertyName("status")]
        public string? Status { get; set; }
    }

    /// <summary>Registration metrics.</summary>
    public class Metrics2
    {
        [JsonPropertyName("total")]
        public string? Total { get; set; }
    }

    /// <summary>Landing page for the event.</summary>
    public class Page
    {
        /// <summary>URL to edit the page in Beamery builder.</summary>
        [JsonPropertyName("builderUrl")]
        public string? BuilderUrl { get; set; }
        [JsonPropertyName("id")]
        public string? Id { get; set; }
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        /// <summary>Public-facing URL to the event landing page.</summary>
        [JsonPropertyName("publicUrl")]
        public string? PublicUrl { get; set; }
        [JsonPropertyName("slug")]
        public string? Slug { get; set; }

        /// <summary>Publication status: "published" or "draft".</summary>
        [JsonPropertyName("status")]
        public string? Status { get; set; }
    }

    /// <summary>Talent pool associated with the event for candidate tracking.</summary>
    public class Pool
    {
        [JsonPropertyName("builderUrl")]
        public string? BuilderUrl { get; set; }
        [JsonPropertyName("id")]
        public string? Id { get; set; }
    }

    /// <summary>
    /// Custom field value on an event. Used for client-specific categorization and filtering.
    /// </summary>
    /// <remarks>
    /// Common custom fields include "Event Category" and "Event Focus" for filtering events
    /// by business-specific criteria.
    /// </remarks>
    public class Customfield
    {
        [JsonPropertyName("createdAt")]
        public string? CreatedAt { get; set; }
        [JsonPropertyName("createdBy")]
        public string? CreatedBy { get; set; }

        /// <summary>Unique identifier for this custom field definition.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        /// <summary>Display name of the custom field (e.g., "Event Category").</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        /// <summary>Selected option IDs for multi-select fields.</summary>
        [JsonPropertyName("optionIds")]
        public Optionid[]? OptionIds { get; set; }

        /// <summary>Available options with labels for the field.</summary>
        [JsonPropertyName("options")]
        public Option[]? Options { get; set; }
        [JsonPropertyName("required")]
        public bool Required { get; set; }

        /// <summary>Field type (e.g., "select", "text", "date").</summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; }
        [JsonPropertyName("updatedAt")]
        public string? UpdatedAt { get; set; }
        [JsonPropertyName("updatedBy")]
        public string? UpdatedBy { get; set; }

        /// <summary>The field value for simple text/date fields.</summary>
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    /// <summary>Reference to a selected option in a custom field.</summary>
    public class Optionid
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }
    }

    /// <summary>Custom field option with display label.</summary>
    public class Option
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        /// <summary>Human-readable label for the option.</summary>
        [JsonPropertyName("label")]
        public string? Label { get; set; }
    }

    /// <summary>Physical location details for an event venue.</summary>
    public class EventLocation
    {
        /// <summary>Street address.</summary>
        [JsonPropertyName("address")]
        public string? Address { get; set; }
        [JsonPropertyName("city")]
        public string? City { get; set; }
        [JsonPropertyName("country")]
        public string? Country { get; set; }

        /// <summary>County/region/state within the country. Used for location filtering.</summary>
        [JsonPropertyName("county")]
        public string? County { get; set; }

        /// <summary>Geographic coordinates for mapping.</summary>
        [JsonPropertyName("geoPoint")]
        public Geopoint? GeoPoint { get; set; }

        /// <summary>Venue name.</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; }
        [JsonPropertyName("postcode")]
        public string? Postcode { get; set; }
    }

    /// <summary>Geographic coordinates.</summary>
    public class Geopoint
    {
        /// <summary>Latitude coordinate.</summary>
        [JsonPropertyName("lat")]
        public float Lat { get; set; }

        /// <summary>Longitude coordinate.</summary>
        [JsonPropertyName("lon")]
        public float Lon { get; set; }
    }

    /// <summary>Timezone information for the event.</summary>
    public class Timezone
    {
        /// <summary>IANA timezone identifier (e.g., "America/New_York").</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        /// <summary>Display name for the timezone.</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        /// <summary>Timezone identifier used by Beamery (e.g., "US/Eastern").</summary>
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

}