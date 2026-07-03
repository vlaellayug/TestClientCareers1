using Ph.BasePackage.Models;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Helper for file system
    /// </summary>
	public static class FileHelper
    {
        private static readonly string[] FileSizeSuffixes = ["Bytes", "KB", "MB", "GB", "TB", "PB", "EB"];

        /// <summary>
        /// Gets the size of a file in a human-readable format.
        /// </summary>
        /// <param name="bytes">Length in bytes.</param>
        /// <returns>A string containing the size with a suitable prefix (e.g., "3.1 MB").</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the byte length is negative.</exception>
        public static string GetHumanReadableFileSize(long bytes)
        {
            if (bytes < 0)
                throw new ArgumentOutOfRangeException(nameof(bytes), "File size cannot be negative.");

            if (bytes == 0)
                return "0 Bytes";

            // Calculate the order of magnitude
            int order = (int)Math.Log(bytes, 1024);
            order = Math.Min(order, FileSizeSuffixes.Length - 1);

            // Calculate the adjusted size
            double adjustedSize = bytes / Math.Pow(1024, order);

            // Check if adjustedSize rounds up to 1024, indicating a transition to the next unit
            if (adjustedSize >= 1023.995 && order + 1 < FileSizeSuffixes.Length)
            {
                order++;
                adjustedSize = 1;
            }

            // Format the result string
            return $"{adjustedSize:0.##} {FileSizeSuffixes[order]}";
        }

        /// <summary>
        /// Gets the size of a media item in in "human readable" notation
        /// </summary>
        /// <param name="content">The media content to get data from</param>
        /// <returns>A string containg the size with a suitable prefix (eg. 3.1 MB)</returns>
        public static string GetHumanReadableFileSize(IPublishedContent content)
        {
            if (content == null)
            {
                return "N/A";
            }

            if (content.HasValue(Constants.Conventions.Media.Bytes))
            {
                long bytes = content.Value<long>(Constants.Conventions.Media.Bytes);

                if (bytes > 0)
                {
                    return GetHumanReadableFileSize(bytes);
                }
            }

            return "Unknown";
        }

        /// <summary>
        /// Gets details about the file type based on the content (expects something that is castable to IPublishedMedia)
        /// </summary>
        /// <param name="content">The content</param>
        /// <returns>The type of file or null if none matched</returns>
        public static FileType? GetFileType(IPublishedContent content)
        {
            if (content == null)
            {
                return null;
            }

            if (content.HasValue(Constants.Conventions.Media.Extension))
            {
                var extension = content.Value<string>(Constants.Conventions.Media.Extension);

                if (extension != null)
                {
                    return ContentTypeMapper.GetFileTypeForExtension(extension);
                }
            }

            return null;
        }

        /// <summary>
        /// Ensures a filename is a valid Window's filename by replacing any invalid characters with an underscore
        /// </summary>
        /// <param name="fileName">The original filename</param>
        /// <returns>The valid filename</returns>
        public static string ToValidFileName(string fileName) 
        { 
            return Path.GetInvalidFileNameChars().Aggregate(fileName, (f, c) => f.Replace(c, '_'));
        }
    }
}