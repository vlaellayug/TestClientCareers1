namespace Ph.EasyApply.Abstractions.Constants
{
    /// <summary>
    /// Shared public route segments and base paths for the application API surface.
    /// </summary>
    public static class ApplicationApiRoutePaths
    {
        /// <summary>
        /// The API root segment.
        /// </summary>
        public const string ApiRoot = "jobsapi";

        /// <summary>
        /// The versioned route segment used by API versioning.
        /// </summary>
        public const string VersionSegment = "v{version:apiVersion}";

        /// <summary>
        /// The concrete v1 route segment.
        /// </summary>
        public const string VersionSegmentV1 = "v1";

        /// <summary>
        /// The application route segment.
        /// </summary>
        public const string Application = "application";

        /// <summary>
        /// The parsing route segment.
        /// </summary>
        public const string Parse = "parse";

        /// <summary>
        /// The CRM route segment.
        /// </summary>
        public const string Crm = "crm";

        /// <summary>
        /// The candidates route segment.
        /// </summary>
        public const string Candidates = "candidates";

        /// <summary>
        /// The forms route segment.
        /// </summary>
        public const string Forms = "forms";

        /// <summary>
        /// The lookups route segment.
        /// </summary>
        public const string Lookups = "lookups";

        /// <summary>
        /// The validation route segment.
        /// </summary>
        public const string Validation = "validation";

        /// <summary>
        /// The status route segment.
        /// </summary>
        public const string Status = "status";

        /// <summary>
        /// The development-only route segment.
        /// </summary>
        public const string Dev = "dev";

        /// <summary>
        /// The submissions route segment.
        /// </summary>
        public const string Submissions = "submissions";

        /// <summary>
        /// The mock submissions route segment.
        /// </summary>
        public const string MockSubmissions = "mock-submissions";

        /// <summary>
        /// The antiforgery token route segment.
        /// </summary>
        public const string AntiforgeryToken = "antiforgerytoken";

        /// <summary>
        /// The multipart CV route segment.
        /// </summary>
        public const string Cv = "cv";

        /// <summary>
        /// The base64 CV route segment.
        /// </summary>
        public const string CvBase64 = "cvbase64";

        /// <summary>
        /// The versioned controller template for application endpoints.
        /// </summary>
        public const string VersionedApplicationBase = ApiRoot + "/" + VersionSegment + "/" + Application;

        /// <summary>
        /// The versioned controller template for parsing endpoints.
        /// </summary>
        public const string VersionedParseBase = ApiRoot + "/" + VersionSegment + "/" + Parse;

        /// <summary>
        /// The public v1 base path for application endpoints.
        /// </summary>
        public const string ApplicationBase = "/" + ApiRoot + "/" + VersionSegmentV1 + "/" + Application;

        /// <summary>
        /// The public v1 base path for parsing endpoints.
        /// </summary>
        public const string ParseBase = "/" + ApiRoot + "/" + VersionSegmentV1 + "/" + Parse;
    }
}
