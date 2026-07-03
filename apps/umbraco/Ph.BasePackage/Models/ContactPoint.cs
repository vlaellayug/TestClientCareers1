using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents a telephone contact point
    /// </summary>
    /// <remarks>
    /// See https://developers.google.com/search/docs/data-types/corporate-contacts
    /// </remarks>
    public sealed class ContactPoint
    {
        /// <summary>
        /// Instantiates an empty contact point
        /// </summary>
        public ContactPoint(IPublishedContent content)
        {
            if (content != null)
            {
                this.Telephone = content.Value<string>("telephone");
                this.ContacType = content.Value<string>("contactType");
                this.ContactOption = content.Value<string>("contactOption")?.Replace(" ", null);
            }
        }

        /// <summary>
        /// Get or set the international telephone number
        /// </summary>
        public string? Telephone { get; set; }

        /// <summary>
        /// Ger or set the type of contact this is
        /// </summary>
        public string? ContacType { get; set; }

        /// <summary>
        /// Get or set any contact option
        /// </summary>
        public string? ContactOption { get; set; }
    }
}