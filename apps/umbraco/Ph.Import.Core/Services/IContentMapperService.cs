using Ph.BasePackage.Core;
using Ph.BasePackage.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Used to map content
    /// </summary>
    public interface IContentMapperService<T, N>
        where T : class
        where N : class, INewContent
    {
        /// <summary>
        /// Updates the content with the new content
        /// </summary>
        /// <param name="contentToUpdate">The content to be updated</param>
        /// <param name="newContent">The new content that is used to update the content with</param>
        Task UpdateContentWithAsync(T contentToUpdate, N newContent, List<AlertModel> alerts);
    }
}