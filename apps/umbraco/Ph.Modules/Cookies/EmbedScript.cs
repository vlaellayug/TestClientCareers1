using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Html;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Cookies
{
    /// <summary>
    /// Represents a block list item that contains a client-embedded script
    /// </summary>
    public sealed class EmbedScript
    {
        /// <summary>
        /// Populate the embed script from content
        /// </summary>
        /// <param name="content">The page content</param>
        /// <param name="contentQuery">The published content query necessary to lookup the underlying code</param>
        public EmbedScript(IPublishedElement content, IPublishedContentQuery contentQuery)
        {
            ArgumentNullException.ThrowIfNull(contentQuery);

            this.Description = content.Value<string>("description") ?? String.Empty;
            this.Script = new HtmlString(content.Value<string>("script")?.Trim() ?? string.Empty);
            this.Position = content.Value<string>("pagePosition") ?? String.Empty;

            var document = content.Value<IPublishedContent>("cookieClassification");

            if (document != null)
            {
                this.Classification = document.Name ?? "[Classification]";
                this.Code = document.Value<string>("code") ?? String.Empty;
            }
            else
            {
                this.Classification = "[Not Configured]";
                this.Code = String.Empty;
            }
        }

        public EmbedScript(string desciption, string classification, string code, string script, PagePosition position)
        {
            if (string.IsNullOrEmpty(code))
            {
                throw new ArgumentNullException(nameof(code));
            }

            this.Description = desciption;
            this.Classification = classification;
            this.Code = code;
            this.Script = new HtmlString(script ?? string.Empty);
            this.Position = position.ToString();
        }

        /// <summary>
        /// The description of what this script is
        /// </summary>
        [JsonIgnore]
        public string Description { get; private set; } = string.Empty;

        /// <summary>
        /// The cookie classification title
        /// </summary>
        /// <remarks>
        /// Based of https://community.cookiepro.com/s/article/UUID-91049ba1-62b7-f7d3-8582-e3b36fadb7c9
        /// </remarks>
        [JsonPropertyName("classification")]
        public string Classification { get; private set; }

        /// <summary>
        /// The cookie classification code (used in cookies etc)
        /// </summary>
        [JsonPropertyName("code")]
        public string Code { get; private set; }

        /// <summary>
        /// The JavaScript / HTML code to embed
        /// </summary>
        [JsonIgnore]
        public IHtmlContent Script { get; private set; }

        [JsonPropertyName("scriptEncoded")]
        public string ScriptEncoded => this.Script.ToHtmlString();

        /// <summary>
        /// The page position where the script should be placed in the document
        /// </summary>
        [JsonPropertyName("position")]
        public string Position { get; private set; }
    }
}
