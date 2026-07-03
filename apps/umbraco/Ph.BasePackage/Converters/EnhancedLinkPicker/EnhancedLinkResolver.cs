using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Extensions;

namespace Ph.BasePackage.Converters.EnhancedLinkPicker
{
    /// <summary>
    /// Resolves the stored Enhanced Link Picker JSON into <see cref="EnhancedLink"/> items.
    /// The link-resolution logic mirrors Umbraco's MultiUrlPickerValueConverter, but reads the
    /// nested <c>fields</c> object and does not depend on a MultiUrlPicker configuration.
    /// </summary>
    public sealed class EnhancedLinkResolver : IEnhancedLinkResolver
    {
        private readonly IPublishedSnapshotAccessor _publishedSnapshotAccessor;
        private readonly IPublishedUrlProvider _publishedUrlProvider;

        /// <summary>Initializes a new instance of the <see cref="EnhancedLinkResolver"/> class.</summary>
        public EnhancedLinkResolver(IPublishedSnapshotAccessor publishedSnapshotAccessor, IPublishedUrlProvider publishedUrlProvider)
        {
            _publishedSnapshotAccessor = publishedSnapshotAccessor;
            _publishedUrlProvider = publishedUrlProvider;
        }

        /// <inheritdoc />
        public IEnumerable<EnhancedLink> Resolve(string? source, bool preview)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                return Enumerable.Empty<EnhancedLink>();
            }

            JArray array;
            try
            {
                array = JArray.Parse(source);
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return Enumerable.Empty<EnhancedLink>();
            }

            var result = new List<EnhancedLink>();
            IPublishedSnapshot? snapshot = null;

            foreach (JToken token in array)
            {
                Dictionary<string, object?>? fields = null;
                if (token["fields"] is JObject fieldsObject)
                {
                    foreach (var property in fieldsObject.Properties())
                    {
                        if (EnhancedLink.ReservedFieldKeys.Contains(property.Name))
                        {
                            continue;
                        }
                        fields ??= new Dictionary<string, object?>();
                        // For the current dropdown field type the value is a string, which ToObject
                        // returns as a CLR string that System.Text.Json serializes cleanly. A future
                        // multi-value field type (e.g. checkbox -> array) must normalize its token to
                        // CLR types here, otherwise a raw Newtonsoft JArray/JObject would reach the
                        // System.Text.Json output pipeline.
                        fields[property.Name] = property.Value.Type == JTokenType.Null
                            ? null
                            : property.Value.ToObject<object?>();
                    }
                }

                var name = token["name"]?.ToString();
                var target = token["target"]?.ToString();
                var url = token["url"]?.ToString();
                var queryString = token["queryString"]?.ToString();
                var udiString = token["udi"]?.ToString();

                LinkType type = LinkType.External;
                GuidUdi? linkUdi = null;
                IPublishedContent? content = null;

                if (!string.IsNullOrWhiteSpace(udiString)
                    && UdiParser.TryParse(udiString, out Udi? udi)
                    && udi is GuidUdi guidUdi)
                {
                    type = guidUdi.EntityType == Constants.UdiEntityType.Media ? LinkType.Media : LinkType.Content;

                    snapshot ??= _publishedSnapshotAccessor.GetRequiredPublishedSnapshot();
                    content = type == LinkType.Media
                        ? snapshot.Media?.GetById(preview, guidUdi.Guid)
                        : snapshot.Content?.GetById(preview, guidUdi.Guid);

                    // Skip links whose target no longer resolves or points to an element type.
                    if (content is null || content.ContentType.ItemType == PublishedItemType.Element)
                    {
                        continue;
                    }

                    linkUdi = guidUdi;

                    // Always reflect the target node's current name and url. The stored name/url
                    // are only a snapshot captured when the link was picked, so renaming or moving
                    // the target node must update the Content API output rather than show stale data.
                    name = content.Name;
                    url = content.Url(_publishedUrlProvider);
                }

                result.Add(new EnhancedLink
                {
                    Link = new Link
                    {
                        Name = name,
                        Target = target,
                        Type = type,
                        Udi = linkUdi,
                        Content = content,
                        Url = url is null && queryString is null ? null : (url ?? string.Empty) + (queryString ?? string.Empty),
                    },
                    Fields = fields,
                });
            }

            return result;
        }
    }
}
