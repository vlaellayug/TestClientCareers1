using System.Text;
using HtmlAgilityPack;
using Microsoft.AspNetCore.Html;

namespace Ph.BasePackage.Helpers;

/// <summary>
/// Provides utility methods for extracting summaries, plain text, or specific HTML segments 
/// from rich text content, primarily used for generating previews or excerpts.
/// </summary>
public static class SummaryHelper
{
    /// <summary>
    /// XPath selector for block-level elements to ensure content extraction 
    /// targets meaningful structural units rather than inline fragments.
    /// </summary>
    private const string ParagraphStyleTags = "//p|//h2|//h3|//h4|//h5|//ul|//ol|//div";

    /// <summary>
    /// Characters used to identify natural linguistic boundaries for sentence-based truncation.
    /// </summary>
    private static readonly char[] SentenceEndChars = ['.', '?', '!'];

    /// <summary>
    /// Extracts a specified number of HTML block elements as <see cref="IHtmlContent"/>.
    /// </summary>
    /// <param name="html">The source HTML content.</param>
    /// <param name="numberOfParagraphs">The maximum number of block elements to return.</param>
    /// <returns>An <see cref="IHtmlContent"/> containing the requested HTML segments.</returns>
    public static IHtmlContent GetParagraphsFromHtml(IHtmlContent? html, int numberOfParagraphs)
        => new HtmlString(GetParagraphsHtml(html?.ToHtmlString(), numberOfParagraphs));

    /// <summary>
    /// Extracts a specified number of HTML block elements as <see cref="IHtmlContent"/>.
    /// </summary>
    /// <param name="html">The source HTML string.</param>
    /// <param name="numberOfParagraphs">The maximum number of block elements to return.</param>
    /// <returns>An <see cref="IHtmlContent"/> containing the requested HTML segments.</returns>
    public static IHtmlContent GetParagraphsFromHtml(string? html, int numberOfParagraphs)
        => new HtmlString(GetParagraphsHtml(html, numberOfParagraphs));

    /// <summary>
    /// Extracts only the first block element found in the HTML.
    /// </summary>
    /// <param name="html">The source HTML content.</param>
    /// <returns>The first paragraph/block as <see cref="IHtmlContent"/>.</returns>
    public static IHtmlContent GetFirstParagraphFromHtml(IHtmlContent? html)
        => GetParagraphsFromHtml(html, 1);

    /// <summary>
    /// Extracts only the first block element found in the HTML.
    /// </summary>
    /// <param name="html">The source HTML string.</param>
    /// <returns>The first paragraph/block as <see cref="IHtmlContent"/>.</returns>
    public static IHtmlContent GetFirstParagraphFromHtml(string? html)
        => GetParagraphsFromHtml(html, 1);

    /// <summary>
    /// Extracts a specified number of block elements and converts their content to plain text.
    /// </summary>
    /// <param name="html">The source HTML content.</param>
    /// <param name="numberOfParagraphs">The maximum number of block elements to include.</param>
    /// <returns>A plain text string representing the requested blocks.</returns>
    public static string GetParagraphsFromHtmlAsPlainText(IHtmlContent? html, int numberOfParagraphs)
        => GetParagraphsPlainText(html?.ToHtmlString(), numberOfParagraphs);

    /// <summary>
    /// Generates a plain text summary from HTML content by extracting block-level text.
    /// </summary>
    /// <param name="html">The source HTML string.</param>
    /// <param name="targetLength">The desired maximum length of the summary.</param>
    /// <param name="addEllipsis">Whether to append an ellipsis if the text is truncated.</param>
    /// <returns>A truncated plain text summary.</returns>
    public static string GetSummaryFromHtmlAsPlainText(string? html, int targetLength, bool addEllipsis = true)
    {
        if (string.IsNullOrWhiteSpace(html) || targetLength < 1)
        {
            return string.Empty;
        }

        var document = ParseHtml(html);
        var nodes = document.DocumentNode.SelectNodes(ParagraphStyleTags);

        string text;
        if (nodes is { Count: > 0 })
        {
            var sb = new StringBuilder();
            // Use a buffer (20% less than target) to prevent the loop from adding 
            // too many large nodes that would push the final string far beyond the target length.
            int smartTarget = targetLength - (targetLength / 5);

            foreach (var node in nodes)
            {
                // DeEntitize converts HTML entities (e.g., &amp;) to actual characters for accurate length calculation.
                string nodeText = HtmlEntity.DeEntitize(node.InnerText).Trim();
                if (nodeText.Length <= 1)
                {
                    continue;
                }

                if (sb.Length > smartTarget)
                {
                    break;
                }

                if (sb.Length > 0)
                {
                    sb.Append(' ');
                }

                sb.Append(nodeText);
            }

            text = StringHelper.CompactWhitespace(sb.ToString());
        }
        else
        {
            // Fallback: If no structured block elements are found, treat the entire document as a single text block.
            text = StringHelper.CompactWhitespace(HtmlEntity.DeEntitize(document.DocumentNode.InnerText));
        }

        return GetSummaryFromPlainText(text, targetLength, addEllipsis);
    }

