using System.Text.Json;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Models.CultureHq;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks.Rte
{
    /// <summary>
    /// An RTE single block that surfaces one selected CultureHQ story inline in rich text.
    /// </summary>
    /// <remarks>
    /// Mirrors the other RTE single blocks (<c>blockRteEmbedHtml</c>, <c>blockRteQuotation</c>)
    /// but its <c>storyId</c> property is the single-select CultureHQ story picker
    /// (<c>Ph.CultureHqStoryPicker</c> in single mode). The picker stores a single
    /// <c>{ id, snapshot }</c> object — the story id plus a full snapshot taken at selection —
    /// so the story is served from stored data with no CultureHQ call at delivery time.
    /// <see cref="Story"/> is a project (<c>Ph.*</c>) type, so the Content API serialisation
    /// pipeline exposes it automatically as the embedded block's contract.
    /// </remarks>
    [PublishedModel("blockRteEmployeeStory")]
    public sealed class EmployeeStoryBlock : BlockBase
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public EmployeeStoryBlock(BlockListItemExtended block) : base(block)
        {
            Story = ReadStory(block.Content.Value<string>(PhConstants.Content.StoryId));
        }

        /// <summary>
        /// Gets the selected story, or null when nothing is selected.
        /// </summary>
        public Story? Story { get; private set; }

        /// <summary>
        /// Deserialises the single-mode picker's stored value (a single <c>{ id, snapshot }</c>
        /// object) into the snapshot story contract.
        /// </summary>
        private static Story? ReadStory(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<StorySelection>(json, JsonOptions)?.Snapshot;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// The shape the single-mode picker persists: the story id plus a full snapshot of the
        /// story JSON taken at selection time.
        /// </summary>
        private sealed class StorySelection
        {
            public string? Id { get; set; }

            public Story? Snapshot { get; set; }
        }
    }
}
