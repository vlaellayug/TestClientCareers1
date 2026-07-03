namespace Ph.Ats.MockAts
{
    /// <summary>
    /// Static lookup data used by the Mock EasyApply adapter to back generic lookup endpoints
    /// (countries, regions, schools, screeningOptions). Deliberately small and stable — same input
    /// always produces the same output.
    /// </summary>
    public static class MockLookupCatalogue
    {
        public sealed record LookupOption(string Value, string Label);

        private static readonly IReadOnlyList<LookupOption> CountryList =
        [
            new("GB", "United Kingdom"),
            new("US", "United States"),
            new("CA", "Canada"),
            new("MX", "Mexico"),
            new("DE", "Germany"),
            new("FR", "France"),
            new("ES", "Spain"),
            new("IE", "Ireland")
        ];

        private static readonly Dictionary<string, IReadOnlyList<LookupOption>> RegionsByCountry =
            new Dictionary<string, IReadOnlyList<LookupOption>>(StringComparer.OrdinalIgnoreCase)
            {
                ["GB"] = [new("ENG", "England"), new("SCT", "Scotland"), new("WLS", "Wales"), new("NIR", "Northern Ireland")],
                ["US"] = [new("CA-US", "California"), new("NY", "New York"), new("IL", "Illinois"), new("TX", "Texas"), new("WA", "Washington")],
                ["CA"] = [new("ON", "Ontario"), new("QC", "Quebec"), new("BC", "British Columbia")],
                ["MX"] = [new("CMX", "Mexico City"), new("JAL", "Jalisco")],
                ["DE"] = [new("BE", "Berlin"), new("BY", "Bavaria")],
                ["FR"] = [new("IDF", "Île-de-France"), new("PAC", "Provence-Alpes-Côte d'Azur")],
                ["ES"] = [new("MAD", "Madrid"), new("CAT", "Catalonia")],
                ["IE"] = [new("D", "Dublin"), new("CK", "Cork")]
            };

        private static readonly IReadOnlyList<LookupOption> SchoolList =
        [
            new("imperial", "Imperial College London"),
            new("ucl", "University College London"),
            new("kcl", "King's College London"),
            new("oxford", "University of Oxford"),
            new("cambridge", "University of Cambridge"),
            new("manchester", "University of Manchester"),
            new("edinburgh", "University of Edinburgh"),
            new("trinity", "Trinity College Dublin"),
            new("mit", "Massachusetts Institute of Technology"),
            new("stanford", "Stanford University"),
            new("berkeley", "UC Berkeley"),
            new("nyu", "New York University"),
            new("toronto", "University of Toronto"),
            new("mcgill", "McGill University")
        ];

        public static IReadOnlyList<LookupOption> GetCountries() => CountryList;

        public static IReadOnlyList<LookupOption> GetRegions(string? countryCode)
        {
            if (string.IsNullOrWhiteSpace(countryCode))
            {
                return [];
            }

            return RegionsByCountry.TryGetValue(countryCode.Trim(), out var regions) ? regions : [];
        }

        public static IReadOnlyList<LookupOption> SearchSchools(string? searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return SchoolList.Take(10).ToList();
            }

            return SchoolList
                .Where(s => s.Label.Contains(searchTerm.Trim(), StringComparison.OrdinalIgnoreCase))
                .Take(10)
                .ToList();
        }
    }
}
