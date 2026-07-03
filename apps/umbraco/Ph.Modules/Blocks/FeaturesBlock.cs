using Ph.BasePackage.Core;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A block that contains many <see cref="Feature"/> elements
    /// </summary>
    [PublishedModel("blockFeatures")]
    public sealed class FeaturesBlock : IntroTextBlockBase
    {
        public FeaturesBlock(BlockListItemExtended block) : base(block)
        {
            Features = block.ToElementsOf<Feature>("features");
            ColumnLayout = block.Content.Value<int>("columnLayout", defaultValue: 2, fallback: Fallback.ToDefaultValue);
            BackgroundColor = block.Content.Value<string>(PhConstants.Content.BackgroundColor);
        }

        /// <summary>
        /// Gets the number of columns to be used for layout in the features block.
        /// </summary>
        public int ColumnLayout { get; private set; }

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor { get; private set; }

        /// <summary>
        /// Gets the features
        /// </summary>
        public IEnumerable<Feature> Features { get; private set; } = [];
    }
}