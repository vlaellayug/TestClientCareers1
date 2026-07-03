using Umbraco.Cms.Core.Models;

namespace Ph.BasePackage.Extensions
{
    public static class IMediaExtensions
    {
        /// <summary>
        /// Gets the size of the media in bytes
        /// </summary>
        /// <param name="media">The media</param>
        /// <returns>A number representing the bytes</returns>
        public static int GetSizeInBytes(this IMedia media)
        {
            if (media == null)
            {
                return 0;
            }

            return media.GetValue<int>(Umbraco.Cms.Core.Constants.Conventions.Media.Bytes);
        }
    }
}
