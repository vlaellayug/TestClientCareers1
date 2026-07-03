using Ph.Modules.Blocks.Elements;
using System.Collections.Concurrent;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Extensions
{
    /// <summary>
    /// Extensions for element type content
    /// </summary>
    public static class ElementExtensions
    {
        public record VisibilityResult(bool IsVisible, bool IsPersonalised);

        /// <summary>
        /// Gets the first content block with the given alias
        /// </summary>
        /// <typeparam name="T">The content block type</typeparam>
        /// <param name="items">The collection to iterate over</param>
        /// <param name="alias">The block alias</param>
        /// <param name="fallback">An optional fallback block when not found</param>
        /// <returns>A block of type T</returns>
        public static T? GetFirstContentBlock<T>(this IEnumerable<IPublishedElement> items, string alias, T? fallback = null) where T : ElementBase
        {
            if (items == null)
            {
                return fallback ?? default;
            }

            var found = items.FirstOrDefault(x => x.ContentType.Alias == alias);

            if (found != null)
            {
                return found as T;
            }

            return fallback ?? default;
        }

        /// <summary>
        /// Checks if the content is visible based on the given <see cref="PersonalisationData"/>
        /// </summary>
        /// <param name="content">The content to check</param>
        /// <param name="data">The personalisation data</param>
        /// <returns>True if the content should be visible based on the passed personalisation data</returns>
        public static bool IsVisibleTo(this IPublishedElement content, PersonalisationData data, bool personalisationEnabled)
        {
            var result = content.IsVisibleOrPersonalisedTo(data, personalisationEnabled);
            return result.IsVisible;
        }

        /// <summary>
        /// Checks if the content should be personalised based on the given <see cref="PersonalisationData"/>. You may still need to perform the personsalisation.
        /// </summary>
        /// <param name="content">The content to check</param>
        /// <param name="data">The personalisation data</param>
        /// <returns>True if the content should be personalised based on the passed personalisation data</returns>
        public static bool IsPersonalisedTo(this IPublishedElement content, PersonalisationData data, bool personalisationEnabled)
        {
            var result = content.IsVisibleOrPersonalisedTo(data, personalisationEnabled);
            return result.IsPersonalised;
        }

        /// <summary>
        /// Checks if the content is visible and/or personalised based on the given <see cref="PersonalisationData"/>
        /// </summary>
        /// <returns>
        /// A <see cref="VisibilityResult"/> where:
        /// - <see cref="VisibilityResult.IsVisible"/> is true if content should be shown  
        /// - <see cref="VisibilityResult.IsPersonalised"/> is true if content should be personalised
        /// </returns>
        public static VisibilityResult IsVisibleOrPersonalisedTo(this IPublishedElement content, PersonalisationData data, bool personalisationEnabled)
        {
            // If there's no content, it can't be visible!
            if (content == null)
                return new VisibilityResult(false, false);

            // If personalisation is disabled, show but don't personalise
            if (!personalisationEnabled)
                return new VisibilityResult(true, false);

            // If there are no personalised categories set on the content, just show it
            if (!content.HasProperty("personalisedTeams") && !content.HasProperty("personalisedLocations"))
                return new VisibilityResult(true, false);

            // If we have no user data, hide it
            if (data == null)
                return new VisibilityResult(false, false);

            // Grab configured teams/locations
            var teamsContent = content
                .Value<IEnumerable<IPublishedContent>>("personalisedTeams")
                ?.Select(x => x.Id)
                ?? [];

            var locationsContent = content
                .Value<IEnumerable<IPublishedContent>>("personalisedLocations")
                ?.Select(x => x.Id)
                ?? [];

            // If no categories specified, show without personalisation
            if (!teamsContent.Any() && !locationsContent.Any())
                return new VisibilityResult(true, false);

            bool andCondition = content.Value<bool>("condition", fallback: Fallback.ToDefaultValue, defaultValue: false);
            int strength = content.Value<int>("personalisedStrength", fallback: Fallback.ToDefaultValue, defaultValue: 1);

            bool ContainsByStrength(ConcurrentDictionary<int, int> viewed, IEnumerable<int> categories)
            {
                int count = 0;
                foreach (var kv in viewed)
                {
                    if (categories.Contains(kv.Key))
                    {
                        count += kv.Value;
                        if (count >= strength) return true;
                    }
                }
                return false;
            }

            if (andCondition)
            {
                bool match = ContainsByStrength(data.ViewedTeamIds, teamsContent)
                             && ContainsByStrength(data.ViewedLocationIds, locationsContent);
                return new VisibilityResult(match, match);
            }
            else
            {
                if (ContainsByStrength(data.ViewedTeamIds, teamsContent)
                    || ContainsByStrength(data.ViewedLocationIds, locationsContent))
                {
                    return new VisibilityResult(true, true);
                }
            }

            return new VisibilityResult(false, false);
        }

        /// <summary>
        /// Determines whether to use 4 column mode for a set of elements
        /// </summary>
        /// <returns>True if four column; otherwise false</returns>
        public static bool IsFourColumn<T>(this IPublishedElement model, IEnumerable<T> elements)
        {
            if (elements == null)
            {
                return false;
            }

            return model.IsFourColumn(elements.Count());
        }

        /// <summary>
        /// Determines whether to use 4 column mode for a given element count
        /// </summary>
        /// <returns>True if four column; otherwise false</returns>
        public static bool IsFourColumn(this IPublishedElement _, int itemCount)
        {
            return itemCount == 4 || itemCount == 8 || itemCount == 16;
        }

        /// <summary>
        /// Determines whether to use 3 column mode for a set of elements
        /// </summary>
        /// <returns>True if three column; otherwise false</returns>
        public static bool IsThreeColumn<T>(this IPublishedElement model, IEnumerable<T> elements)
        {
            if (elements == null)
            {
                return false;
            }

            return model.IsThreeColumn(elements.Count());
        }

        /// <summary>
        /// Determines whether to use 3 column mode for a given element count
        /// </summary>
        /// <returns>True if three column; otherwise false</returns>
        public static bool IsThreeColumn(this IPublishedElement _, int itemCount)
        {
            return itemCount == 3 || itemCount == 6 || itemCount == 9;
        }

        /// <summary>
        /// Determines whether to use 2 column mode for a set of elements
        /// </summary>
        /// <returns>True if two column; otherwise false</returns>
        public static bool IsTwoColumn<T>(this IPublishedElement model, IEnumerable<T> elements)
        {
            if (elements == null)
            {
                return false;
            }

            return model.IsTwoColumn(elements.Count());
        }

        /// <summary>
        /// Determines whether to use 2 column mode for a given element count
        /// </summary>
        /// <returns>True if two column; otherwise false</returns>
        public static bool IsTwoColumn(this IPublishedElement _, int itemCount)
        {
            return itemCount % 2 == 0;
        }
    }
}
