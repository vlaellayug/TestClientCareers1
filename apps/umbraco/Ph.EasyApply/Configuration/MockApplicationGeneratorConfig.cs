namespace Ph.EasyApply.Configuration
{
    /// <summary>
    /// Configuration defaults used when generating development-only mock application payloads.
    /// </summary>
    public sealed class MockApplicationGeneratorConfig
    {
        public const string ConfigSectionName = "MockApplicationGenerator";

        /// <summary>
        /// When true, lookup-backed select fields are only populated from lookup option values.
        /// This prevents generated ATS mock payloads from sending generic free text where an option id is required.
        /// </summary>
        public bool RequireLookupValueForSelectFields { get; set; } = true;

        public MockApplicationValueConfig Defaults { get; set; } = MockApplicationValueConfig.CreateDefault();

        public Dictionary<string, MockApplicationProviderConfig> Providers { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Resolves the effective mock value configuration for the specified provider and country.
        /// </summary>
        public MockApplicationValueConfig Resolve(string? provider, string? countryCode)
        {
            var resolved = Defaults.Clone();
            var providerConfig = GetProviderConfig(provider);

            providerConfig?.Defaults.ApplyTo(resolved);

            var resolvedCountryCode = string.IsNullOrWhiteSpace(countryCode)
                ? providerConfig?.Defaults.CountryCode ?? resolved.CountryCode
                : countryCode;

            if (!string.IsNullOrWhiteSpace(resolvedCountryCode)
                && providerConfig?.Countries.TryGetValue(resolvedCountryCode, out var countryConfig) == true)
            {
                countryConfig.ApplyTo(resolved);
            }

            return resolved;
        }

        private MockApplicationProviderConfig? GetProviderConfig(string? provider)
        {
            if (string.IsNullOrWhiteSpace(provider))
            {
                return null;
            }

            return Providers.TryGetValue(provider, out var config) ? config : null;
        }
    }

    /// <summary>
    /// Provider-level mock value overrides.
    /// </summary>
    public sealed class MockApplicationProviderConfig
    {
        public MockApplicationValueConfig Defaults { get; set; } = new();

        public Dictionary<string, MockApplicationValueConfig> Countries { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Scalar mock submission values that can be layered and merged.
    /// </summary>
    public sealed class MockApplicationValueConfig
    {
        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        public string? EmailAddress { get; set; }

        public string? PhoneNumber { get; set; }

        public string? AddressLine1 { get; set; }

        public string? City { get; set; }

        public string? RegionCode { get; set; }

        public string? PostCode { get; set; }

        public string? CountryCode { get; set; }

        public string? WebsiteUrl { get; set; }

        public string? LinkedInUrl { get; set; }

        public string? GenericTextValue { get; set; }

        public string? CoverLetterTextValue { get; set; }

        public string? CompanyName { get; set; }

        public string? JobTitle { get; set; }

        public string? SchoolName { get; set; }

        public string? DegreeName { get; set; }

        public string? DisciplineName { get; set; }

        public string? StartDate { get; set; }

        public string? EndDate { get; set; }

        public string? SearchTerm { get; set; }

        public string? CvBase64 { get; set; }

        public string? CvFileName { get; set; }

        public string? CvContentType { get; set; }

        /// <summary>
        /// Exact generated values by field id or submitted field name. Useful when an ATS requires
        /// a specific picklist id or code that cannot be inferred generically.
        /// </summary>
        public Dictionary<string, string> FieldValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public MockApplicationValueConfig Clone()
        {
            return new MockApplicationValueConfig
            {
                FirstName = FirstName,
                LastName = LastName,
                EmailAddress = EmailAddress,
                PhoneNumber = PhoneNumber,
                AddressLine1 = AddressLine1,
                City = City,
                RegionCode = RegionCode,
                PostCode = PostCode,
                CountryCode = CountryCode,
                WebsiteUrl = WebsiteUrl,
                LinkedInUrl = LinkedInUrl,
                GenericTextValue = GenericTextValue,
                CoverLetterTextValue = CoverLetterTextValue,
                CompanyName = CompanyName,
                JobTitle = JobTitle,
                SchoolName = SchoolName,
                DegreeName = DegreeName,
                DisciplineName = DisciplineName,
                StartDate = StartDate,
                EndDate = EndDate,
                SearchTerm = SearchTerm,
                CvBase64 = CvBase64,
                CvFileName = CvFileName,
                CvContentType = CvContentType,
                FieldValues = new Dictionary<string, string>(FieldValues, StringComparer.OrdinalIgnoreCase)
            };
        }

        public void ApplyTo(MockApplicationValueConfig target)
        {
            ArgumentNullException.ThrowIfNull(target);

            target.FirstName = FirstName ?? target.FirstName;
            target.LastName = LastName ?? target.LastName;
            target.EmailAddress = EmailAddress ?? target.EmailAddress;
            target.PhoneNumber = PhoneNumber ?? target.PhoneNumber;
            target.AddressLine1 = AddressLine1 ?? target.AddressLine1;
            target.City = City ?? target.City;
            target.RegionCode = RegionCode ?? target.RegionCode;
            target.PostCode = PostCode ?? target.PostCode;
            target.CountryCode = CountryCode ?? target.CountryCode;
            target.WebsiteUrl = WebsiteUrl ?? target.WebsiteUrl;
            target.LinkedInUrl = LinkedInUrl ?? target.LinkedInUrl;
            target.GenericTextValue = GenericTextValue ?? target.GenericTextValue;
            target.CoverLetterTextValue = CoverLetterTextValue ?? target.CoverLetterTextValue;
            target.CompanyName = CompanyName ?? target.CompanyName;
            target.JobTitle = JobTitle ?? target.JobTitle;
            target.SchoolName = SchoolName ?? target.SchoolName;
            target.DegreeName = DegreeName ?? target.DegreeName;
            target.DisciplineName = DisciplineName ?? target.DisciplineName;
            target.StartDate = StartDate ?? target.StartDate;
            target.EndDate = EndDate ?? target.EndDate;
            target.SearchTerm = SearchTerm ?? target.SearchTerm;
            target.CvBase64 = CvBase64 ?? target.CvBase64;
            target.CvFileName = CvFileName ?? target.CvFileName;
            target.CvContentType = CvContentType ?? target.CvContentType;

            foreach (var fieldValue in FieldValues)
            {
                target.FieldValues[fieldValue.Key] = fieldValue.Value;
            }
        }

        public static MockApplicationValueConfig CreateDefault()
        {
            return new MockApplicationValueConfig
            {
                FirstName = "Test",
                LastName = "Candidate",
                EmailAddress = "test.candidate@example.com",
                PhoneNumber = "+447700900123",
                AddressLine1 = "1 Test Street",
                City = "London",
                RegionCode = "GB-LND",
                PostCode = "SW1A 1AA",
                CountryCode = "GBR",
                WebsiteUrl = "https://example.com",
                LinkedInUrl = "https://www.linkedin.com/in/test-candidate",
                GenericTextValue = "Test response",
                CoverLetterTextValue = "Please consider this as a generated cover letter.",
                CompanyName = "Example Co",
                JobTitle = "Example Role",
                SchoolName = "Example University",
                DegreeName = "Bachelor of Science",
                DisciplineName = "Computer Science",
                StartDate = "2020-01",
                EndDate = "2023-12",
                SearchTerm = "test",
                CvBase64 = string.Empty,
                CvFileName = "cv.txt",
                CvContentType = "text/plain"
            };
        }
    }
}
