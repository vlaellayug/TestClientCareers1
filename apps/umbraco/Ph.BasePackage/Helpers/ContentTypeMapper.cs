using Microsoft.AspNetCore.StaticFiles;
using Ph.BasePackage.Models;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Helper for mapping (some common) file extensions to content types and related metadata
    /// </summary>
    public static class ContentTypeMapper
    {
        /// <summary>
        /// Gets the default file type for an unknown file
        /// </summary>
        public static readonly FileType FileTypeUnknown;

        static ContentTypeMapper()
        {
            FileTypeUnknown = new FileType("Unknown", string.Empty, "application/octet-stream");
        }

        /// <summary>
        /// Get a list of file types that can map extensions, to name and content types plus a CSS icon class (default using Font Awesome)
        /// </summary>
        public static readonly Lazy<List<FileType>> FileListMap = new(static () =>
        [
            new FileType("PDF", ".pdf", "application/pdf"),
            new FileType("Word Document", ".doc", "application/msword"),
            new FileType("Word Document", ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
            new FileType("Text File", ".txt", "text/plain"),
            new FileType("Rich Text File", ".rtf", "application/rtf"),
            new FileType("Excel Spreadsheet", ".xls", "application/vnd.ms-excel"),
            new FileType("Spreadsheet", ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
            new FileType("Presentation", ".pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation"),
            new FileType("Powerpoint Presentation", ".pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation"),
            new FileType("Open Word Document", ".odt", "application/vnd.oasis.opendocument.text"),
            new FileType("Open Spreadsheet", ".ods", "application/vnd.oasis.opendocument.spreadsheet"),
            new FileType("Zip Archive", ".zip", "application/zip"),
            new FileType("HTML Page", ".html", "text/html"),
            new FileType("HTML Page", ".htm", "text/html"),
            new FileType("JPEG Image", ".jpg", "image/jpeg"),
            new FileType("JPEG Image", ".jpg", "image/jpeg"),
            new FileType("Bitmap Image", ".bmp", "image/bmp"),
            new FileType("MP3 Audio File", ".mp3", "audio/mpeg3"),
            new FileType("PNG Image", ".png", "image/png"),
            new FileType("MP4 Movie", ".mp4", "video/mp4"),
            new FileType("XML Document", ".xml", "text/xml"),
            new FileType("Microsoft Project", ".mpp", "application/vnd.ms-project")
        ]);

        /// <summary>
        /// Gets a content type for a given extension (with dot)
        /// </summary>
        /// <param name="extension">The file extension</param>
        /// <returns>The content type or null</returns>
        public static string GetContentTypeForExtension(string extension)
        {
            var fileType = GetFileTypeForExtension(extension);

            if (fileType != null)
            {
                return fileType.ContentType;
            }

            return FileTypeUnknown.ContentType;
        }

        /// <summary>
        /// Gets a content type for a given filename / path
        /// </summary>
        /// <param name="fileName">The file name or path</param>
        /// <returns>A string containing the content-type</returns>
        public static string GetContentTypeForFileName(string fileName)
        {
            new FileExtensionContentTypeProvider().TryGetContentType(fileName, out string? contentType);

            if (string.IsNullOrEmpty(contentType))
            {
                var fileType = GetFileTypeForExtension(Path.GetExtension(fileName));

                if (fileType.Name == FileTypeUnknown.Name)
                {
                    return fileType.ContentType;
                }
            }
            else
            {
                return contentType;
            }

            return FileTypeUnknown.ContentType;
        }

        /// <summary>
        /// Gets the file type info for a given file extension
        /// </summary>
        /// <param name="extension">The file extension (with our without leading dot)</param>
        /// <returns>The file type info</returns>
        public static FileType GetFileTypeForExtension(string extension)
        {
            if (string.IsNullOrEmpty(extension))
            {
                return FileTypeUnknown;
            }

            if (!extension.StartsWith('.'))
            {
                extension = "." + extension;
            }

            return FileListMap.Value.FirstOrDefault(x => x.Extension.Equals(extension, StringComparison.OrdinalIgnoreCase)) ?? FileTypeUnknown;
        }
    }
}