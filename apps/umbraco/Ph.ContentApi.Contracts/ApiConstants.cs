namespace Ph.ContentApi.Contracts
{
    public static class ApiConstants
    {
        /// <summary>
        /// API Version numbers
        /// </summary>
        public static class Version
        {
            public const string V1 = "1.0";
        }

        /// <summary>
        /// HTTP Header Constants
        /// </summary>
        public static class Header
        {
            public const string AcceptLanguage = "Accept-Language";

            public const string ApiKey = "Api-Key";

            public const string Refresh = "X-HD-Refresh";
        }

        /// <summary>
        /// MVC Route Group names for API Explorer/Swagger documentation
        /// </summary>
        public static class RouteGroup
        {
            public const string Content = "Content";

            public const string JobBoard = "JobBoard";

            public const string JobAlert = "JobAlert";

            public const string JobCount = "JobCount";

            public const string Apply = "Apply";

            public const string Blog = "Blog";

            public const string Search = "Search";

            public const string Sitemap = "Sitemap";

            public const string Translations = "Translations";

            public const string ThemeSettings = "ThemeSettings";

            public const string Member = "Member";

            public const string Alumni = "Alumni";
        }

        /// <summary>
        /// OAuth 2.0 / OpenIddict client identifiers seeded into the OpenIddict
        /// application store at startup. Front-end presents one of these as
        /// <c>client_id</c> on the token endpoint.
        /// </summary>
        public static class OAuthClients
        {
            /// <summary>Headless front-end member client. Authorization code + refresh.</summary>
            public const string Member = "umbraco-member";

            /// <summary>Headless front-end alumni client. Password + refresh.</summary>
            public const string Alumni = "umbraco-alumni";
        }
    }
}
