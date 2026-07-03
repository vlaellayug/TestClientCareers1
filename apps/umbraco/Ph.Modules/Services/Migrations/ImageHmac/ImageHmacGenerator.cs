using Microsoft.AspNetCore.WebUtilities;
using SixLabors.ImageSharp.Web;

namespace Ph.Modules.Services.Migrations.ImageHmac
{
    /// <summary>
    /// Used to add HMAC tokens to ImageSharp image URLs.
    /// </summary>
    public sealed class ImageHmacGenerator
    {
        private readonly RequestAuthorizationUtilities _authorizationUtilities;

        public ImageHmacGenerator(RequestAuthorizationUtilities authorizationUtilities)
        {
            _authorizationUtilities = authorizationUtilities;
        }

        /// <summary>
        /// Checks whether the given URL already has an HMAC token.
        /// </summary>
        /// <param name="url">The URL string to check</param>
        /// <returns>True if it contains an HMAC; otherwise false</returns>
        public static bool HasHmac(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            var uri = new Uri(url, UriKind.RelativeOrAbsolute);
            return HasHmac(uri);
        }


        /// <summary>
        /// Checks whether the given URI already has an HMAC token.
        /// </summary>
        /// <param name="uri">The URL string to check</param>
        /// <returns>True if it contains an HMAC; otherwise false</returns>
        public static bool HasHmac(Uri uri)
        {
            if (uri == null)
                return false;

            var rawQuery = uri.IsAbsoluteUri ? uri.Query : ExtractQuery(uri.OriginalString);

            if (string.IsNullOrEmpty(rawQuery))
                return false;

            var query = QueryHelpers.ParseQuery(rawQuery);

            return query.Keys.Any(k =>
                k.Equals(HMACUtilities.TokenCommand, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Adds an HMAC token to the given URL if it doesn’t already have one.
        /// </summary>
        /// <param name="url">The URL to manipulate</param>
        /// <returns>An updated URL</returns>
        public string AddHmac(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return url;

            // Don’t double-sign
            if (HasHmac(url))
                return url;

            var uri = new Uri(url, UriKind.RelativeOrAbsolute);
            return AddHmac(uri);
        }

        /// <summary>
        /// Adds an HMAC token to the given URI if it doesn’t already have one.
        /// </summary>
        /// <param name="uri">The URL to manipulate</param>
        /// <returns>An updated URL string</returns>
        public string AddHmac(Uri uri)
        {
            // Don’t sign twice
            if (HasHmac(uri))
                return uri.ToString();

            // If it’s relative, anchor it so ImageSharp can parse it
            Uri workingUri = uri;
            if (!uri.IsAbsoluteUri)
            {
                var path = uri.OriginalString;
                var prefix = path.StartsWith('/') ? "" : "/";
                workingUri = new Uri("https://dummy-host" + prefix + path);
            }

            // Compute token using ImageSharp’s official method
            var token = _authorizationUtilities.ComputeHMAC(workingUri, CommandHandling.Sanitize);

            if (string.IsNullOrEmpty(token))
                return uri.ToString();

            // Append to original (not the anchored URI)
            var original = uri.IsAbsoluteUri ? uri.ToString() : uri.OriginalString;
            var separator = original.Contains('?', StringComparison.Ordinal) ? "&" : "?";

            return $"{original}{separator}{HMACUtilities.TokenCommand}={token}";
        }

        private static string ExtractQuery(string url)
        {
            var idx = url.IndexOf('?', StringComparison.Ordinal);
            return idx >= 0 ? url[idx..] : string.Empty;
        }
    }
}
