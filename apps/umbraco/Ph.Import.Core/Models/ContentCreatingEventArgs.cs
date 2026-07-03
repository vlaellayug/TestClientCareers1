using Ph.BasePackage.Core;

namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Event args for content before creation
    /// </summary>
    public sealed class ContentCreatingEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the content model that will be used to create the new content from
        /// </summary>
        public INewContent? ContentModel { get; set; }
    }
}
