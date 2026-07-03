namespace Ph.Ats.WorkdayDirect.Services
{
    public static class LocationLookUpHelper
    {
        // Internal store; extend with more countries later if needed.
        private static readonly Dictionary<string, Dictionary<string, string>> SubdivisionsByCountryCode =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["USA"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    // 50 States
                    ["AL"] = "Alabama",
                    ["AK"] = "Alaska",
                    ["AZ"] = "Arizona",
                    ["AR"] = "Arkansas",
                    ["CA"] = "California",
                    ["CO"] = "Colorado",
                    ["CT"] = "Connecticut",
                    ["DE"] = "Delaware",
                    ["FL"] = "Florida",
                    ["GA"] = "Georgia",
                    ["HI"] = "Hawaii",
                    ["ID"] = "Idaho",
                    ["IL"] = "Illinois",
                    ["IN"] = "Indiana",
                    ["IA"] = "Iowa",
                    ["KS"] = "Kansas",
                    ["KY"] = "Kentucky",
                    ["LA"] = "Louisiana",
                    ["ME"] = "Maine",
                    ["MD"] = "Maryland",
                    ["MA"] = "Massachusetts",
                    ["MI"] = "Michigan",
                    ["MN"] = "Minnesota",
                    ["MS"] = "Mississippi",
                    ["MO"] = "Missouri",
                    ["MT"] = "Montana",
                    ["NE"] = "Nebraska",
                    ["NV"] = "Nevada",
                    ["NH"] = "New Hampshire",
                    ["NJ"] = "New Jersey",
                    ["NM"] = "New Mexico",
                    ["NY"] = "New York",
                    ["NC"] = "North Carolina",
                    ["ND"] = "North Dakota",
                    ["OH"] = "Ohio",
                    ["OK"] = "Oklahoma",
                    ["OR"] = "Oregon",
                    ["PA"] = "Pennsylvania",
                    ["RI"] = "Rhode Island",
                    ["SC"] = "South Carolina",
                    ["SD"] = "South Dakota",
                    ["TN"] = "Tennessee",
                    ["TX"] = "Texas",
                    ["UT"] = "Utah",
                    ["VT"] = "Vermont",
                    ["VA"] = "Virginia",
                    ["WA"] = "Washington",
                    ["WV"] = "West Virginia",
                    ["WI"] = "Wisconsin",
                    ["WY"] = "Wyoming",
                    // State-equivalents (included by default)
                    ["DC"] = "District of Columbia",
                    ["PR"] = "Puerto Rico",
                    ["GU"] = "Guam",
                    ["VI"] = "U.S. Virgin Islands",
                    ["AS"] = "American Samoa",
                    ["MP"] = "Northern Mariana Islands"
                }
            };

        /// <summary>
        /// Returns a dictionary of subdivision (ISO 3166-2 / USPS-style) codes to names
        /// for the given country code. For USA, includes 50 states + DC + PR + GU + VI + AS + MP.
        /// Accepts "US" or "USA".
        /// </summary>
        public static Dictionary<string, string> GetSubRegionCodesForCountryCode(string countryCode)
        {
            if (string.IsNullOrWhiteSpace(countryCode))
                return [];

            var normalized = countryCode.Trim().ToUpperInvariant();
            if (normalized == "US")
                normalized = "USA";

            if (SubdivisionsByCountryCode.TryGetValue(normalized, out var map))
            {
                // Return a copy to avoid external mutation of the internal store.
                return new Dictionary<string, string>(map, StringComparer.OrdinalIgnoreCase);
            }

            return [];
        }
    }
}
