using Umbraco.Cms.Core.Models.Blocks;

namespace Ph.BasePackage.Extensions
{
    public static class BlockListExtensions
    {
        /// <summary>
        /// Gets a unique cache key for this block
        /// </summary>
        /// <param name="block">The block</param>
        /// <param name="extraContent">Appends optional text to the key</param>
        /// <returns>A string that can be used as a cache key</returns>
        public static string CacheKey(this BlockListItem block, string extraContent = "")
        {
            return CacheExtensions.UmbracoCacheKeyPrefix + block.ContentUdi.ToString() + (extraContent ?? string.Empty);
        }
    }
}
