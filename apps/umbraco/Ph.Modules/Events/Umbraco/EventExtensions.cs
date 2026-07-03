using Ph.Modules.Extensions;
using Umbraco.Cms.Core.PublishedCache;

namespace Ph.Modules.Events.Umbraco
{
    public static class EventExtensions
    {
        /// <summary>
        /// Calculates the basic similarity between this event and another event
        /// </summary>
        /// <param name="event1">This event</param>
        /// <param name="event2">The event to compare to</param>
        /// <param name="tagQuery">The Tag Query service</param>
        /// <param name="culture">The culture</param>
        /// <returns>A number; the higher the number the more similar the two events are</returns>
        public static int CalculateSimilarityIndex(this EventPost event1, EventPost event2, ITagQuery tagQuery, string? culture = null)
        {
            ArgumentNullException.ThrowIfNull(event1);

            ArgumentNullException.ThrowIfNull(event2);

            int similarity = 0;

            similarity += event1.NameSegments().Intersect(event2.NameSegments()).Count();

            similarity += event1.Location.Equals(event2.Location, StringComparison.OrdinalIgnoreCase) ? 2 : 0;

            similarity += event1.Categories(tagQuery, culture).Intersect(event2.Categories(tagQuery, culture)).Count() * 2;

            return similarity;
        }
    }
}
