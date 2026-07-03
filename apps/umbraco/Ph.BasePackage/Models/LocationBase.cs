namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents the base fields for a location. This can be added to.
    /// </summary>
    public abstract class LocationBase
    {
        /// <summary>
        /// Gets the location name / identifier
        /// </summary>
        public string Name { get; set; } = string.Empty;

        public string? Country { get; set; }

        public string? Region { get; set; }

        public string? City { get; set; }

        public string? PostalCode { get; set; }

        public override string ToString() => this.Name;
    }
}
