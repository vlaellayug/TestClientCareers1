using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.Modules.Extensions;
using System.Xml.Linq;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Rss
{
    /// <summary>
    /// Represents an RSS Feed, channel and items
    /// </summary>
    /// <remarks>See https://validator.w3.org/feed/docs/rss2.html</remarks>
    public sealed class RssFeed
    {
        private readonly static XNamespace nsContent = "http://purl.org/rss/1.0/modules/content/";

        /// <summary>
        /// Instantiates a feed with the title, description and link
        /// </summary>
        /// <param name="title">The feed title</param>
        /// <param name="description">The feed description</param>
        /// <param name="link">The feed absolute URL link</param>
        public RssFeed(string title, string description, Uri link)
        {
            this.Title = title;
            this.Description = description;
            this.Link = link;
            this.Version = "2.0";
            this.Language = "en";
            this.Items = [];
        }

        /// <summary>
        /// Instantiate the feed from the RSS node
        /// </summary>
        /// <param name="node">The RSS node</param>
        public RssFeed(IPublishedContent node)
        {
            ArgumentNullException.ThrowIfNull(node);

            var parent = node.Parent ?? throw new InvalidOperationException("There is no parent node for the passed node");

            this.Title = node.Value<string>("feedTitle") ?? node.Name ?? string.Empty;

            if (string.IsNullOrEmpty(this.Title))
            {
                this.Title = parent.Value<string>("heading") ?? parent.Name ?? string.Empty;
            }

            this.Description = node?.Value<string>("feedDescription") ?? string.Empty;

            if (string.IsNullOrEmpty(this.Description))
            {
                this.Description = parent?.FirstValue<string>("feedDescription", PhConstants.Content.Summary, PhConstants.Content.MetaDescription, PhConstants.Content.BodyText, PhConstants.Content.Heading, "pageName") ?? string.Empty;
            }

            if (parent != null)
            {
                this.Link = new Uri(parent.Url(mode: UrlMode.Absolute), UriKind.Absolute);
                this.Version = "2.0";
                this.Language = Thread.CurrentThread.CurrentCulture.Name;

                if (node != null)
                {
                    var settings = node.SiteSettings();

                    if (settings != null)
                    {
                        this.Copyright = "Copyright " + settings.OrganisationName;
                    }
                }
            }

            this.Items = [];
        }

        /// <summary>
        /// Get or set the RSS version. Defaults to "2.0"
        /// </summary>
        public string Version { get; set; } = "2.0";

        /// <summary>
        /// Gets or sets the feed title - required
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Gets or sets the absolute URL of the feed - required
        /// </summary>
        public Uri? Link { get; set; }

        /// <summary>
        /// Gets or sets the description - required plain text
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the copyright message
        /// </summary>
        public string? Copyright { get; set; }

        /// <summary>
        /// Gets or sets the language code - see https://www.w3.org/TR/REC-html40/struct/dirlang.html#langcodes
        /// </summary>
        public string? Language { get; set; }

        /// <summary>
        /// Gets or sets the channel's publication date
        /// </summary>
        public DateTime? PubDate { get; set; }

        /// <summary>
        /// Gets or sets the last time the content of the channel changed
        /// </summary>
        public DateTime? LastBuildDate { get; set; }

        /// <summary>
        /// Gets or sets the items that comprise each feed item in the channel
        /// </summary>
        public IEnumerable<RssItem> Items { get; set; } = [];

        /// <summary>
        /// Gets whether the feed has items
        /// </summary>
        public bool HasItems => this.Items != null && this.Items.Any();

        /// <summary>
        /// Converts this feed into an XML document
        /// </summary>
        /// <returns>An XDocument that represents the feed</returns>
        public XDocument ToXmlDocument()
        {
            var xml = new XDocument(
                new XElement("rss",
                    new XAttribute("version", this.Version),
                    new XElement("channel",
                    new XElement("title", this.Title),
                    new XElement("link", this.Link?.ToString()),
                    new XElement("description", this.Description),
                    new XElement("copyright", this.Copyright),
                    new XElement("language", this.Language)
                )));

            if (this.HasItems)
            {
                var items = from item in this.Items
                            select new XElement("item",
                                new XElement("title", item.Title),
                                new XElement("description", item.Description),
                                new XElement("link", item.Link),
                                new XElement("guid", item.Guid),
                                new XElement("pubDate", item.PubDate.ToString("R")),
                                new XElement(nsContent + "encoded", new XAttribute(XNamespace.Xmlns + "content", nsContent), new XCData(item.ContentEncoded))
                                );

                if (items != null)
                {
                    var channel = xml.Element("rss")?.Element("channel");

                    channel?.Add(items);
                }
            }

            return xml;
        }
    }
}