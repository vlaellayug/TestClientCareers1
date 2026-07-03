using System.Diagnostics.CodeAnalysis;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Used to map location data to more friendly data
    /// </summary>
    /// <remarks>
    /// Currently this just does US state codes. Could be expanded in future.
    /// </remarks>
    public class LocationMapperServiceBase : ILocationMapperService
    {
        private readonly static Dictionary<string, string> stateCodes = new()
        {
            { "AL", "Alabama" },
            { "AK", "Alaska" },
            { "AZ", "Arizona" },
            { "AR", "Arkansas" },
            { "CA", "California" },
            { "CO", "Colorado" },
            { "CT", "Connecticut" },
            { "DE", "Delaware" },
            { "FL", "Florida" },
            { "GA", "Georgia" },
            { "HI", "Hawaii" },
            { "ID", "Idaho" },
            { "IL", "Illinois" },
            { "IN", "Indiana" },
            { "IA", "Iowa" },
            { "KS", "Kansas" },
            { "KY", "Kentucky" },
            { "LA", "Louisiana" },
            { "ME", "Maine" },
            { "MD", "Maryland" },
            { "MA", "Massachusetts" },
            { "MI", "Michigan" },
            { "MN", "Minnesota" },
            { "MS", "Mississippi" },
            { "MO", "Missouri" },
            { "MT", "Montana" },
            { "NE", "Nebraska" },
            { "NV", "Nevada" },
            { "NH", "New Hampshire" },
            { "NJ", "New Jersey" },
            { "NM", "New Mexico" },
            { "NY", "New York" },
            { "NC", "North Carolina" },
            { "ND", "North Dakota" },
            { "OH", "Ohio" },
            { "OK", "Oklahoma" },
            { "OR", "Oregon" },
            { "PA", "Pennsylvania" },
            { "RI", "Rhode Island" },
            { "SC", "South Carolina" },
            { "SD", "South Dakota" },
            { "TN", "Tennessee" },
            { "TX", "Texas" },
            { "UT", "Utah" },
            { "VT", "Vermont" },
            { "VA", "Virginia" },
            { "WA", "Washington" },
            { "WV", "West Virginia" },
            { "WI", "Wisconsin" },
            { "WY", "Wyoming" }
        };

        /// <summary>
        /// Attempts to get the US state name from the two character state code eg. NY => New York
        /// </summary>
        /// <param name="code">The two character state code</param>
        /// <param name="state">The state name</param>
        /// <returns>True if the code maps to a state; otherwise false</returns>
        public virtual bool TryGetStateFromCode(string code, [NotNullWhen(returnValue: true)] out string? state)
        {
            state = null;

            if (string.IsNullOrEmpty(code))
            {
                return false;
            }

            code = code.Trim().ToUpperInvariant();

            if (stateCodes.TryGetValue(code, out state))
            {
                return true;
            }

            return false;
        }
    }
}
