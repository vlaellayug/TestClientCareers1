using Ph.BasePackage.Core;
using Ph.BasePackage.Models;

namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Arguments for CRUD data
    /// </summary>
    public sealed class ContentCrudEventArgs<T> : EventArgs where T : class
    {
        /// <summary>
        /// The alert messages
        /// </summary>
        public List<AlertModel> Messages { get; set; } = new List<AlertModel>();

        /// <summary>
        /// The CRUD data mapping between existing content and new content
        /// </summary>
        public ContentCrudData<T, INewContent>? CrudData { get; set; }
    }
}
