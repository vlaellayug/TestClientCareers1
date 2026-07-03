using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules
{
    /// <summary>
    /// Represents a standard piece of content with common properties
    /// </summary>
    public interface IStandardContent : IIntroContent
    {
        /// <summary>
        /// Gets whether this has an image
        /// </summary>
        bool HasImage { get; }

        /// <summary>
        /// Gets whether this has a link
        /// </summary>
        bool HasLink { get; }

        /// <summary>
        /// Gets whether this has any text
        /// </summary>
        bool HasText { get; }

        /// <summary>
        /// Gets the image
        /// </summary>
        MediaWithCrops? Image { get; }

        /// <summary>
        /// Gets whether this content has been personalised
        /// </summary>
        bool IsPersonalised { get; }

        /// <summary>
        /// Gets the link
        /// </summary>
        Link? Link { get; }

        /// <summary>
        /// Gets the plain text
        /// </summary>
        string? Text { get; }
    }

    /// <summary>
    /// Represents common intro content properties
    /// </summary>
    public interface IIntroContent
    {
        /// <summary>
        /// Gets whether there is intro content
        /// </summary>
        bool HasIntroText { get; }

        /// <summary>
        /// Gets the block heading
        /// </summary>
        IHtmlEncodedString Heading { get; }

        /// <summary>
        /// Gets whether to show the heading
        /// </summary>
        bool HasHeading { get; }

        /// <summary>
        /// Gets the intro rich text
        /// </summary>
        RichTextValue? IntroText { get; }

        /// <summary>
        /// Gets whether there is a heading or intro content set
        /// </summary>
        bool HasIntroContent { get; }
    }
}