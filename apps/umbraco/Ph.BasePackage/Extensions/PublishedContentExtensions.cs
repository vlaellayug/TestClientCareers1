using System.Collections;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.BasePackage.Helpers;
using Schema.NET;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;
using Constants = Umbraco.Cms.Core.Constants;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extensions for any type of PublishedContent
    /// </summary>
    public static class PublishedContentExtensions
    {
        /// <summary>
        /// Gets whether this content has a template associated with it
        /// </summary>
        /// <param name="content">The content to check</param>
        /// <returns>Returns true if it has a template otherwise false</returns>
        public static bool HasTemplate(this IPublishedContent content) => content.TemplateId > 0;

        /// <summary>
        /// Gets whether this document should appear in the menu
        /// </summary>
        /// <param name="content">The content to check</param>
        /// <returns>True if it should otherwise false</returns>
        public static bool IsInMenu(this IPublishedContent content) => content.HasTemplate() && content.IsVisible() && content.IsPublished();

        /// <summary>
        /// Check whether this content should appear in the site map
        /// </summary>
        /// <param name="content">The content to check</param>
        /// <returns>True if it should, otherwise false</returns>
        public static bool IsInSiteMap(this IPublishedContent content) => !content.Value<bool>(PhConstants.Content.HideFromSitemap, defaultValue: false) && content.HasTemplate();

        /// <summary>
        /// Check whether this content is indexable (searchable)
        /// </summary>
        /// <param name="content">The content to check</param>
        /// <returns>True if indexable, otherwise false</returns>
        public static bool IsIndexable(this IPublishedContent content) => !content.Value<bool>(PhConstants.Content.DoNotIndex, defaultValue: false);

        /// <summary>
        /// Quick way to check if published content is media
        /// </summary>
        /// <param name="node">The content instance</param>
        /// <returns>True if content type is media</returns>
        public static bool IsMedia(this IPublishedContent node) => node.ItemType == PublishedItemType.Media;

        /// <summary>
        /// Quick way to check if this published content is content
        /// </summary>
        /// <param name="node">The content instance</param>
        /// <returns>True if content type is content</returns>
        public static bool IsContent(this IPublishedContent node) => node.ItemType == PublishedItemType.Content;

        /// <summary>
        /// Checks whether the content has a published URL for a given culture. <seealso cref="HasUrl(IPublishedContent)"/>
        /// </summary>
        /// <param name="node">The content instance</param>
        /// <param name="culture">The culture to check</param>
        /// <returns>True if there is a URL for this content in this culture; otherwise false</returns>
        public static bool HasUrlFor(this IPublishedContent node, string? culture)
        {
            string url = node.Url(culture);
            return !string.IsNullOrEmpty(url) && url != "#";
        }

        /// <summary>
        /// Checks whether the content has a published URL for the current culture. <seealso cref="HasUrlFor(IPublishedContent, string?)"/>
        /// </summary>
        /// <param name="node">The content instance</param>
        /// <param name="culture">The culture to check</param>
        /// <returns>True if there is a URL for this content in current culture; otherwise false</returns>
        public static bool HasUrl(this IPublishedContent node)
        {
            string url = node.Url();
            return !string.IsNullOrEmpty(url) && url != "#";
        }

        /// <summary>
        /// Gets whether this is an SVG file
        /// </summary>
        /// <param name="node">The content</param>
        /// <returns>True if it is an SVG, otherwise false</returns>
        public static bool IsSvg(this IPublishedContent? node)
        {
            return node?.ContentType?.Alias == Constants.Conventions.MediaTypes.VectorGraphicsAlias;
        }

        /// <summary>
        /// Gets the raw SVG content from a media item for inlining into HTML.
        /// Returns null if the media is not an SVG or if the content cannot be read.
        /// </summary>
        /// <param name="media">The media content (must be an SVG)</param>
        /// <param name="mediaFileManager">The media file manager to use for reading the file</param>
        /// <returns>The raw SVG content as a string, or null if not an SVG or cannot be read</returns>
        public static string? GetSvgContent(this IPublishedContent? media, MediaFileManager mediaFileManager)
        {
            if (media == null || !media.IsSvg() || mediaFileManager == null)
            {
                return null;
            }

            try
            {
                var filePath = media.Value<string>(Constants.Conventions.Media.File);

                if (string.IsNullOrEmpty(filePath))
                {
                    return null;
                }

                using var stream = mediaFileManager.FileSystem.OpenFile(filePath);
                using var reader = new StreamReader(stream, Encoding.UTF8);
                return reader.ReadToEnd();
            }
            catch
            {
                // If we can't read the file, return null
                return null;
            }
        }

        /// <summary>
        /// Gets whether this is media with a GIF extension
        /// </summary>
        /// <param name="node">The content</param>
        /// <returns>True if it is a GIF, otherwise false</returns>
        public static bool IsGif(this IPublishedContent? node)
        {
            if (node == null)
            {
                return false;
            }

            return node.IsMedia() && Path.GetExtension(node.Url()).Equals(".gif", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Gets the Id, Name and DocType Alias of the content
        /// </summary>
        /// <param name="content">The published content</param>
        /// <returns>Content details</returns>
        public static string ToDebugString(this IPublishedContent content)
        {
            return string.Format("Id: {0}, Name: {1}, Alias: {2}, Type: {3}", content.Id, content.Name, content.ContentType.Alias, content.ContentType.ItemType);
        }

        /// <summary>
        /// Gets the home page relative to the current content
        /// </summary>
        /// <param name="content">The current content</param>
        /// <returns>The root node of the site</returns>
        public static IPublishedContent HomePage(this IPublishedContent content) => content.Root() ?? GetHomePageFixed() ?? throw new InvalidOperationException("Cannot find Home Page - please check it is published");

        /// <summary>
        /// Gets the home page typed
        /// </summary>
        /// <typeparam name="T">The type of the home page</typeparam>
        /// <param name="content">The current content</param>
        /// <returns>The root node typed</returns>
        public static T HomePage<T>(this IPublishedContent content) where T : class, IPublishedContent
        {
            return content.HomePage() as T ?? GetHomePageFixed() as T ?? throw new InvalidOperationException("Cannot find Home Page - please check it is published");
        }

        /// <summary>
        /// Gets the home page using the <see cref="IUmbracoContextAccessor"/>
        /// </summary>
        /// <remarks>
        /// This is hacky but required for edge-cases when preview mode doesn't return a home page when a parent node is unpublished etc.
        /// </remarks>
        private static IPublishedContent? GetHomePageFixed()
        {
            return StaticServiceProvider.Instance.GetRequiredService<IUmbracoContextAccessor>().GetRequiredUmbracoContext().Content?.GetById(PhConstants.Content.HomePageKey);
        }

        /// <summary>
        /// Gets the value from the first alias found that has a value
        /// </summary>
        /// <typeparam name="T">The return type of your content</typeparam>
        /// <param name="content">The content to act upon</param>
        /// <param name="aliases">A list of property name aliases to check</param>
        /// <returns>The content for the first alias that has a value</returns>
        /// <example>
        /// var image = Model.Content.GetFirstPropertyWithValue&lt;IPublishedContent&gt;("image", "leftPaneImage", "mastImage");
        /// </example>
        public static T? FirstValue<T>(this IPublishedContent content, params string[] aliases)
        {
            ArgumentNullException.ThrowIfNull(aliases);

            foreach (string alias in aliases)
            {
                if (content.HasValue(alias))
                {
                    return content.Value<T>(alias);
                }
            }

            return default;
        }

        /// <summary>
        /// Gets the string value from the first alias found that has a value. You can use "pageName" for the page name.
        /// </summary>
        /// <param name="content">The content to act upon</param>
        /// <param name="aliases">A list of property name aliases to check</param>
        /// <returns>The content for the first alias that has a value</returns>
        public static string FirstValue(this IPublishedContent content, params string[] aliases)
        {
            ArgumentNullException.ThrowIfNull(aliases);

            foreach (string alias in aliases)
            {
                if (alias.InvariantEquals("pageName"))
                {
                    return content?.Name ?? string.Empty;
                }

                if (content.HasValue(alias))
                {
                    return content.Value<string>(alias) ?? string.Empty;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Gets all child nodes of the node and if there aren't any returns an empty collection
        /// </summary>
        /// <param name="content">The current content</param>
        /// <param name="culture">The optional culture</param>
        /// <returns></returns>
        public static IEnumerable<IPublishedContent> ChildrenCollection(this IPublishedContent content, string? culture = null) => content.Children(culture) ?? [];

        /// <summary>
        /// Gets the parent and, if this is null, returns itself. Basically to avoid null reference.
        /// </summary>
        /// <param name="content">The current content</param>
        public static IPublishedContent ParentOrSelf(this IPublishedContent content) => content.Parent ?? content;

        /// <summary>
        /// Converts a collection of published content to an HTML Select List with Node ID for value
        /// </summary>
        /// <param name="nodes">The nodes to convert</param>
        /// <param name="selectedValue">The value of the selected item</param>
        /// <returns>A Select List</returns>
        public static SelectList ToSelectList(this IEnumerable<IPublishedContent> nodes, object? selectedValue)
        {
            return new SelectList(nodes.Select(item => new { Value = item.Id, Text = item.Name }), "Value", "Text", selectedValue);
        }

        /// <summary>
        /// Converts a collection of published content to an HTML Select List with GUID for value
        /// </summary>
        /// <param name="nodes">The nodes to convert</param>
        /// <param name="selectedValue">The value of the selected item</param>
        /// <returns>A Select List</returns>
        public static SelectList ToSelectListGuids(this IEnumerable<IPublishedContent> nodes, object? selectedValue)
        {
            return new SelectList(nodes.Select(item => new { Value = item.Key, Text = item.Name }), "Value", "Text", selectedValue);
        }

        /// <summary>
        /// Converts a collection of published content to an HTML Multi Select List with IDs for value
        /// </summary>
        /// <param name="nodes">The nodes to convert</param>
        /// <param name="selectedValues">The selected values</param>
        /// <returns>A Multi Select List</returns>
        public static MultiSelectList ToMultiSelectList(this IEnumerable<IPublishedContent> nodes, IEnumerable selectedValues)
        {
            return new MultiSelectList(nodes.Select(item => new { Value = item.Id, Text = item.Name }), "Value", "Text", selectedValues);
        }

        /// <summary>
        /// Converts a collection of published content to an HTML Multi Select List with GUIDs for values
        /// </summary>
        /// <param name="nodes">The nodes to convert</param>
        /// <param name="selectedValues">The selected values</param>
        /// <returns>A Multi Select List</returns>
        public static MultiSelectList ToMultiSelectListGuids(this IEnumerable<IPublishedContent> nodes, IEnumerable selectedValues)
        {
            return new MultiSelectList(nodes.Select(item => new { Value = item.Key, Text = item.Name }), "Value", "Text", selectedValues);
        }

        /// <summary>
        /// Converts a list of published content to a comma-separated string of UDI values suitable for using with the content service
        /// </summary>
        /// <param name="content">The published content</param>
        /// <returns>A CSV string of UID values eg. umb://document/56c0f0ef0ac74b58ae1cce16db1476af,umb://document/5cbac9249ffa4f5ab4f5e0db1599a75b</returns>
        public static string? ToUdiCsv(this IEnumerable<IPublishedContent> content)
        {
            return content != null ? string.Join(",", content.Select(c => Udi.Create(Constants.UdiEntityType.Document, c.Key))) : null;
        }

        /// <summary>
        /// Converts a list of content to a comma-separated string of UDI values suitable for using with the content service
        /// </summary>
        /// <param name="content">The content</param>
        /// <returns>A CSV string of UID values eg. umb://document/56c0f0ef0ac74b58ae1cce16db1476af,umb://document/5cbac9249ffa4f5ab4f5e0db1599a75b</returns>
        public static string? ToUdiCsv(this IEnumerable<IContent> content)
        {
            return content != null ? string.Join(",", content.Select(c => Udi.Create(Constants.UdiEntityType.Document, c.Key))) : null;
        }

        /// <summary>
        /// Converts a list of GUIDs to a list of comma-separated UDI values suitable for using with the content service
        /// </summary>
        /// <param name="guids">The list of GUIDs</param>
        /// <returns>A CSV string of UID values eg. umb://document/56c0f0ef0ac74b58ae1cce16db1476af,umb://document/5cbac9249ffa4f5ab4f5e0db1599a75b</returns>
        public static string? ToUdiCsv(this IEnumerable<Guid> guids)
        {
            return guids != null ? string.Join(",", guids.Select(g => Udi.Create(Constants.UdiEntityType.Document, g))) : null;
        }

        /// <summary>
        /// Converts a published content Image to an Schema.Org ImageObject
        /// </summary>
        /// <param name="imageContent">The image content</param>
        /// <param name="httpContext">The HTTP context</param>
        /// <returns>https://schema.org/ImageObject or null if not found</returns>
        public static ImageObject ToImageObject(this IPublishedContent imageContent, HttpContext httpContext)
        {
            if (imageContent == null)
            {
                return new ImageObject();
            }

            if (!imageContent.HasProperty(Constants.Conventions.Media.File))
            {
                return new ImageObject();
            }

            int width = imageContent.Value<int>(Constants.Conventions.Media.Width);
            int height = imageContent.Value<int>(Constants.Conventions.Media.Height);

            var imageObject = new ImageObject()
            {
                Url = UriHelper.MakeAbsoluteUri(imageContent.Url(), httpContext),
                Width = new QuantitativeValue() { Value = width },
                Height = new QuantitativeValue() { Value = height }
            };

            return imageObject;
        }
    }
}