using HtmlAgilityPack;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extensions to the HTML Agility Pack
    /// </summary>
    public static class HtmlAgilityPackExtensions
    {
        /// <summary>
        /// Unwraps the specified tags (removes the tag but keeps the content).
        /// Use this for formatting tags like span, font, u, etc.
        /// </summary>
        /// <remarks>
        /// WARNING: Do not use this for script or style tags, or the code/css will become visible text.
        /// </remarks>
        public static void RemoveUnwantedTags(this HtmlDocument document, params string[] tagsToUnwrap)
        {
            if (document == null || tagsToUnwrap == null || tagsToUnwrap.Length == 0) return;

            var tagsSet = new HashSet<string>(tagsToUnwrap, StringComparer.OrdinalIgnoreCase);

            // Snapshot nodes to list to avoid "Collection Modified" exceptions
            var nodes = document.DocumentNode.Descendants()
                                .Where(n => n.NodeType == HtmlNodeType.Element && tagsSet.Contains(n.Name))
                                .ToList();

            foreach (var node in nodes)
            {
                var parent = node.ParentNode;
                if (parent == null) continue;

                // Move children up
                foreach (var child in node.ChildNodes.ToList()) // Snapshot children
                {
                    parent.InsertBefore(child, node);
                }

                // Remove the empty tag
                parent.RemoveChild(node);
            }
        }

        /// <summary>
        /// Completely removes the tag AND its content.
        /// Use this for script, style, iframe, object, etc.
        /// </summary>
        public static void ScrubTags(this HtmlDocument document, params string[] tagsToRemove)
        {
            if (document == null || tagsToRemove == null || tagsToRemove.Length == 0) return;

            var tagsSet = new HashSet<string>(tagsToRemove, StringComparer.OrdinalIgnoreCase);

            var nodes = document.DocumentNode.Descendants()
                                .Where(n => n.NodeType == HtmlNodeType.Element && tagsSet.Contains(n.Name))
                                .ToList();

            foreach (var node in nodes)
            {
                node.Remove();
            }
        }

        /// <summary>
        /// Removes ALL attributes from the HTML document except those allowed.
        /// Supports wildcards like "data-*" or "aria-*"
        /// </summary>
        public static void RemoveAllAttributes(this HtmlDocument doc, params string[] allowedAttributes)
        {
            if (doc == null) return;

            // Process allowed list to separate exact matches from wildcards
            var allowedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var prefixes = new List<string>();

            if (allowedAttributes != null)
            {
                foreach (var attr in allowedAttributes)
                {
                    if (attr.EndsWith('*'))
                        prefixes.Add(attr.TrimEnd('*')); // Store "data-"
                    else
                        allowedSet.Add(attr);
                }
            }

            // Helper function to check if attribute is allowed
            bool IsAllowed(string attributeName)
            {
                if (allowedSet.Contains(attributeName)) return true;
                // Check wildcards (e.g. does "data-id" start with "data-")
                foreach (var prefix in prefixes)
                {
                    if (attributeName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
                }
                return false;
            }

            // Iterate all elements
            var elements = doc.DocumentNode.Descendants().Where(x => x.NodeType == HtmlNodeType.Element);

            foreach (var node in elements)
            {
                if (!node.HasAttributes) continue;

                // Identify attributes to remove (snapshotting to avoid modification errors)
                var attributesToRemove = node.Attributes
                    .Where(a => !IsAllowed(a.Name))
                    .ToList();

                foreach (var attr in attributesToRemove)
                {
                    node.Attributes.Remove(attr);
                }
            }
        }

        /// <summary>
        /// Replaces an HTML tag with another tag (Case Insensitive)
        /// </summary>
        public static void ReplaceTag(this HtmlDocument document, string tag, string replacement)
        {
            if (document == null || string.IsNullOrEmpty(tag)) return;

            // Find all matching nodes (Case Insensitive)
            var nodesToReplace = document.DocumentNode.Descendants()
                .Where(n => n.Name.Equals(tag, StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var node in nodesToReplace)
            {
                node.Name = replacement;
            }
        }

        /// <summary>
        /// Removes the passed attributes from the HTML Document
        /// </summary>
        /// <param name="doc">The HTML document</param>
        /// <param name="attributes">The attribute names to strip eg. "style", "class" etc.</param>
        public static void RemoveAttributes(this HtmlDocument doc, params string[] attributes)
        {
            if (attributes == null)
            {
                return;
            }

            foreach (var attribute in attributes)
            {
                RemoveAttribute(doc, attribute);
            }
        }

        /// <summary>
        /// Removes an attribute from an HTML document
        /// </summary>
        /// <param name="doc">The HTML document</param>
        /// <param name="attribute">The attribute name eg. "style"</param>
        public static void RemoveAttribute(this HtmlDocument doc, string attribute)
        {
            ArgumentNullException.ThrowIfNull(doc);

            if (string.IsNullOrEmpty(attribute))
            {
                return;
            }

            var elementsWithStyleAttribute = doc.DocumentNode.SelectNodes("//@" + attribute);

            if (elementsWithStyleAttribute != null)
            {
                foreach (var element in elementsWithStyleAttribute)
                {
                    element.Attributes[attribute].Remove();
                }
            }
        }

        /// <summary>
        /// Removes an attribute from an HTML document
        /// </summary>
        /// <param name="doc">The HTML document</param>
        /// <param name="tag">The name of the tag to find the attribute on</param>
        /// <param name="attributes">The attributes to remove eg. "style", "class" etc.</param>
        public static void RemoveAttributesFromNode(this HtmlDocument doc, string tag, params string[] attributes)
        {
            if (attributes == null)
            {
                return;
            }

            foreach (var attribute in attributes)
            {
                RemoveAttributeFromNode(doc, tag, attribute);
            }
        }

        /// <summary>
        /// Removes an attribute from an HTML document
        /// </summary>
        /// <param name="doc">The HTML document</param>
        /// <param name="tag">The name of the tag to find the attribute on</param>
        /// <param name="attribute">The attribute name eg. "style"</param>
        public static void RemoveAttributeFromNode(this HtmlDocument doc, string tag, string attribute)
        {
            ArgumentNullException.ThrowIfNull(doc);

            if (string.IsNullOrEmpty(attribute))
            {
                return;
            }

            var elementsWithAttribute = doc.DocumentNode.SelectNodes("//" + tag + "[@" + attribute + "]");

            if (elementsWithAttribute != null)
            {
                foreach (var element in elementsWithAttribute)
                {
                    element.Attributes[attribute].Remove();
                }
            }
        }

        /// <summary>
        /// Get all nodes that contain a specified attribute
        /// </summary>
        /// <param name="nodes">The nodes to check</param>
        /// <param name="attributeName">The name of the attribute</param>
        /// <returns>The matching nodes</returns>
        public static IEnumerable<HtmlNode> GetNodesWithAttribute(this HtmlNodeCollection nodes, string attributeName)
        {
            return nodes.Where(n => n.Attributes.Contains(attributeName));
        }

        /// <summary>
        /// Removes any HTML tags in the blacklist from the HTML node (including all the tag's descendants)
        /// </summary>
        /// <param name="node">The node to remove the tags from</param>
        /// <param name="tagsBlacklist">The list of tag names to remove</param>
        /// <returns>The node, stripped of the tags</returns>
        public static HtmlNode RemoveTagsFromNode(this HtmlNode node, IEnumerable<string> tagsBlacklist)
        {
            if (tagsBlacklist != null)
            {
                foreach (var tag in tagsBlacklist)
                {
                    var remove = node.SelectNodes(".//" + tag);

                    if (remove != null)
                    {
                        foreach (var item in remove)
                        {
                            item.RemoveAll();
                        }
                    }
                }
            }

            return node;
        }
    }
}