    /// <summary>
    /// Generates a plain text summary from HTML content.
    /// </summary>
    /// <param name="html">The source HTML content.</param>
    /// <param name="targetLength">The desired maximum length of the summary.</param>
    /// <param name="addEllipsis">Whether to append an ellipsis if the text is truncated.</param>
    /// <returns>A truncated plain text summary.</returns>
    public static string GetSummaryFromHtmlAsPlainText(IHtmlContent? html, int targetLength, bool addEllipsis = true)
        => GetSummaryFromHtmlAsPlainText(html?.ToHtmlString(), targetLength, addEllipsis);

    /// <summary>
    /// Truncates a plain text string to a maximum length, attempting to avoid cutting words in half.
    /// </summary>
    /// <param name="text">The source text.</param>
    /// <param name="maxLength">The maximum allowed length.</param>
    /// <param name="addEllipsis">Whether to append an ellipsis if the text is truncated.</param>
    /// <returns>The truncated text string.</returns>
    public static string GetSummaryFromPlainText(string? text, int maxLength, bool addEllipsis = true)
    {
        if (string.IsNullOrWhiteSpace(text) || maxLength < 1)
        {
            return string.Empty;
        }

        string normalized = StringHelper.CompactWhitespace(text);

        if (normalized.Length <= maxLength)
        {
            return normalized;
        }

        // Attempt to find the last space within the limit to prevent partial word truncation.
        int truncationIndex = normalized.LastIndexOf(' ', maxLength);
        if (truncationIndex < 0)
        {
            // If no space is found, we have no choice but to cut at the hard limit.
            truncationIndex = maxLength;
        }

        string result = normalized[..truncationIndex].TrimEnd();
        return addEllipsis ? result + "…" : result;
    }

    /// <summary>
    /// Returns the first sentence of the text if it fits within the limit; 
    /// otherwise, truncates at the last word boundary.
    /// </summary>
    /// <param name="text">The source text.</param>
    /// <param name="maxLength">The maximum allowed length.</param>
    /// <returns>The first sentence or a truncated word-boundary string.</returns>
    public static string GetFirstSentenceOrTruncate(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text) || maxLength < 1)
        {
            return string.Empty;
        }

        string normalized = StringHelper.CompactWhitespace(text);

        if (normalized.Length <= maxLength)
        {
            return normalized;
        }

        // Priority 1: Try to find a natural sentence end (., !, ?) within the limit.
        int stopCharIndex = normalized.LastIndexOfAny(SentenceEndChars, maxLength);
        if (stopCharIndex >= 0 && stopCharIndex < maxLength)
        {
            return normalized[..stopCharIndex].TrimEnd() + ".";
        }

        // Priority 2: If no sentence end is found, truncate at the last space to avoid partial words.
        int lastSpace = normalized.LastIndexOf(' ', maxLength);
        int cut = lastSpace > 0 ? lastSpace : maxLength;

        return normalized[..cut].TrimEnd() + "…";
    }

    /// <summary>
    /// Internal logic to extract the raw HTML of specified block elements.
    /// </summary>
    private static string GetParagraphsHtml(string? html, int numberOfParagraphs)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(numberOfParagraphs, 1);

        var document = ParseHtml(html);
        var nodes = document.DocumentNode.SelectNodes(ParagraphStyleTags);

        if (nodes is null || nodes.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();

        int remaining = numberOfParagraphs;
        foreach (var node in nodes)
        {
            sb.AppendLine(node.OuterHtml);

            if (--remaining == 0)
            {
                break;
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Internal logic to extract the plain text content of specified block elements.
    /// </summary>
    private static string GetParagraphsPlainText(string? html, int numberOfParagraphs)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(numberOfParagraphs, 1);

        var document = ParseHtml(html);
        var nodes = document.DocumentNode.SelectNodes(ParagraphStyleTags);

        if (nodes is null || nodes.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();

        int remaining = numberOfParagraphs;
        foreach (var node in nodes)
        {
            string text = HtmlEntity.DeEntitize(node.InnerText).Trim();
            if (text.Length == 0)
            {
                continue;
            }

            if (sb.Length > 0)
            {
                sb.AppendLine();
            }

            sb.Append(text);

            if (--remaining == 0)
            {
                break;
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Initializes an HtmlAgilityPack document from a string.
    /// </summary>
    private static HtmlDocument ParseHtml(string html)
    {
        var document = new HtmlDocument();
        document.LoadHtml(html);
        return document;
    }
}
