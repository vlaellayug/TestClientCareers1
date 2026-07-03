using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using HtmlAgilityPack;
using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Helpers;
using Umbraco.Cms.Core.Strings;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extensions for the good 'ol string
    /// </summary>
    public static partial class StringExtensions
    {
        private static readonly string[] lineEndings = ["\n", Environment.NewLine, "\r"];
        private static readonly string[] lineSeparators = ["\r\n\r\n", "\n\n"];
        private static readonly char[] trimChars = [' ', '-', '_', '.', ',', ';', ':', '!', '?'];

        private static readonly Regex LineEndingRegex = LineEndingsRegEx();

        /// <summary>
        /// Converts the string value to an enumerable of integers
        /// </summary>
        /// <param name="value">The value.</param>
        /// <param name="separator">The optional separator</param>
        /// <param name="addDefaultOnFail">Set to true to add default integer on fail</param>
        /// <returns>
        /// A list of integers
        /// </returns>
        public static IEnumerable<int> ToCsvList(this string value, char separator = ',', bool addDefaultOnFail = false)
        {
            return StringHelper.ToIntCsvList(value, separator, addDefaultOnFail);
        }

        /// <summary>
        /// Converts the value held in the property called "alias" to an enumerable of type T
        /// </summary>
        /// <typeparam name="T">The type to convert to</typeparam>
        /// <param name="value">The value.</param>
        /// <param name="separator">The optional separator</param>
        /// <param name="addDefaultOnFail">Set to true to add default integer on fail</param>
        /// <returns>
        /// A list of types of T
        /// </returns>
        public static IEnumerable<T> ToCsvList<T>(this string value, char separator = ',', bool addDefaultOnFail = false) where T : ISpanParsable<T>
        {
            return StringHelper.ToCsvList<T>(value, separator, addDefaultOnFail);
        }

        /// <summary>
        /// Entitie encodes the string.
        /// </summary>
        /// <param name="value">The value to encode</param>
        /// <returns>An entity encode version of the string</returns>
        public static IHtmlContent EntityEncodeString(this string value)
        {
            return StringHelper.EntityEncodeString(value);
        }

        /// <summary>
        /// Replaces newline characters with the given replacement text/HTML fragment
        /// </summary>
        /// <param name="text">The text to operate on</param>
        /// <param name="replacement">The replacement value</param>
        /// <returns>A new HTML string with replacements made</returns>
        public static IHtmlContent ReplaceNewlinesWith(this string text, string replacement)
        {
            if (string.IsNullOrEmpty(text))
            {
                return HtmlString.Empty;
            }

            replacement ??= string.Empty;

            // Normalises \r\n, \n, \r, NEL, etc. and replaces with `replacement`
            var result = text.ReplaceLineEndings(replacement);
            return new HtmlString(result);
        }

        /// <summary>
        /// Replaces newline characters with HTML BR tag
        /// </summary>
        public static IHtmlContent ReplaceNewlinesWithBreaks(this string text) => text.ReplaceNewlinesWith("<br>");

        /// <summary>
        /// Splits a string on newline and/or carriage return characters.
        /// </summary>
        /// <param name="value">
        /// The string you want to split up good.
        /// </param>
        /// <param name="options">
        /// The default options, which by default remove empty entries from the result.
        /// </param>
        /// <returns>
        /// A collection of the split parts of the passed in string value.
        /// </returns>
        public static IEnumerable<string> SplitOnNewLines(this string value, StringSplitOptions options = StringSplitOptions.RemoveEmptyEntries)
        {
            if (string.IsNullOrEmpty(value))
            {
                return [];
            }

            // Normalise all line endings to '\n' then split
            var normalized = value.ReplaceLineEndings("\n");
            return normalized.Split('\n', options);
        }

        /// <summary>
        /// Converts a normal string to an HTML string
        /// </summary>
        /// <param name="value">The string value</param>
        /// <returns>An HTML string</returns>
        public static IHtmlContent ToHtmlString(this string value)
        {
            return new HtmlString(value ?? string.Empty);
        }

        /// <summary>
        /// Fast duplicate whitespace remover 
        /// </summary>
        /// <param name="str">The string to compact</param>
        /// <param name="trimends">When true trims whitespace from the start and end of the string</param>
        /// <returns>A compacted string</returns>
        public static string CompactWhitespace(this string str, bool trimends = true)
        {
            if (string.IsNullOrEmpty(str))
                return str;

            int len = str.Length;
            var dst = new char[len]; // no initial copy
            int dstIdx = 0;
            bool lastWasWS = false;

            int i = 0;
            if (trimends)
            {
                while (i < len && char.IsWhiteSpace(str[i]))
                {
                    i++;
                }
            }

            for (; i < len; i++)
            {
                char ch = str[i];
                if (char.IsWhiteSpace(ch))
                {
                    if (!lastWasWS)
                    {
                        dst[dstIdx++] = ' ';
                        lastWasWS = true;
                    }
                }
                else
                {
                    dst[dstIdx++] = ch;
                    lastWasWS = false;
                }
            }

            if (trimends && dstIdx > 0 && dst[dstIdx - 1] == ' ')
            {
                dstIdx--;
            }

            return new string(dst, 0, dstIdx);
        }


        /// <summary>
        /// Wraps a string with an HTML tag, optionally starting after the first X words and continuing for a number of words
        /// </summary>
        /// <param name="stringToWrap">The string that contains the words you wish to wrap</param>
        /// <param name="tag">the HTML tag to wrap (without brackets)</param>
        /// <param name="startWords">The optional word position to start wrapping from - defaults to start of string</param>
        /// <param name="wordCount">The number of words to wrap with the tag - defaults to the end of the string</param>
        /// <returns>A wrapped string</returns>
        public static IHtmlContent WrapWordsWithTag(this string stringToWrap, string tag, int startWords = 0, int? wordCount = null)
        {
            return StringHelper.WrapWordsWithTag(stringToWrap, tag, startWords, wordCount);
        }

        /// <summary>
        /// Strips any unwanted HTML tags from an string containing HTML
        /// </summary>
        /// <param name="html">The string with HTML in it</param>
        /// <param name="unwantedTags">The tags to strip</param>
        /// <returns>A string with the tags replaced</returns>
        public static string StripUnwantedTags(this string html, params string[] unwantedTags)
        {
            if (string.IsNullOrEmpty(html))
            {
                return html;
            }

            var document = new HtmlDocument();
            document.LoadHtml(html);

            document.RemoveUnwantedTags(unwantedTags);

            return document.DocumentNode.InnerHtml;
        }

        /// <summary>
        /// Strips any unwanted HTML tags from an HTML string
        /// </summary>
        /// <param name="html">The HTML string</param>
        /// <param name="unwantedTags">The tags to strip</param>
        /// <returns>An HTML string with the tags replaced</returns>
        public static IHtmlContent StripUnwantedTags(this IHtmlContent html, params string[] unwantedTags)
        {
            return StripUnwantedTags(html.ToString() ?? string.Empty, unwantedTags).ToHtmlString();
        }

        /// <summary>
        /// Strips all HTML tags from an HTML Encoded string and returns plain text
        /// </summary>
        /// <param name="html">The original HTML string</param>
        /// <returns>A plain text string without ant HTML tags</returns>
        public static string StripTags(this IHtmlEncodedString? html)
        {
            if (html == null)
            {
                return string.Empty;
            }

            string text = html.ToString() ?? string.Empty;

            if (text.Contains('<'))
            {
                var document = new HtmlDocument();
                document.LoadHtml(text);
                return document.DocumentNode.InnerText;
            }

            return text;
        }

        /// <summary>
        /// Converts
        /// </summary>
        /// <param name="s">Converts a string to HTML Paragraphs, replacing all HTML and encoding the results</param>
        /// <param name="addLead">If true, adds class of "lead" to the first paragraph tag</param>
        /// <returns>An HTML string</returns>
        public static IHtmlContent ToHtmlParagraphs(this string s, bool addLead = true)
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                return new HtmlString(string.Empty);
            }

            // Strip any HTML, then encode text
            s = HttpUtility.HtmlEncode(s.StripHtml());

            // Normalise all line endings to '\n'
            s = s.ReplaceLineEndings("\n");

            // Split paragraphs on blank line
            var paragraphs = s.Split("\n\n", StringSplitOptions.None);

            if (paragraphs.Length == 0)
            {
                return new HtmlString($"<p>{s}</p>");
            }

            var sb = new StringBuilder(s.Length + paragraphs.Length * 32);

            for (int i = 0; i < paragraphs.Length; i++)
            {
                sb.Append(i == 0 && addLead ? "<p class=\"lead\">" : "<p>");

                // Inside a paragraph, single newlines become <br>
                var par = paragraphs[i].Replace("\n", "<br>\n");
                sb.Append(par);
                sb.AppendLine("</p>");
            }

            return new HtmlString(sb.ToString());
        }

        /// <summary>
        /// Checks if a string contains another string, ignoring case
        /// </summary>
        /// <param name="s">The source string</param>
        /// <param name="value">The value to check is within the string</param>
        /// <returns>True if it is contained; otherwise false</returns>
        public static bool ContainsCaseInsensitive(this string s, string value)
        {
            return s.Contains(value, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Encrypts the provided string using <see cref="SimpleEncryption"/>
        /// </summary>
        /// <param name="text">The text to encrypt</param>
        /// <returns>The encoded version</returns>
        public static string Encrypt(this string text)
        {
            using (var encrypter = new SimpleEncryption())
            {
                return encrypter.Encrypt(text);
            }
        }
        /// <summary>
        /// Decrypts the provided string encrypted using <see cref="SimpleEncryption"/>
        /// </summary>
        /// <param name="text">The text to decrypt</param>
        /// <returns>The unencrypted version</returns>
        public static string Decrypt(this string text)
        {
            using (var encrypter = new SimpleEncryption())
            {
                return encrypter.Decrypt(text);
            }
        }

        /// <summary>
        /// Converts text to title case and replaced underscores with spaces
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>Title case text</returns>
        public static string ToTitleCase(this string text, bool ignoreAllCaps = true)
        {
            return StringHelper.ToTitleCase(text, ignoreAllCaps);
        }

        /// <summary>
        /// Replaces accented characters (diacritics) with good 'ol British normal ones! Post Brexit.
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The text with accents removed. Duh!</returns>
        public static string ToAccentsRemoved(this string text)
        {
            return StringHelper.RemoveAccents(text);
        }

        /// <summary>
        /// Converts a string to HTML content and strips paragraph tags
        /// </summary>
        /// <param name="text">The text to convert</param>
        public static IHtmlContent ToCustomHeading(this string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return HtmlString.Empty;
            }

            return new HtmlString(text.StripUnwantedTags("p"));
        }

        /// <summary>
        /// Strips paragraph tags from an HTML Encoded string and returns the result as a new encoded string
        /// </summary>
        /// <param name="text">The HTML to process</param>
        public static IHtmlEncodedString? ToCustomHeading(this IHtmlEncodedString? text)
        {
            if (text == null)
            {
                return null;
            }

            var html = text?.ToString()?.StripUnwantedTags("p");

            return new HtmlEncodedString(html ?? string.Empty);
        }

        /// <summary>
        /// Joins the provided strings using the specified separator, ignoring null or empty strings.
        /// </summary>
        /// <param name="separator">The separator to use between strings.</param>
        /// <param name="values">The strings to join.</param>
        /// <returns>A single string with non-null/non-empty strings joined by the separator.</returns>
        public static string JoinNonEmpty(this string separator, params string?[] values)
        {
            if (values is null || values.Length == 0)
                return string.Empty;

            separator ??= string.Empty;

            var list = new List<string>(values.Length);
            foreach (var v in values)
            {
                if (!string.IsNullOrEmpty(v))
                {
                    list.Add(v!);
                }
            }

            return list.Count == 0 ? string.Empty : string.Join(separator, list);
        }

        /// <summary>
        /// Joins the provided strings using the specified separator, ignoring null or empty strings.
        /// </summary>
        /// <param name="separator">The separator to use between strings.</param>
        /// <param name="values">An enumerable of strings to join.</param>
        /// <returns>A single string with non-null/non-empty strings joined by the separator.</returns>
        public static string JoinNonEmpty(this string separator, IEnumerable<string?> values)
        {
            if (values is null)
                return string.Empty;

            separator ??= string.Empty;

            var list = new List<string>();
            foreach (var v in values)
            {
                if (!string.IsNullOrEmpty(v))
                {
                    list.Add(v!);
                }
            }

            return list.Count == 0 ? string.Empty : string.Join(separator, list);
        }

        /// <summary>
        /// Splits a string into distinct segments, removing whitespace and trimming each segment.
        /// </summary>
        /// <param name="text">The text to split</param>
        /// <returns>A hashset of distinct segments</returns>
        public static HashSet<string> SplitIntoDistinctSegments(this string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return [];
            }

            var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var part in parts)
            {
                var trimmed = part.Trim(trimChars);
                if (trimmed.Length >= 3)
                {
                    set.Add(trimmed);
                }
            }

            return set;
        }

        /// <summary>
        /// Converts first letter to upper case
        /// </summary>
        /// <param name="s">The string to convert</param>
        /// <returns>A new string with first letter upper cased</returns>
        public static string FirstLetterToUpperCase(this string s)
        {
            if (string.IsNullOrEmpty(s))
                return s;

            return string.Create(s.Length, s, static (chars, state) =>
            {
                state.AsSpan().CopyTo(chars);
                chars[0] = char.ToUpperInvariant(chars[0]);
            });
        }


        [GeneratedRegex(@"\r\n|\n|\r")]
        private static partial Regex LineEndingsRegEx();
    }
}