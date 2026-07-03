using HtmlAgilityPack;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.Import.Core.Models;
using System.Text.RegularExpressions;
using Umbraco.Cms.Core.Security;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Used for cleaning HTML of undesirable markup that many systems return
    /// </summary>
    /// <remarks>
    /// You can override or replace this or inject different configuration options via DI.
    /// </remarks>
    public partial class DefaultHtmlCleaner : IHtmlCleaner
    {
        private static readonly Regex StripEmptyParagraphsRegex = StripEmptyParagraphsGeneratedRegex();
        private static readonly Regex StripTrailingBreaksRegex = StripTrailingBreaksGeneratedRegex();
        private static readonly Regex HeadingTagRegex = HeadingGeneratedRegex();
        private static readonly Regex StripEmptyHeadingsRegex = StripEmptyHeadingsGeneratedRegex();

        // Block tags that should trigger a container div unwrap
        private static readonly HashSet<string> BlockTags = new(StringComparer.OrdinalIgnoreCase)
        {
            "address","article","aside","blockquote","div","dl","fieldset","figcaption","figure","footer","form",
            "h1","h2","h3","h4","h5","h6","header","hr","li","main","nav","ol","p","pre","section","table","tbody",
            "thead","tfoot","tr","td","th","ul","dd","dt","video", "iframe"
        };

        private static readonly HashSet<string> InlineTags = new(StringComparer.OrdinalIgnoreCase)
        {
            "a", "b", "strong", "i", "em", "u", "span", "sub", "sup", "label", "abbr", "br", "cite", "code", "small", "big", "mark", "time"
        };

        // Tags that should be skipped during the "Wrap Loose Text" phase to preserve structure
        private static readonly HashSet<string> StructureTags = new(StringComparer.OrdinalIgnoreCase)
        {
            "table","tbody","thead","tfoot","tr","td","th","ul","ol"
        };

        private readonly IHtmlSanitizer sanitizer;
        private static readonly char[] separator = [' '];

        public DefaultHtmlCleaner(IHtmlSanitizer htmlSanitizer, IOptions<HtmlCleanerOptions> cleanerConfig)
        {
            this.sanitizer = htmlSanitizer ?? throw new ArgumentNullException(nameof(htmlSanitizer));
            this.Config = cleanerConfig.Value ?? new HtmlCleanerOptions();
        }

        /// <summary>
        /// Gets the current configuration
        /// </summary>
        public HtmlCleanerOptions Config { get; }

        /// <summary>
        /// Cleans the passed in HTML by stripping unwanted tags and makes suitable for indexing
        /// </summary>
        /// <param name="html">The HTML to clean</param>
        /// <param name="options">The options. If none passed then defaults are used. See <see cref="HtmlCleanerOptions"/>.</param>
        /// <returns>A cleaned string</returns>
        public virtual string CleanHtml(string? html, HtmlCleanerOptions? options = null)
        {
            if (string.IsNullOrEmpty(html))
            {
                return string.Empty;
            }

            options ??= this.Config;

            var doc = new HtmlDocument
            {
                OptionFixNestedTags = options.FixNestedTags
            };
            doc.LoadHtml(html);

            // Remove /scrub unwanted tags and strip attributes (allow-list)
            doc.ScrubTags(options.TagsToScrub);
            doc.RemoveUnwantedTags(options.TagsToUnwrap);
            ApplyAttributeAllowList(doc, options);

            // Normalize tags (<b>/<i>, headings)
            doc.ReplaceTag("b", "strong");
            doc.ReplaceTag("i", "em");

            var preferredHeading = options.PreferredHeadingTag;

            if (!string.IsNullOrEmpty(preferredHeading))
            {
                foreach (var heading in options.HeadingTagsToReplace)
                {
                    doc.ReplaceTag(heading, preferredHeading);
                }
            }

            // Smart div handling: unwrap container divs with blocks; turn inline-only divs into <p> if requested
            NormalizeDivs(doc, options.ReplaceDivsWithParagraphs);

            // Handle <br> tags based on BreakHandling setting
            HandleBreaks(doc, options.BreakHandling);

            // Ensure stray text nodes become block-level paragraphs
            WrapLooseTextNodesAsParagraphs(doc);

            // Harden existing anchors: add rel for target=_blank
            HardenExternalLinks(doc);

            // Serialize → whitespace/empty-p cleanup → sanitize LAST
            var content = doc.DocumentNode.InnerHtml;

            if (!string.IsNullOrEmpty(content))
            {
                if (options.StripEmptyParagraphs)
                {
                    content = StripEmptyParagraphsRegex.Replace(content, string.Empty);
                }

                if (options.StripEmptyHeadings)
                {
                    content = StripEmptyHeadingsRegex.Replace(content, string.Empty);
                }

                if (options.StripTrailingBreaks)
                {
                    content = StripTrailingBreaksRegex.Replace(content, string.Empty);
                }

                if (options.CompactWhitespace)
                {
                    content = content.CompactWhitespace();
                }

                if (options.SanitizeHtml)
                {
                    content = sanitizer.Sanitize(content);
                }
            }

            return content;
        }

        private static void NormalizeDivs(HtmlDocument doc, bool replaceInlineDivsWithParagraphs)
        {
            var divs = doc.DocumentNode.SelectNodes("//div");
            if (divs == null) return;

            // Snapshot because we’ll mutate the tree
            foreach (var div in divs.ToList())
            {
                if (ContainsBlockDescendant(div))
                {
                    // Unwrap container divs (move children up and remove wrapper)
                    var parent = div.ParentNode;
                    if (parent == null) continue;

                    foreach (var child in div.ChildNodes.ToList())
                    {
                        parent.InsertBefore(child, div);
                    }

                    div.Remove();
                }
                else if (replaceInlineDivsWithParagraphs)
                {
                    // No block descendants → treat as inline container and turn into <p>
                    div.Name = "p";
                }
            }
        }

        private static void RemoveBreaks(HtmlDocument doc)
        {
            // First: split paragraphs on <br>
            var paragraphs = doc.DocumentNode.SelectNodes("//p");
            if (paragraphs != null)
            {
                foreach (var p in paragraphs.ToList()) // snapshot
                {
                    SplitParagraphOnBreaks(doc, p);
                }
            }

            // Second: any remaining <br> (outside <p>) become spaces
            var brs = doc.DocumentNode.SelectNodes("//br");
            if (brs == null) return;

            foreach (var br in brs.ToList())
            {
                var parent = br.ParentNode;
                if (parent == null) continue;

                var space = doc.CreateTextNode(" ");
                parent.ReplaceChild(space, br);
            }
        }

        private static void WrapLooseTextNodesAsParagraphs(HtmlDocument doc)
        {
            // 1. Identify all container elements. 
            var containers = new List<HtmlNode> { doc.DocumentNode };
            var otherNodes = doc.DocumentNode.SelectNodes("//*[text() or *]");
            if (otherNodes != null)
            {
                containers.AddRange(otherNodes);
            }

            foreach (var container in containers)
            {
                // ... (Skip checks: li, pre, etc. remain the same) ...
                if (string.Equals(container.Name, "li", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.Equals(container.Name, "pre", StringComparison.OrdinalIgnoreCase)) continue;
                if (InlineTags.Contains(container.Name)) continue;
                if (string.Equals(container.Name, "p", StringComparison.OrdinalIgnoreCase)) continue;
                if (HeadingTagRegex.IsMatch(container.Name)) continue;
                if (StructureTags.Contains(container.Name)) continue;

                var nodesToWrap = new List<HtmlNode>();
                var children = container.ChildNodes.ToList();

                foreach (var child in children)
                {
                    if (child.NodeType == HtmlNodeType.Comment) continue;

                    // FIX: Only treat as inline if it is Text OR (InlineTag AND has no block children)
                    // This prevents wrapping <span><p>...</p></span> in another <p>
                    bool isInline = child.NodeType == HtmlNodeType.Text ||
                                   (InlineTags.Contains(child.Name) && !ContainsBlockDescendant(child));

                    // Handle Whitespace
                    if (child.NodeType == HtmlNodeType.Text && string.IsNullOrWhiteSpace(child.InnerText))
                    {
                        if (nodesToWrap.Count > 0) nodesToWrap.Add(child);
                        continue;
                    }

                    if (isInline)
                    {
                        nodesToWrap.Add(child);
                    }
                    else
                    {
                        // We hit a block element (or an inline element containing a block). 
                        // Flush any accumulated inline nodes.
                        FlushNodesToParagraph(doc, container, nodesToWrap);
                    }
                }

                // Final flush
                FlushNodesToParagraph(doc, container, nodesToWrap);
            }
        }

        private static void FlushNodesToParagraph(HtmlDocument doc, HtmlNode container, List<HtmlNode> nodes)
        {
            if (nodes.Count == 0) return;

            // Create the paragraph
            var p = doc.CreateElement("p");

            // Find the insertion point (before the first node in our list)
            var firstNode = nodes[0];

            // Insert the empty <p> into the container first
            container.InsertBefore(p, firstNode);

            // Move nodes into the paragraph
            foreach (var node in nodes)
            {
                // Explicitly remove the node from the container first.
                // This prevents HAP from accidentally cloning the text node if it's attached to the root.
                node.Remove();
                p.AppendChild(node);
            }

            nodes.Clear();
        }

        private static void HardenExternalLinks(HtmlDocument doc)
        {
            var anchors = doc.DocumentNode.SelectNodes("//a[@target='_blank']") ?? Enumerable.Empty<HtmlNode>();
            foreach (var a in anchors)
            {
                var rel = a.GetAttributeValue("rel", string.Empty);
                var parts = new HashSet<string>(rel.Split(separator, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase)
                {
                    "noopener",
                    "noreferrer"
                };

                a.SetAttributeValue("rel", string.Join(" ", parts));
            }
        }

        private static void SplitParagraphOnBreaks(HtmlDocument doc, HtmlNode paragraph)
        {
            var parent = paragraph.ParentNode;
            if (parent == null) return;

            var currentSegmentNodes = new List<HtmlNode>();
            var newParagraphs = new List<HtmlNode>();

            void FlushSegment()
            {
                if (currentSegmentNodes.Count == 0)
                {
                    return;
                }

                // Only create a paragraph if there is non-whitespace content
                bool hasMeaningfulContent = currentSegmentNodes.Any(n =>
                    n.NodeType != HtmlNodeType.Text ||
                    !string.IsNullOrWhiteSpace(n.InnerText));

                if (!hasMeaningfulContent)
                {
                    currentSegmentNodes.Clear();
                    return;
                }

                var newP = doc.CreateElement("p");
                foreach (var node in currentSegmentNodes)
                {
                    node.Remove();        // detach from original parent
                    newP.AppendChild(node);
                }

                newParagraphs.Add(newP);
                currentSegmentNodes.Clear();
            }

            var children = paragraph.ChildNodes.ToList();
            foreach (var child in children)
            {
                if (child.Name.Equals("br", StringComparison.OrdinalIgnoreCase))
                {
                    // Split point: remove the <br> and flush current segment
                    child.Remove();
                    FlushSegment();
                }
                else
                {
                    currentSegmentNodes.Add(child);
                }
            }

            // Flush trailing content after the last <br>
            FlushSegment();

            // If there were no <br> or no meaningful content segments, leave <p> as-is
            if (newParagraphs.Count == 0)
            {
                return;
            }

            // Insert the new paragraphs where the original <p> was
            var firstNew = newParagraphs[0];
            parent.InsertBefore(firstNew, paragraph);

            var lastInserted = firstNew;
            for (int i = 1; i < newParagraphs.Count; i++)
            {
                parent.InsertAfter(newParagraphs[i], lastInserted);
                lastInserted = newParagraphs[i];
            }

            paragraph.Remove();
        }

        private static void ApplyAttributeAllowList(HtmlDocument doc, HtmlCleanerOptions options)
        {
            var globalAllowed = options.AttributesToKeep ?? [];
            var perTagAllowed = options.TagAttributeAllowList
                                ?? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

            foreach (var node in doc.DocumentNode.DescendantsAndSelf().Where(n => n.NodeType == HtmlNodeType.Element))
            {
                if (!node.HasAttributes) continue;

                // Build the effective allow-list for this element
                perTagAllowed.TryGetValue(node.Name, out var tagSpecific);
                var effectiveAllowed = globalAllowed;

                if (tagSpecific is { Length: > 0 })
                {
                    // Merge (no need to de-dup; the lists are tiny)
                    effectiveAllowed = globalAllowed.Concat(tagSpecific).ToArray();
                }

                // If nothing is allowed, drop all attributes
                if (effectiveAllowed.Length == 0)
                {
                    node.Attributes.RemoveAll();
                    continue;
                }

                // Remove disallowed attributes
                foreach (var attr in node.Attributes.ToList())
                {
                    if (!IsAttributeAllowed(attr.Name, effectiveAllowed))
                    {
                        node.Attributes.Remove(attr);
                    }
                }
            }
        }

        private static bool IsAttributeAllowed(string attributeName, string[] allowedPatterns)
        {
            foreach (var pattern in allowedPatterns)
            {
                // Exact match
                if (string.Equals(pattern, attributeName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                // Simple wildcard prefix pattern, e.g. "data-*", "aria-*"
                var starIndex = pattern.IndexOf('*');
                if (starIndex >= 0)
                {
                    var prefix = pattern[..starIndex];
                    if (attributeName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }


        private static bool ContainsBlockDescendant(HtmlNode node)
        {
            return node.Descendants()
                       .Any(n => n.NodeType == HtmlNodeType.Element && BlockTags.Contains(n.Name));
        }

        private static void HandleBreaks(HtmlDocument doc, BreakHandling breakHandling)
        {
            if (breakHandling == BreakHandling.Preserve)
            {
                return;
            }

            if (breakHandling == BreakHandling.SplitParagraphs)
            {
                var paragraphs = doc.DocumentNode.SelectNodes("//p");
                if (paragraphs != null)
                {
                    foreach (var p in paragraphs.ToList())
                    {
                        SplitParagraphOnBreaks(doc, p);
                    }
                }
            }

            if (breakHandling == BreakHandling.ReplaceWithSpace || breakHandling == BreakHandling.SplitParagraphs)
            {
                var brs = doc.DocumentNode.SelectNodes("//br");
                if (brs == null) return;

                foreach (var br in brs.ToList())
                {
                    var parent = br.ParentNode;
                    if (parent == null) continue;

                    parent.ReplaceChild(doc.CreateTextNode(" "), br);
                }
            }
        }


        [GeneratedRegex(@"<p>(?:\s|&nbsp;)*<\/p>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex StripEmptyParagraphsGeneratedRegex();

        [GeneratedRegex(@"(?:\<br[^>]*\>)*$", RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
        private static partial Regex StripTrailingBreaksGeneratedRegex();

        [GeneratedRegex(@"^h[1-6]$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex HeadingGeneratedRegex();

        [GeneratedRegex(@"<h[1-6]>(?:\s|&nbsp;)*<\/h[1-6]>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex StripEmptyHeadingsGeneratedRegex();
    }
}