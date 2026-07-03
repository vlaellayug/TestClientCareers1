using Ph.BasePackage.Models;

namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents a location in Workday.
    /// </summary>
    public sealed class WorkdayLocation
    {
        /// <summary>
        /// Gets the WID
        /// </summary>
        public required string Id { get; set; }

        public required string Name { get; set; }

        public string? Country { get; set; }

        public string? CountryCode { get; set; }

        public string? Region { get; set; }

        public string? RegionCode { get; set; }

        public string? City { get; set; }

        public string? Address { get; set; }

        public string? PostalCode { get; set; }

        public LatLng? LatLng { get; set; }

        public override string ToString() => $"{this.Country} ({this.CountryCode}), {this.Region} ({this.RegionCode}), {this.City}";
    }
}
