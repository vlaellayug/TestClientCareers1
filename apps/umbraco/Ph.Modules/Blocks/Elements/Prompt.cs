using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// A prompt entry used by conversational navigation components.
    /// </summary>
    [PublishedModel("itemPrompt")]
    public sealed class Prompt : ElementBase
    {
        public Prompt(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            Heading = content.Value<string>(PhConstants.Content.Heading) ?? string.Empty;
            Image = content.Value<MediaWithCrops>(PhConstants.Content.Image);
            Text = content.Value<string>(PhConstants.Content.Text);
            Link = content.Value<Link>(PhConstants.Content.Link);
        }

        /// <summary>
        /// Gets the heading text shown above the prompt.
        /// </summary>
        [Required]
        public string Heading { get; private set; }

        /// <summary>
        /// Gets the optional image shown alongside the prompt.
        /// </summary>
        [Required]
        [Crop(CropSize.Square_184x184, CropDevice.All)]
        public MediaWithCrops? Image { get; private set; }

        /// <summary>
        /// Gets the prompt text that is surfaced to users.
        /// </summary>
        public string? Text { get; private set; }

        /// <summary>
        /// Gets the optional link used when the prompt should route elsewhere.
        /// </summary>
        public Link? Link { get; private set; }
    }
}
