using System.Text.Json.Serialization;

namespace Ph.Beamery.Api.Models.Json
{
    /// <summary>
    /// Custom field value for a contact, mapping a field ID to selected values.
    /// </summary>
    public class CustomField
    {
        /// <summary>The custom field definition ID.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Selected values or option IDs for this field.</summary>
        [JsonPropertyName("values")]
        public string[] Values { get; set; } = Array.Empty<string>();
    }

    /// <summary>
    /// Request model for creating or updating a contact in Beamery CRM.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Contacts represent candidates/prospects in Beamery. This model is used when
    /// registering attendees for events or capturing leads from forms.
    /// </para>
    /// <para>
    /// GDPR consent fields (<see cref="GdprConsent"/>, <see cref="GdprConsentDate"/>)
    /// should be populated based on user consent for data processing compliance.
    /// </para>
    /// </remarks>
    public class ContactRequest
    {
        /// <summary>Custom field values to set on the contact.</summary>
        [JsonPropertyName("customFields")]
        public CustomField[] CustomFields { get; set; } = Array.Empty<CustomField>();

        /// <summary>Email addresses for the contact.</summary>
        [JsonPropertyName("emails")]
        public string[] Emails { get; set; } = Array.Empty<string>();

        /// <summary>Contact's first name.</summary>
        [JsonPropertyName("firstName")]
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Contact's last name.</summary>
        [JsonPropertyName("lastName")]
        public string LastName { get; set; } = string.Empty;

        /// <summary>Whether the contact has given GDPR consent for data processing.</summary>
        [JsonPropertyName("gdprConsent")]
        public bool GdprConsent { get; set; }

        /// <summary>ISO 8601 date when GDPR consent was given.</summary>
        [JsonPropertyName("gdprConsentDate")]
        public string GdprConsentDate { get; set; } = string.Empty;

        /// <summary>Contact's geographic location.</summary>
        [JsonPropertyName("location")]
        public Location? Location { get; set; }

        /// <summary>Source tracking for lead attribution.</summary>
        [JsonPropertyName("source")]
        public ContactSource? Source { get; set; }
    }

    /// <summary>
    /// Lead source for tracking where contacts originated.
    /// </summary>
    public class ContactSource
    {
        /// <summary>Source identifier (e.g., campaign ID, event ID).</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
    }

    /// <summary>
    /// Geographic location for a contact.
    /// </summary>
    public class Location
    {
        /// <summary>Street address.</summary>
        [JsonPropertyName("address")]
        public string Address { get; set; } = string.Empty;

        /// <summary>Country name or code.</summary>
        [JsonPropertyName("country")]
        public string Country { get; set; } = string.Empty;

        /// <summary>Postal/ZIP code.</summary>
        [JsonPropertyName("postalCode")]
        public string PostalCode { get; set; } = string.Empty;
    }
}
