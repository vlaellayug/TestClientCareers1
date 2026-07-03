using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Ph.BasePackage.Core;
using Umbraco.Cms.Core.Extensions;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Provides extension methods for <see cref="IWebHostEnvironment"/> to map paths within the Ph. data cache directory.
    /// </summary>
    public static class WebHostEnvironmentExtensions
    {
        /// <summary>
        /// Maps a relative folder path to the Ph. data cache directory.
        /// Ensures the PhData root exists.
        /// </summary>
        /// <param name="webHostEnvironment">The web host environment.</param>
        /// <param name="folder">The relative folder path.</param>
        /// <returns>The full path to the mapped folder.</returns>
        public static string MapPathPhDataRoot(this IWebHostEnvironment webHostEnvironment, string folder)
        {
            ArgumentNullException.ThrowIfNull(webHostEnvironment);
            ArgumentNullException.ThrowIfNull(folder);

            return webHostEnvironment.MapPathPhDataRootInternal(folder);
        }

        /// <summary>
        /// Maps a relative set of folders to the Ph. data cache directory.
        /// Ensures the PhData root exists.
        /// </summary>
        /// <param name="webHostEnvironment">The web host environment.</param>
        /// <param name="folders">The relative folder paths.</param>
        /// <returns>The full path to the mapped folder.</returns>
        public static string MapPathPhDataRoot(this IWebHostEnvironment webHostEnvironment, params string[] folders)
        {
            ArgumentNullException.ThrowIfNull(webHostEnvironment);
            ArgumentNullException.ThrowIfNull(folders);

            return webHostEnvironment.MapPathPhDataRootInternal(Path.Combine(folders));
        }

        /// <summary>
        /// Maps a path relative to the application's parent directory.
        /// </summary>
        /// <param name="env">The web host environment.</param>
        /// <param name="path">The relative path.</param>
        /// <returns>The full path relative to the application's parent directory.</returns>
        public static string MapFromAppParent(this IWebHostEnvironment env, string path)
        {
            ArgumentNullException.ThrowIfNull(env);
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Path cannot be null or empty.", nameof(path));

            // Trim common app-relative prefixes
            path = path.Trim();

            if (path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal))
                path = path.Substring(2);
            else if (path.StartsWith("~", StringComparison.Ordinal))
                path = path[1..];

            path = path.TrimStart('/', '\\');

            // Normalize both slash styles into platform-specific separators
            path = path.Replace('/', Path.DirectorySeparatorChar)
                       .Replace('\\', Path.DirectorySeparatorChar);

            // Go up from the web project root to its parent
            var parent = Directory.GetParent(env.ContentRootPath)?.FullName
                         ?? throw new InvalidOperationException(
                             $"Could not resolve parent directory of '{env.ContentRootPath}'.");

            return Path.GetFullPath(Path.Combine(parent, path));
        }

        /// <summary>
        /// Maps a relative path to the Ph. data cache directory.
        /// </summary>
        /// <param name="webHostEnvironment">The web host environment.</param>
        /// <param name="relativePath">The relative path.</param>
        /// <returns>The full path to the mapped folder.</returns>
        private static string MapPathPhDataRootInternal(this IWebHostEnvironment webHostEnvironment, string relativePath)
        {
            var phDataRoot = Path.GetFullPath(webHostEnvironment.MapPathContentRoot(PhConstants.Caching.PhDataDirectory));

            Directory.CreateDirectory(phDataRoot);

            return string.IsNullOrWhiteSpace(relativePath)
                ? phDataRoot
                : Path.GetFullPath(Path.Combine(phDataRoot, relativePath));
        }
    }
}
