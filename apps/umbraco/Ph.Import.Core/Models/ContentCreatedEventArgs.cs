using Ph.BasePackage.Core;

namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Event args for content that has been created
    /// </summary>
    public sealed class ContentCreatedEventArgs<T> : EventArgs where T : class
    {
        /// <summary>
        /// Gets the new content that was created
        /// </summary>
        public T? ContentCreated { get; set; }

        /// <summary>
        /// Gets the content model used to create the new content from
        /// </summary>
        public INewContent? ContentModel { get; set; }
    }
}
