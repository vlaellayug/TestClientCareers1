using Newtonsoft.Json;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents a generic composite location with different properties
    /// </summary>
    /// <remarks>
    /// This can be serialised into Block List, so the BlockList properties correspond to the property alias names of the element type in Umbraco using the <see cref="BlockListAliasAttribute"/>
    /// You can also use the <see cref="JsonPropertyAttribute"/> instead, if this is already mapped
    /// In this example we are using the jobLocation element type in Umbraco which has a UDI of e9d9ac77-b529-4679-86ab-77edeee91c32 (you can find this using God Mod :p)
    /// You can find this in Umbraco > Settings > Document Types > Elements > Job Location
    /// </remarks>
    public sealed class CompositeLocation
    {
        [BlockListAlias("identifier")]
        public string? Identifier { get; set; }

        [BlockListAlias("city")]
        public string? City { get; set; }

        [BlockListAlias("region")]
        public string? Region { get; set; }

        [BlockListAlias("country")]
        public string? Country { get; set; }

        [BlockListAlias("address")]
        public string? Address { get; set; }

        [BlockListAlias("postalCode")]
        public string? PostalCode { get; set; }

        public override string ToString()
        {
            return string.Format("{0}", this.City ?? this.Identifier);
        }
    }
}
