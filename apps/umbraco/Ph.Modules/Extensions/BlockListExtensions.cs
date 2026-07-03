using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Extensions
{
    /// <summary>
    /// Extensions for the block list editor
    /// </summary>
    public static class BlockListExtensions
    {
        /// <summary>
        /// Checks if the block is visible based on the given <see cref="PersonalisationData"/>
        /// </summary>
        /// <param name="block">The block to check</param>
        /// <param name="data">The personalisation data</param>
        /// <param name="personalisationEnabled">Whether personalisation is enabled or not</param>
        /// <param name="useSettings">Whether to get the personalisation settings from the block Settings or Content (default == Settings)</param>
        /// <returns>True if the content should be visible based on the passed personalisation data</returns>
        public static bool IsVisibleTo(this BlockListItem block, PersonalisationData data, bool personalisationEnabled, out bool isPersonalised, bool useSettings = true)
        {
            isPersonalised = false; // default to not personalised

            if (block == null)
            {
                return false;
            }

            if (useSettings)
            {
                if (block.Settings == null) // if there are no settings it should be visible
                {
                    return true;
                }

                var result = block.Settings.IsVisibleOrPersonalisedTo(data, personalisationEnabled);
                isPersonalised = result.IsPersonalised;
                return result.IsVisible;
            }
            else
            {
                if (block.Content == null)
                {
                    return false;
                }

                var result = block.Content.IsVisibleOrPersonalisedTo(data, personalisationEnabled);
                isPersonalised = result.IsPersonalised;
                return result.IsVisible;
            }
        }

        /// <summary>
        /// Checks if the block should be personalised based on the given <see cref="PersonalisationData"/>
        /// </summary>
        /// <param name="block">The block to check</param>
        /// <param name="data">The personalisation data</param>
        /// <param name="personalisationEnabled">Whether personalisation is enabled or not</param>
        /// <param name="useSettings">Whether to get the personalisation settings from the block Settings or Content (default == Settings)</param>
        /// <returns>True if the content should be personalised based on the passed personalisation data</returns>
        public static bool IsPersonalisedTo(this BlockListItem block, PersonalisationData data, bool personalisationEnabled, bool useSettings = true)
        {
            if (block == null)
            {
                return false;
            }

            if (useSettings)
            {
                if (block.Settings == null) // if there are no settings it should be visible
                {
                    return true;
                }

                return block.Settings.IsPersonalisedTo(data, personalisationEnabled);
            }
            else
            {
                if (block.Content == null)
                {
                    return false;
                }

                return block.Content.IsPersonalisedTo(data, personalisationEnabled);
            }
        }

        /// <summary>
        /// Gets any nested elements within the block and returns them as <typeparamref name="T"/>
        /// </summary>
        /// <typeparam name="T">The type to convert the child elements to</typeparam>
        /// <param name="model">The block list model</param>
        /// <returns>An enumerable of T</returns>
        public static IEnumerable<T> ToElementsOf<T>(this BlockListModel model) where T : IPublishedElement
        {
            return model?.Select(x => (T)x.Content) ?? [];
        }

        /// <summary>
        /// Gets any nested elements within the block content from the given property alias and returns them as <typeparamref name="T"/>
        /// </summary>
        /// <typeparam name="T">The type to convert the child elements to</typeparam>
        /// <param name="block">The block list item</param>
        /// <param name="alias">The property alias</param>
        /// <returns>An enumerable of T</returns>
        public static IEnumerable<T> ToElementsOf<T>(this BlockListItem block, string alias) where T : IPublishedElement
        {
            return block.Content.Value<BlockListModel>(alias)?.ToElementsOf<T>() ?? [];
        }

        /// <summary>
        /// Gets any nested elements within the element content from the given property alias and returns them as <typeparamref name="T"/>
        /// </summary>
        /// <typeparam name="T">The type to convert the child elements to</typeparam>
        /// <param name="element">The element item</param>
        /// <param name="alias">The property alias</param>
        /// <returns>An enumerable of T</returns>
        public static IEnumerable<T> ToElementsOf<T>(this IPublishedElement element, string alias) where T : IPublishedElement
        {
            return element.Value<BlockListModel>(alias)?.ToElementsOf<T>() ?? [];
        }

        /// <summary>
        /// Gets any nested content pages within the block content from the given property alias and returns them as <typeparamref name="T"/>
        /// </summary>
        /// <typeparam name="T">The type to convert the child content to</typeparam>
        /// <param name="block">The block list item</param>
        /// <param name="alias">The property alias</param>
        /// <returns>An enumerable of T</returns>
        public static IEnumerable<T> ToContentOf<T>(this BlockListItem block, string alias) where T : IPublishedContent
        {
            return block.Content.Value<IEnumerable<IPublishedContent>>(alias)?.Cast<T>() ?? [];
        }
    }
}
