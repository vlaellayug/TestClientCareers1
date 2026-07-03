using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Umbraco.Cms.Core.Strings;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Used for manipulating strings etc.
    /// </summary>
    public static partial class StringHelper
    {
        private static readonly Regex camelCaseSplitRegEx = CamelCaseSplitterRegex();

        private static readonly TextInfo textInfo = new CultureInfo("en-GB", false).TextInfo;

        private const string nl = "\n"; // seems more consistent than Environment.Newline
        private const char nlChar = '\n';

        private static readonly HashSet<string> CommonStopWords = new(StringComparer.Ordinal)
        {
            "the", "and", "to", "in", "ci", "on", "by", "do", "of", "or", "an", "at", "is",
            "its", "not", "but", "staff", "opening", "agent", "officer", "representative",
            "coordinator", "assistant", "specialist", "executive", "operative", "associate",
            "then", "position", "aaron", "for", "that", "no", "this", "opportunity", "all",
            "role", "demo", "start"
        };

        /// <summary>
        /// Encodes a string as HTML Entities. Useful for obfuscating email addresses etc.
        /// </summary>
        /// <param name="email">The string or email address to encode</param>
        /// <returns>The encoded string</returns>
        public static HtmlString EntityEncodeString(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return HtmlString.Empty;
            }

            StringBuilder result = new(input.Length * 7); // Approximate capacity

            foreach (var rune in input.EnumerateRunes())
            {
                result.Append("&#");
                result.Append(rune.Value);
                result.Append(';');
            }

            return new HtmlString(result.ToString());
        }

        /// <summary>
        /// Converts text to title case and replaced underscores with spaces
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="ignoreAllCaps">When true, if a word is in all caps it is considered an acronymn and ignored. Default is false.</param>
        /// <returns>Title case text</returns>
        public static string ToTitleCase(string text, bool ignoreAllCaps = false)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var withSpaces = text.Replace('_', ' ');

            return ignoreAllCaps
                ? textInfo.ToTitleCase(withSpaces.ToLowerInvariant())
                : textInfo.ToTitleCase(withSpaces);
        }

        /// <summary>
        /// Converts a delimitted string to an enumarable of integers
        /// </summary>
        /// <param name="csvString">The CSV string</param>
        /// <param name="separator">The delimiter character</param>
        /// <param name="addDefaultOnFail">Set to true to add the default value for type T if the conversion fails</param>
        /// <returns>A list of integers</returns>
        public static IEnumerable<int> ToIntCsvList(string csvString, char separator = ',', bool addDefaultOnFail = false)
        {
            if (string.IsNullOrEmpty(csvString))
            {
                return [];
            }

            var result = new List<int>();
            ReadOnlySpan<char> span = csvString.AsSpan();

            while (!span.IsEmpty)
            {
                int index = span.IndexOf(separator);
                ReadOnlySpan<char> item;

                if (index == -1) // Last item
                {
                    item = span;
                    span = [];
                }
                else
                {
                    item = span[..index];
                    span = span[(index + 1)..];
                }

                // Note: NumberStyles.Integer includes AllowLeadingWhite and AllowTrailingWhite
                if (int.TryParse(item, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
                {
                    result.Add(intValue);
                }
                else if (double.TryParse(item, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double doubleValue))
                {
                    if (!double.IsNaN(doubleValue) && !double.IsInfinity(doubleValue) &&
                        doubleValue >= int.MinValue && doubleValue <= int.MaxValue)
                    {
                        result.Add(Convert.ToInt32(doubleValue));
                    }
                    else if (addDefaultOnFail)
                    {
                        result.Add(default);
                    }
                }
                else if (addDefaultOnFail)
                {
                    result.Add(default);
                }
            }
            return result;
        }

        /// Converts a delimitted string to an enumarable of longs
        /// </summary>
        /// <param name="csvString">The CSV string</param>
        /// <param name="separator">The delimiter character</param>
        /// <param name="addDefaultOnFail">Set to true to add the default value for type T if the conversion fails</param>
        /// <returns>A list of longs</returns>
        public static IEnumerable<long> ToLongCsvList(string csvString, char separator = ',', bool addDefaultOnFail = false)
        {
            if (string.IsNullOrEmpty(csvString))
            {
                return [];
            }

            var result = new List<long>();
            ReadOnlySpan<char> span = csvString.AsSpan();

            while (!span.IsEmpty)
            {
                int index = span.IndexOf(separator);
                ReadOnlySpan<char> item;

                if (index == -1) // Last item
                {
                    item = span;
                    span = [];
                }
                else
                {
                    item = span[..index];
                    span = span[(index + 1)..];
                }

                // *** FIX 1: Use long.TryParse ***
                if (long.TryParse(item, NumberStyles.Integer, CultureInfo.InvariantCulture, out long longValue))
                {
                    result.Add(longValue);
                }
                else if (double.TryParse(item, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double doubleValue))
                {
                    if (!double.IsNaN(doubleValue) && !double.IsInfinity(doubleValue) && doubleValue >= long.MinValue && doubleValue <= long.MaxValue)
                    {
                        result.Add(Convert.ToInt64(doubleValue));
                    }
                    else if (addDefaultOnFail)
                    {
                        result.Add(default);
                    }
                }
                else if (addDefaultOnFail)
                {
                    result.Add(default);
                }
            }
            return result;
        }

        /// <summary>
        /// Converts a delimitted string to an enumarable of strings
        /// </summary>
        /// <param name="csvString">The CSV string</param>
        /// <param name="separator">The delimiter character</param>
        /// <returns>A list of strings</returns>
        public static string[] ToStringCsvList(string? csvString, char separator = ',')
        {
            if (string.IsNullOrEmpty(csvString))
            {
                return [];
            }

            return csvString.Split(separator);
        }

        ///<summary>
        /// Converts a delimitted string to an List of type T
        /// </summary>
        /// <typeparam name="T">The type</typeparam>
        /// <param name="csvString">The CSV string</param>
        /// <param name="separator">The delimiter character</param>
        /// <param name="addDefaultOnFail">Set to true to add the default value for type T if the conversion fails</param>
        /// <returns>A list of T</returns>
        public static List<T> ToCsvList<T>(string? csvString, char separator = ',', bool addDefaultOnFail = false) where T : ISpanParsable<T>
        {
            if (string.IsNullOrWhiteSpace(csvString))
            {
                return [];
            }

            ReadOnlySpan<char> span = csvString.AsSpan();
            var list = new List<T>();

            while (!span.IsEmpty)
            {
                int index = span.IndexOf(separator);
                ReadOnlySpan<char> item;

                if (index == -1)
                {
                    item = span;
                    span = [];
                }
                else
                {
                    item = span[..index];
                    span = span[(index + 1)..];
                }

                item = item.Trim();
                if (item.IsEmpty)
                {
                    continue;
                }

                if (T.TryParse(item, CultureInfo.InvariantCulture, out var value))
                {
                    list.Add(value);
                }
                else if (addDefaultOnFail)
                {
                    list.Add(default!);
                }
            }

            return list;
        }


        /// <summary>
        /// Splits a camel-case string using the delimiter
        /// </summary>
        /// <param name="source">The string to split</param>
        /// <param name="delimiter">The delimiter - defaults to space</param>
        /// <returns>A split string</returns>
        public static string SplitCamelCaseString(string source, string delimiter = " ")
        {
            if (string.IsNullOrEmpty(source))
            {
                return string.Empty;
            }

            return camelCaseSplitRegEx.Replace(source, delimiter);
        }

        /// <summary>
        /// Converts plain text into simple HTML paragraphs
        /// </summary>
        /// <param name="text">The text to convert</param>
        /// <returns>An HTML string with paragraph tags inserted</returns>
        public static string ConvertToHtmlParagraphs(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            string trimmedText = text.Trim(nl);

            // Split by paragraph
            string[] paragraphs = trimmedText.Split([nl + nl], StringSplitOptions.None);

            var sb = new StringBuilder(trimmedText.Length + paragraphs.Length * 10); // Approx

            for (int i = 0; i < paragraphs.Length; i++)
            {
                sb.Append("<p>");

                // Replace single newlines with <br>
                if (paragraphs[i].Contains(nl))
                {
                    sb.Append(paragraphs[i].Replace(nl, "<br>"));
                }
                else
                {
                    sb.Append(paragraphs[i]);
                }

                sb.Append("</p>");

                if (i < paragraphs.Length - 1)
                {
                    sb.Append(nlChar); // Add the newline *between* paragraphs
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Gets the first word from a string eg. first name of a name
        /// </summary>
        /// <param name="fullName">fullName</param>
        /// <returns>First word in the string or an empty screen</returns>
        public static string GetFirstWord(string fullName)
        {
            if (string.IsNullOrEmpty(fullName))
            {
                return string.Empty;
            }

            ReadOnlySpan<char> span = fullName.AsSpan().Trim(); // No allocation

            int space = span.IndexOf(' ');

            if (space > 0)
            {
                return span[..space].ToString(); // Single allocation
            }

            return span.ToString(); // Single allocation
        }

        /// <summary>
        /// Compacts all whitespace in a string into single space characters and trims whitespace from end and start
        /// </summary>
        /// <param name="stringToCompact">The string to compact</param>
        /// <returns>A compacted string</returns>
        public static string CompactWhitespace(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            ReadOnlySpan<char> span = text.AsSpan();

            int start = 0;
            while (start < span.Length && char.IsWhiteSpace(span[start]))
            {
                start++;
            }

            if (start == span.Length)
            {
                return string.Empty;
            }

            int end = span.Length - 1;
            while (end >= start && char.IsWhiteSpace(span[end]))
            {
                end--;
            }

            int outputLength = 0;
            bool previousWasWhitespace = false;

            for (int i = start; i <= end; i++)
            {
                char c = span[i];

                if (char.IsWhiteSpace(c))
                {
                    if (!previousWasWhitespace)
                    {
                        outputLength++;
                        previousWasWhitespace = true;
                    }
                }
                else
                {
                    outputLength++;
                    previousWasWhitespace = false;
                }
            }

            return string.Create( outputLength,
                (Text: text, Start: start, End: end),
                static (destination, state) =>
                {
                    ReadOnlySpan<char> source = state.Text.AsSpan(state.Start, state.End - state.Start + 1);

                    int dest = 0;
                    bool previousWasWhitespace = false;

                    foreach (char c in source)
                    {
                        if (char.IsWhiteSpace(c))
                        {
                            if (!previousWasWhitespace)
                            {
                                destination[dest++] = ' ';
                                previousWasWhitespace = true;
                            }
                        }
                        else
                        {
                            destination[dest++] = c;
                            previousWasWhitespace = false;
                        }
                    }
                });
        }

        /// <summary>
        /// Compacts all whitespace in a StringBuilder into single space characters and trims whitespace from end and start
        /// </summary>
        /// <param name="sb">The stringbuilder to compact</param>
        public static void CompactWhitespace(StringBuilder sb)
        {
            ArgumentNullException.ThrowIfNull(sb);

            if (sb.Length == 0)
            {
                return;
            }

            int start = 0;
            int end = sb.Length - 1;

            while (start < sb.Length && char.IsWhiteSpace(sb[start]))
            {
                start++;
            }

            if (start == sb.Length)
            {
                sb.Length = 0;
                return;
            }

            while (end >= start && char.IsWhiteSpace(sb[end]))
            {
                end--;
            }

            int dest = 0;
            bool previousWasWhitespace = false;

            for (int i = start; i <= end; i++)
            {
                char c = sb[i];

                if (char.IsWhiteSpace(c))
                {
                    if (!previousWasWhitespace)
                    {
                        sb[dest++] = ' ';
                        previousWasWhitespace = true;
                    }
                }
                else
                {
                    sb[dest++] = c;
                    previousWasWhitespace = false;
                }
            }

            sb.Length = dest;
        }

        /// <summary>
        /// Wraps a string with an HTML tag, optionally starting after the first X words and continuing for a number of words
        /// </summary>
        /// <param name="stringToWrap">The string that contains the words you wish to wrap</param>
        /// <param name="tag">the HTML tag to wrap (without brackets)</param>
        /// <param name="startWords">The optional word position to start wrapping from - defaults to start of string</param>
        /// <param name="wordCount">The number of words to wrap with the tag - defaults to the end of the string</param>
        /// <param name="delimiter">The delimiter character to replace the whitespace - defaults to a space character</param>
        /// <returns>A wrapped string</returns>
        public static IHtmlContent WrapWordsWithTag(string stringToWrap, string tag, int startWords = 0, int? wordCount = null, string delimiter = " ")
        {
            if (string.IsNullOrEmpty(tag))
            {
                return new HtmlString(stringToWrap);
            }

            if (tag.StartsWith('<') || tag.EndsWith('>'))
            {
                throw new ArgumentException("Do not include angle brackets in the tag name eg. to wrap in a div pass 'div' and not '<div>'", nameof(tag));
            }

            return WrapWords(stringToWrap, "<" + tag + ">", "</" + tag + ">", startWords, wordCount, delimiter);
        }

        /// <summary>
        /// Wraps a string with a before and after string, optionally starting after the first X words and continuing for a number of words
        /// </summary>
        /// <param name="stringToWrap">The string that contains the words you wish to wrap</param>
        /// <param name="before">The text to add before</param>
        /// <param name="after">The text to add after</param>
        /// <param name="startWords">The optional word position to start wrapping from - defaults to start of string</param>
        /// <param name="wordCount">The number of words to wrap with the tag - defaults to the end of the string</param>
        /// <param name="delimiter">The delimiter character to replace the whitespace - defaults to a space character</param>
        /// <returns>A wrapped string</returns>
        public static IHtmlContent WrapWords(string stringToWrap, string before, string after, int startWords = 0, int? wordCount = null, string delimiter = " ")
        {
            if (string.IsNullOrWhiteSpace(stringToWrap))
            {
                return new HtmlString(string.Empty);
            }

            // If startWords or wordCount is negative, do not perform wrapping
            if (startWords < 0 || (wordCount.HasValue && wordCount.Value < 0))
            {
                return new HtmlString(stringToWrap);
            }

            if (startWords < 0)
            {
                startWords = 0;
            }

            if (wordCount.HasValue && wordCount.Value < 1)
            {
                wordCount = 1;
            }

            // Split on whitespace and remove empty entries
            string[] words = stringToWrap.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

            // Validate and adjust startWords
            startWords = Math.Max(0, startWords);

            if (startWords >= words.Length)
            {
                // If startWords is beyond the number of words, return the original string
                return new HtmlString(stringToWrap);
            }

            // Adjust wordCount if specified
            if (wordCount.HasValue)
            {
                wordCount = Math.Min(wordCount.Value, words.Length - startWords);
            }
            else
            {
                // Wrap till the end if wordCount is not specified
                wordCount = words.Length - startWords;
            }

            bool beforeAdded = false;
            bool afterAdded = false;

            StringBuilder sb = new(stringToWrap.Length + before.Length + after.Length);

            for (int i = 0; i < words.Length; i++)
            {
                if (i == startWords)
                {
                    sb.Append(before);
                    beforeAdded = true;
                }

                sb.Append(words[i]);

                if (i == startWords + wordCount.Value - 1)
                {
                    sb.Append(after);
                    afterAdded = true;
                }

                if (i < words.Length - 1)
                {
                    sb.Append(delimiter);
                }
            }

            if (!afterAdded && beforeAdded)
            {
                sb.Append(after);
            }

            return new HtmlString(sb.ToString());
        }

        /// <summary>
        /// Normalises all whitespace in a string, generally for comparisons without whitespace
        /// </summary>
        /// <param name="value">The value to normalise</param>
        public static string NormaliseWhitespace(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            value = value.Normalize(NormalizationForm.FormC);
            value = SpaceRegex().Replace(value, string.Empty);
            return value;
        }

        /// <summary>
        /// Removes all line breaks
        /// </summary>
        /// <param name="value">The value to normalise</param>
        public static string NormaliseLinebreaks(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return NormaliseLinkBreaksRegex().Replace(value.Trim(), string.Empty);
        }

        /// <summary>
        /// Splits text into words and optionally removes common job related "stop" words.
        /// </summary>
        /// <param name="text">The text to split.</param>
        /// <param name="removeStopWords">Whether to remove common stop words.</param>
        /// <returns>A collection of words, or an empty collection if no text is provided.</returns>
        /// <summary>
        /// Splits text into words and optionally removes common job related "stop" words.
        /// </summary>
        /// <param name="text">The text to split.</param>
        /// <param name="removeStopWords">Whether to remove common stop words.</param>
        /// <returns>A collection of words, or an empty collection if no text is provided.</returns>
        public static IEnumerable<string> SplitIntoWords(string text, bool removeStopWords = false)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return [];
            }

            var words = new List<string>();
            var textSpan = text.AsSpan();
            int start = 0;

            for (int i = 0; i < textSpan.Length; i++)
            {
                if (!char.IsLetter(textSpan[i]) && textSpan[i] != '\'' && textSpan[i] != '-')
                {
                    // Pass the slice directly as an argument
                    AddWord(textSpan[start..i]);
                    start = i + 1;
                }
            }

            // Add the last word if the buffer isn't empty
            AddWord(textSpan[start..]);

            return words;

            // The local function takes the span slice as a parameter to avoid closure rules
            void AddWord(ReadOnlySpan<char> slice)
            {
                if (slice.Length > 0)
                {
                    string word = slice.ToString().ToLowerInvariant();

                    if (!removeStopWords || (word.Length > 1 && !CommonStopWords.Contains(word)))
                    {
                        words.Add(word);
                    }
                }
            }
        }

        public static Dictionary<string, int> CalculateWordFrequency(string text, int minWordLength = 2, bool ignoreCase = true, bool trimWhitespace = true, bool ignoreStopWords = true)
        {
            var words = SplitIntoWords(text);
            return CalculateWordFrequency(words, minWordLength, ignoreCase, trimWhitespace, ignoreStopWords);
        }


        public static Dictionary<string, int> CalculateWordFrequency(IEnumerable<string> words, int minWordLength = 2, bool ignoreCase = true, bool trimWhitespace = true, bool ignoreStopWords = true)
        {
            if (words is null)
            {
                return [];
            }

            var comparer = ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            Dictionary<string, int> stats = new(comparer);

            foreach (string word in words)
            {
                if (string.IsNullOrEmpty(word))
                {
                    continue;
                }

                var w = trimWhitespace ? word.Trim() : word;
                if (string.IsNullOrEmpty(w))
                {
                    continue;
                }

                if (ignoreStopWords && CommonStopWords.Contains(w))
                {
                    continue;
                }

                if (w.Length < minWordLength)
                {
                    continue;
                }

                ref int count = ref CollectionsMarshal.GetValueRefOrAddDefault(stats, w, out bool exists);
                if (!exists)
                {
                    count = 1;
                }
                else
                {
                    count++;
                }
            }

            return stats;
        }


        public static IEnumerable<string> MostFrequentWords(IEnumerable<string> words, int maxItems, int minWordLength = 2, bool ignoreCase = false, bool trimWhitespace = true, bool ignoreStopWords = true)
        {
            if (words == null || maxItems <= 0)
            {
                return [];
            }

            var frequency = CalculateWordFrequency(words, minWordLength, ignoreCase, trimWhitespace, ignoreStopWords);

            if (frequency.Count == 0)
            {
                return [];
            }

            // This comparer builds a "min-heap". We want to pop the *smallest* items, so the comparer is ascending.
            var comparer = Comparer<KeyValuePair<string, int>>.Create((a, b) =>
            {
                int freqCompare = a.Value.CompareTo(b.Value);
                if (freqCompare != 0) return freqCompare;
                return a.Key.Length.CompareTo(b.Key.Length);
            });

            var priorityQueue = new PriorityQueue<KeyValuePair<string, int>, KeyValuePair<string, int>>(comparer);

            foreach (var pair in frequency)
            {
                if (string.IsNullOrEmpty(pair.Key)) continue;

                priorityQueue.Enqueue(pair, pair);

                // If the queue is oversized, remove the smallest item
                if (priorityQueue.Count > maxItems)
                {
                    priorityQueue.Dequeue();
                }
            }

            // Dequeue results. They will come out in *ascending* order.
            var results = new string[priorityQueue.Count];
            for (int i = priorityQueue.Count - 1; i >= 0; i--)
            {
                results[i] = priorityQueue.Dequeue().Key;
            }

            return results;
        }

        public static IEnumerable<string> MostFrequentWords(string text, int maxItems, int minWordLength = 2, bool ignoreCase = false, bool trimWhitespace = true, bool ignoreStopWords = true)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return Enumerable.Empty<string>();
            }

            // Calls your other helper methods
            return MostFrequentWords(SplitIntoWords(text), maxItems, minWordLength, ignoreCase, trimWhitespace, ignoreStopWords);
        }

        /// <summary>
        /// Removes accents (diacritics) from text and normalises it. Post Brexit.
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The text with accents removed</returns>
        public static string RemoveAccents(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            // Decompose the string: "é" becomes "e" + "´"
            var normalizedString = text.Normalize(NormalizationForm.FormD);

            // Use a StringBuilder to keep only non-diacritic characters
            var sb = new StringBuilder(normalizedString.Length);

            foreach (var c in normalizedString)
            {
                var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
                if (unicodeCategory != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }

            // Re-compose the string to its normal form
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        /// <summary>
        /// Parse the input string by placing a space between character case changes in the string
        /// </summary>
        /// <param name="input">The string to parse</param>
        /// <param name="insert">The character to insert - defaults to a space</param>
        /// <returns>The altered string</returns>
        public static string ParseByCase(string input, char insert = ' ')
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            StringBuilder output = new(input.Length);
            int intLastCharPos = input.Length - 1;

            for (int intCurrentCharPos = 0; intCurrentCharPos <= intLastCharPos; intCurrentCharPos++)
            {
                char currentChar = input[intCurrentCharPos];
                char prevChar = intCurrentCharPos > 0 ? input[intCurrentCharPos - 1] : '\0';
                char nextChar = intCurrentCharPos < intLastCharPos ? input[intCurrentCharPos + 1] : '\0';

                if (char.IsUpper(currentChar))
                {
                    // Insert if preceded by a lowercase letter
                    bool precededByLower = prevChar != '\0' && char.IsLower(prevChar);

                    // Insert if preceded by an uppercase letter and followed by a lowercase letter
                    bool precededByUpperAndFollowedByLower = prevChar != '\0' && char.IsUpper(prevChar) &&
                                                            nextChar != '\0' && char.IsLower(nextChar);

                    if (precededByLower || precededByUpperAndFollowedByLower)
                    {
                        output.Append(insert);
                    }
                }

                output.Append(currentChar);
            }

            return output.ToString();
        }


        /// <summary>
        /// Replaces all relative links in the content HTML with absolute links using the passed <paramref name="baseUrl"/> URL.
        /// </summary>
        /// <param name="content">The HTML content to operate on</param>
        /// <param name="baseUrl">The base URL to use</param>
        /// <returns>The content with any replacements</returns>
        public static string ReplaceRelativeLinksWithAbsolute(string content, Uri baseUrl)
        {
            if (string.IsNullOrEmpty(content)) { return string.Empty; }

            return ReplaceLinksRegex().Replace(content, "$1=$2" + baseUrl.AbsoluteUri);
        }

        /// <summary>
        /// Replaces all relative links in the HTML with absolute links using the passed <paramref name="baseUrl"/> URL.
        /// </summary>
        /// <param name="content">The HTML content to operate on</param>
        /// <param name="baseUrl">The base URL to use</param>
        /// <returns>The HTML encoded content with any replacements</returns>
        public static IHtmlEncodedString ReplaceRelativeLinksWithAbsolute(IHtmlEncodedString html, Uri baseUrl)
        {
            if (html == null)
            {
                return EmptyHtmlEncodedString.Value;
            };

            var content = html.ToString() ?? string.Empty;

            return new HtmlEncodedString(ReplaceRelativeLinksWithAbsolute(content, baseUrl));
        }

        /// <summary>
        /// Redacts a string leaving only the first X characters and replaces rest with asterisk
        /// </summary>
        /// <param name="input">The string to redact</param>
        /// <param name="keepCount">How many characters at start to NOT redact - defaults to 4</param>
        /// <returns>A redacted string</returns>
        public static string RedactString(string? input, int keepCount = 4, char redactChar = '*')
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            int visibleLength = Math.Clamp(keepCount, 1, input.Length);
            int redactedLength = input.Length - visibleLength;

            if (redactedLength == 0)
            {
                return input;
            }

            return string.Create(
                input.Length,
                (Input: input, VisibleLength: visibleLength, RedactChar: redactChar),
                static (span, state) =>
                {
                    state.Input.AsSpan(0, state.VisibleLength).CopyTo(span);
                    span[state.VisibleLength..].Fill(state.RedactChar);
                });
        }

        public static double CalculateWordJaccardSimilarity(string sentence1, string sentence2)
        {
            // Reuse optimized method (which also lowercases)
            // Use StringComparer.Ordinal because words are pre-lowercased
            var set1 = new HashSet<string>(SplitIntoWords(sentence1, true), StringComparer.Ordinal);
            var set2 = new HashSet<string>(SplitIntoWords(sentence2, true), StringComparer.Ordinal);

            if (set1.Count == 0 && set2.Count == 0) return 1.0;
            if (set1.Count == 0 || set2.Count == 0) return 0.0;

            // Calculate intersection count manually to avoid allocations
            int intersectCount = 0;

            // Loop over the smaller set for efficiency
            var (smallerSet, largerSet) = (set1.Count < set2.Count) ? (set1, set2) : (set2, set1);

            foreach (var item in smallerSet)
            {
                if (largerSet.Contains(item))
                {
                    intersectCount++;
                }
            }

            // Jaccard formula: |A ∩ B| / |A ∪ B|
            // |A ∪ B| = |A| + |B| - |A ∩ B|
            int unionCount = set1.Count + set2.Count - intersectCount;

            if (unionCount == 0) return 1.0; // Both sets were empty but equal

            return (double)intersectCount / unionCount;
        }

        // Generated Regular Expressions

        [GeneratedRegex(@"(?<!^)(?=[A-Z])")]
        private static partial Regex CamelCaseSplitterRegex();

        [GeneratedRegex("(href|src)=(['\"])/", RegexOptions.IgnoreCase)]
        private static partial Regex ReplaceLinksRegex();

        [GeneratedRegex(@"\s")]
        private static partial Regex SpaceRegex();

        [GeneratedRegex(@"\r\n?|\n|\u2028|\u2029|\u0085")]
        private static partial Regex NormaliseLinkBreaksRegex();
    }
}