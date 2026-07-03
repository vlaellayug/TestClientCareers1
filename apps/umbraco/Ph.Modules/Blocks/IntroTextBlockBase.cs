using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Block with heading and intro text
    /// </summary>
    public class IntroTextBlockBase : HeadingBlockBase
    {
        public IntroTextBlockBase(BlockListItemExtended block) : base(block)
        {
            EyebrowText = block.Content.Value<string>(PhConstants.Content.EyebrowText);
            IntroText = block.Content.GetRichText(PhConstants.Content.IntroText);
            ContentAlignment = block.Content.Value<string>(PhConstants.Content.ContentAlignment) ?? PhConstants.Content.Centre;
        }

        /// <summary>
        /// Get the eyebrow text displayed above the heading
        /// </summary>
        public virtual string? EyebrowText { get; set; }

        /// <summary>
        /// Get any introductory rich text./>
        /// </summary>
        public virtual RichTextValue? IntroText { get; set; }

        /// <summary>
        /// Get the content alignment layout
        /// </summary>
        public virtual string? ContentAlignment { get; set; }
    }
}
