using Ph.BasePackage.Extensions;
using Ph.Jobs.Contracts;
using Schema.NET;

namespace Ph.Modules.Extensions
{
    public static class SchemaExtensions
    {
        /// <summary>
        /// Converts a job location to a schema Place
        /// </summary>
        /// <param name="location">The location</param>
        /// <returns>A place</returns>
        public static IPlace ToPlace(this AzureJobLocation location)
        {
            if (location == null)
            {
                return new Place();
            }

            string id = !string.IsNullOrEmpty(location.Identifier) ? location.Identifier : location.City ?? location.Country ?? string.Empty;

            var place = new Place()
            {
                Address = new PostalAddress()
                {
                    AddressLocality = location.City ?? string.Empty,
                    StreetAddress = location.Address ?? string.Empty,
                    AddressRegion = location.Region ?? string.Empty,
                    AddressCountry = location.Country ?? string.Empty,
                    PostalCode = location.PostalCode ?? string.Empty,
                    Name = id
                },
                Name = id
            };

            if (location.LocationPoint.IsValidGeographyPoint())
            {
                place.Latitude = location.LocationPoint.Latitude;
                place.Longitude = location.LocationPoint.Longitude;
            }

            return place;
        }

        /// <summary>
        /// Converts a collection of job locations to a collection of schema places
        /// </summary>
        /// <param name="locations">The locations</param>
        /// <returns>The places</returns>
        public static List<IPlace> ToPlaces(this IEnumerable<AzureJobLocation> locations)
        {
            if (locations == null)
            {
                return [];
            }

            return locations.Select(p => p.ToPlace()).ToList();
        }

        /// <summary>
        /// Converts a collection of job teams to an array of team name strings for use in schema Industry
        /// </summary>
        /// <param name="teams">The teams</param>
        /// <returns>An array of team name strings</returns>
        public static string[] ToTeams(this IEnumerable<AzureJobTeam> teams)
        {
            if (teams == null)
            {
                return [];
            }

            return teams.Select(t => t.Name ?? string.Empty).ToArray();
        }
    }
}
