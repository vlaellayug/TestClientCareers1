using Ph.EasyApply.Abstractions.Constants;

namespace Ph.EasyApply.Api
{
    /// <summary>
    /// Shared constants for the application API surface.
    /// </summary>
    public static class ApplicationApiConstants
    {
        /// <summary>
        /// API version numbers.
        /// </summary>
        public static class Version
        {
            public const string V1 = "1.0";
        }

        /// <summary>
        /// Swagger document names.
        /// </summary>
        public static class Swagger
        {
            public const string ApiName = "jobsapi";
            public const string Title = "HD Application API";
            public const string UiLabel = "HD Application API";
            public const string JsonPath = "/swagger/jobsapi/swagger.json";

            public const string Description =
                "ATS-agnostic JSON API for application form retrieval, lookups, validation, status checks, " +
                "submissions, and CV parsing. Public routes are exposed under /jobsapi/v1/application/... " +
                "and /jobsapi/v1/parse/.... " +
                "Use Accept-Language to request localized responses. " +
                "When antiforgery protection is enabled, send the RequestVerificationToken header to protected endpoints.";
        }

        /// <summary>
        /// MVC route group names for API Explorer and Swagger documentation.
        /// </summary>
        public static class RouteGroup
        {
            public const string Application = "Application";
        }

        /// <summary>
        /// Header names used by the application API.
        /// </summary>
        public static class Header
        {
            public const string RequestVerificationToken = "RequestVerificationToken";
        }

        /// <summary>
        /// Shared public route segments and paths for the versioned application API.
        /// </summary>
        public static class Path
        {
            public const string ApiRoot = ApplicationApiRoutePaths.ApiRoot;
            public const string VersionSegment = ApplicationApiRoutePaths.VersionSegment;
            public const string VersionSegmentV1 = ApplicationApiRoutePaths.VersionSegmentV1;
            public const string Application = ApplicationApiRoutePaths.Application;
            public const string Parse = ApplicationApiRoutePaths.Parse;
            public const string Crm = ApplicationApiRoutePaths.Crm;
            public const string Candidates = ApplicationApiRoutePaths.Candidates;
            public const string Forms = ApplicationApiRoutePaths.Forms;
            public const string Lookups = ApplicationApiRoutePaths.Lookups;
            public const string Validation = ApplicationApiRoutePaths.Validation;
            public const string Status = ApplicationApiRoutePaths.Status;
            public const string Dev = ApplicationApiRoutePaths.Dev;
            public const string Submissions = ApplicationApiRoutePaths.Submissions;
            public const string MockSubmissions = ApplicationApiRoutePaths.MockSubmissions;
            public const string AntiforgeryToken = ApplicationApiRoutePaths.AntiforgeryToken;
            public const string Cv = ApplicationApiRoutePaths.Cv;
            public const string CvBase64 = ApplicationApiRoutePaths.CvBase64;

            public const string ApplicationBase = ApplicationApiRoutePaths.ApplicationBase;
            public const string ParseBase = ApplicationApiRoutePaths.ParseBase;
            public const string VersionedApplicationBase = ApplicationApiRoutePaths.VersionedApplicationBase;
            public const string VersionedParseBase = ApplicationApiRoutePaths.VersionedParseBase;
        }
    }
}
