namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents properties of a file
    /// </summary>
    public sealed class FileType
    {
        /// <summary>
        /// Get the friendly name of the file
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// Get the extension of the file (including leading dot)
        /// </summary>
        public string Extension { get; private set; }

        /// <summary>
        /// Get the content (mime-type) associated with the file
        /// </summary>
        public string ContentType { get; private set; }

        /// <summary>
        /// Instantiates a new file type
        /// </summary>
        /// <param name="name">The friendly name</param>
        /// <param name="extension">The file extension</param>
        /// <param name="contentType">The mime type</param>
        public FileType(string name, string extension, string contentType)
        {
            this.Name = name;
            this.Extension = extension;
            this.ContentType = contentType;
        }
    }
}