using System.Text.Json;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Models.CultureHq;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A block that surfaces a curated selection of CultureHQ stories.
    /// </summary>
    /// <remarks>
    /// Mirrors <see cref="FaqBlock"/> (heading, intro text, alignment, anchor, dark mode)
    /// but replaces the FAQs property with a snapshot of selected CultureHQ stories and adds
    /// a "show as a carousel" toggle. The stories are read from the editor-stored snapshot;
    /// no CultureHQ API call is made at delivery time. The story array order is the editor's
    /// chosen order. Each typed <see cref="Story"/> is a project (<c>Ph.*</c>) type, so the
    /// Content API serialisation pipeline exposes it as the agreed delivery contract.
    /// </remarks>
    [PublishedModel("blockCultureHqStories")]
    public sealed class CultureHqStoriesBlock : IntroTextBlockBase
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public CultureHqStoriesBlock(BlockListItemExtended block) : base(block)
        {
            Stories = ReadStories(block.Content.Value<string>(PhConstants.Content.Stories));
            ShowAsCarousel = block.Content.Value<bool>(PhConstants.Content.ShowAsCarousel);
            ColumnLayout = block.Content.Value<int>(PhConstants.Content.ColumnLayout, defaultValue: 2, fallback: Fallback.ToDefaultValue);
        }

        /// <summary>
        /// Gets the selected stories, in the editor's chosen order.
        /// </summary>
        public IEnumerable<Story> Stories { get; private set; }

        /// <summary>
        /// Gets whether the stories should be rendered as a carousel.
        /// </summary>
        public bool ShowAsCarousel { get; private set; }


        /// <summary>
        /// Gets the number of columns to be used for layout in the blog posts block.
        /// </summary>
        public int ColumnLayout { get; private set; }

        /// <summary>
        /// Deserialises the picker's stored value (an ordered array of selections, each
        /// carrying the story id and its snapshot) into the snapshot story contract.
        /// </summary>
        private static List<Story> ReadStories(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return [];
            }

            try
            {
                var selections = JsonSerializer.Deserialize<List<StorySelection>>(json, JsonOptions);

                return selections is null
                    ? []
                    : selections.Where(s => s.Snapshot is not null).Select(s => s.Snapshot!).ToList();
            }
            catch (JsonException)
            {
                return [];
            }
        }

        /// <summary>
        /// The shape the picker persists per selection: the story id plus a full snapshot of
        /// the story JSON taken at selection time.
        /// </summary>
        private sealed class StorySelection
        {
            public string? Id { get; set; }

            public Story? Snapshot { get; set; }
        }
    }
}
