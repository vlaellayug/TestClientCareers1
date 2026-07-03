using Ph.Modules.Extensions;
using Umbraco.Cms.Core.PublishedCache;

namespace Ph.Modules.Blog
{
    public static class BlogExtensions
    {
        /// <summary>
        /// Calculates the similarity between this post and another post
        /// </summary>
        /// <param name="post1">This post</param>
        /// <param name="post2">The post to compare to</param>
        /// <param name="culture">The culture</param>
        /// <returns>A number; the higher the number the more similar the two posts are</returns>
        public static int CalculateSimilarityIndex(this BlogPost post1, BlogPost post2, string? culture = null)
        {
            ArgumentNullException.ThrowIfNull(post1);

            ArgumentNullException.ThrowIfNull(post2);

            int similarity = 0;

            similarity += post1.NameSegments().Intersect(post2.NameSegments(), StringComparer.OrdinalIgnoreCase).Count();

            similarity += post1.CategoryNode?.Id == post2.CategoryNode?.Id ? 3 : 0;

            similarity += post1.Tags.Intersect(post2.Tags).Count() * 2;

            if (post1.PersonalisedData != null && post2.PersonalisedData != null)
            {
                if (post1.PersonalisedData.Teams != null && post2.PersonalisedData.Teams != null)
                {
                    similarity += post1.PersonalisedData.Teams.Select(t => t.Id).Intersect(post2.PersonalisedData.Teams.Select(t => t.Id)).Count();
                }

                if (post1.PersonalisedData.Locations != null && post2.PersonalisedData.Locations != null)
                {
                    similarity += post1.PersonalisedData.Locations.Select(t => t.Id).Intersect(post2.PersonalisedData.Locations.Select(t => t.Id)).Count();
                }

            }

            return similarity;
        }
    }
}
