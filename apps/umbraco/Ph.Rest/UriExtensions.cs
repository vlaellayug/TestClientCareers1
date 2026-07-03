namespace Ph.Rest
{
    public static class UriExtensions
    {
        /// <summary>
        /// Appends a path fragment to the end of a URI (regardless of slashes)
        /// </summary>
        /// <param name="uri">The URI to be appended to</param>
        /// <param name="paths">The path segments to add</param>
        /// <returns>A new URI</returns>
        /// <remarks> See https://stackoverflow.com/a/7993235 </remarks>
        public static Uri Append(this Uri uri, params string[] paths)
        {
            return new Uri(paths.Aggregate(uri.AbsoluteUri, (current, path) => string.Format("{0}/{1}", current.TrimEnd('/'), path.TrimStart('/'))));
        }
    }
}
