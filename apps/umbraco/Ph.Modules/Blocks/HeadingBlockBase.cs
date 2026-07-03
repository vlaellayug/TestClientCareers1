using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Basic block with heading support
    /// </summary>
    public class HeadingBlockBase : BlockBase
    {
        public HeadingBlockBase(BlockListItemExtended block) : base(block)
        {
            Heading = block.Content.Value<IHtmlEncodedString>(PhConstants.Content.Heading) ?? EmptyHtmlEncodedString.Value;
        }

        /// <summary>
        /// Get the heading text
        /// </summary>
        /// <remarks>
        /// This is now HTML encoded string so we can easily swap to headings that contain HTML formattings
        /// </remarks>
        [Required]
        public virtual IHtmlEncodedString Heading { get; set; } = EmptyHtmlEncodedString.Value;

        /// <summary>
        /// Gets whether to hide the heading field
        /// </summary>
        public bool HideHeading => Content.Value<bool>(PhConstants.Content.HideHeading);
    }
}
