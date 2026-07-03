using Ph.BasePackage.Core;
using Ph.BasePackage.Models;

namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Raised when an individual piece of content is updated
    /// </summary>
    public sealed class ContentUpdatedEventArgs<T> : EventArgs where T : class
    {
        /// <summary>
        /// The alert messages
        /// </summary>
        public List<AlertModel> Messages { get; set; } = [];

        /// <summary>
        /// Our new content item
        /// </summary>
        public T? NewContent { get; set; }

        /// <summary>
        /// The new content model item to create content from
        /// </summary>
        public INewContent? NewContentModel { get; set; }
    }
}
