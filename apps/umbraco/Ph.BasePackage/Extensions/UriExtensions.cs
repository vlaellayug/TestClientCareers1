using Ph.BasePackage.Helpers;

namespace Ph.BasePackage.Extensions
{
    public static class UriExtensions
    {
        private static readonly char[] TrimChars = [ '/', ' '];

        /// <summary>
        /// Determines whether a URI is "empty"
        /// </summary>
        /// <param name="uri">The URI to check</param>
        /// <returns>True if the URI is empty; otherwise true</returns>
        public static bool IsEmpty(this Uri uri)
        {
            return uri == null || uri.Scheme == UriHelper.EmptyUri.Scheme || string.IsNullOrEmpty(uri.AbsolutePath);
        }

        /// <summary>
        /// Combines a relative path to an existing absolute URL whilst ensuring that there is only one forward slash between the two parts
        /// </summary>
        /// <param name="baseUrl">The base URL</param>
        /// <param name="path">The relative URL path</param>
        /// <returns>An absolute URL string</returns>
        public static string Combine(this Uri baseUrl, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return baseUrl.ToString();
            }

            if (baseUrl.IsAbsoluteUri)
            {
                if (string.IsNullOrEmpty(baseUrl.Query))
                {
                    return string.Format("{0}/{1}", baseUrl.AbsoluteUri.TrimEnd(TrimChars), path.TrimStart(TrimChars));
                }
                else
                {
                    return string.Format("{0}://{1}{2}{3}/{4}{5}", baseUrl.Scheme, baseUrl.Host, baseUrl.IsDefaultPort ? "" : ":" + baseUrl.Port, baseUrl.LocalPath.TrimEnd(TrimChars), path.TrimStart(TrimChars), baseUrl.Query);
                }
            }
            else
            {
                return string.Format("{0}/{1}", baseUrl.OriginalString.TrimEnd(TrimChars), path.TrimStart(TrimChars));
            }
        }

        /// <summary>
        /// Combines an absolute base URL with a relative path to produce a new <see cref="Uri"/>.
        /// </summary>
        /// <remarks>If the <paramref name="absoluteBaseUrl"/> does not end with a trailing slash, one
        /// will be appended before combining it with the <paramref name="relativePath"/>.</remarks>
        /// <param name="absoluteBaseUrl">The absolute base URL to which the relative path will be appended. Must not be <see langword="null"/>.</param>
        /// <param name="relativePath">The relative path to combine with the base URL. Can be an empty string, but must not be <see
        /// langword="null"/>.</param>
        /// <returns>A new <see cref="Uri"/> representing the combined absolute URL.</returns>
        public static Uri CombineToUri(this Uri absoluteBaseUrl, string relativePath)
        {
            string baseUriString = absoluteBaseUrl.OriginalString;

            if (!absoluteBaseUrl.AbsolutePath.EndsWith('/') && absoluteBaseUrl.AbsolutePath != "/")
            {
                // Append a slash to the string representation if needed
                baseUriString += "/";
            }

            // Create a new Uri object from the potentially modified string
            var baseUriWithTrailingSlash = new Uri(baseUriString);

            var combinedUri = new Uri(baseUriWithTrailingSlash, relativePath);

            return combinedUri;
        }

        /// <summary>
        /// Appends a path to a base URL
        /// </summary>
        /// <param name="baseUrl">The base URL</param>
        /// <param name="path">The path to append</param>
        /// <returns>An absolute URL</returns>
        public static Uri AppendPath(this Uri baseUrl, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return baseUrl;
            }

            return new Uri(baseUrl.Combine(path), UriKind.Absolute);
        }

        /// <summary>
        /// Creates a new Uri with its query string completely replaced by the one provided.
        /// </summary>
        /// <param name="uri">The original Uri.</param>
        /// <param name="newQuery">The new query string (e.g., "format=xml"). 
        /// The leading '?' is optional.</param>
        /// <returns>A new Uri with the updated query string.</returns>
        public static Uri ReplaceQuery(this Uri uri, string newQuery)
        {
            // Use UriBuilder for safe and easy modification of the Uri.
            var builder = new UriBuilder(uri)
            {
                // UriBuilder handles removing the old one and adding the new one correctly.
                Query = newQuery
            };

            // Return the modified Uri.
            return builder.Uri;
        }
    }
}
