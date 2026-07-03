using Google.Protobuf.Collections;
using Ph.BasePackage.Extensions;
using Ph.Jobs.Contracts;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// Used to map address strings to job location model
    /// </summary>
    public static class GtsAdddressMapper
    {
        /// <summary>
        /// Converts a GTS address string to it's constituent address parts
        /// </summary>
        /// <param name="address">The GTS address</param>
        /// <returns>A job location</returns>
        public static AzureJobLocation ParseJobLocationFromAddress(string address)
        {
            var parts = address.Split(',', StringSplitOptions.TrimEntries);

            var len = parts.Length;

            var loc = new AzureJobLocation();

            if (len > 0)
            {
                loc.City = parts[0].ToTitleCase();
            }

            if (len > 1)
            {
                loc.Region = parts[1].ToTitleCase();
            }

            if (len > 2)
            {
                loc.Country = parts[2].ToTitleCase();
            }
            else
            {
                loc.Country = "United States";
            }

            if (len > 3)
            {
                loc.Address = parts[3];
            }

            if (len > 4)
            {
                loc.PostalCode = parts[4];
            }

            loc.Identifier = $"{loc.City}, {loc.Region}, {loc.Country}";

            return loc;
        }

        /// <summary>
        /// Converts a collection of GTS addresses to job location parts
        /// </summary>
        /// <param name="addresses">The addresses</param>
        /// <returns>A collection of job locations</returns>
        public static IEnumerable<AzureJobLocation> ToJobLocations(this RepeatedField<string> addresses)
        {
            return addresses.Select(a => ParseJobLocationFromAddress(a));
        }
    }
}
