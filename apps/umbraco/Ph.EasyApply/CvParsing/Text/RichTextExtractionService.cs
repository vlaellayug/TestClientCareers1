using System.Text;
using System.Text.RegularExpressions;
using Ph.BasePackage.Helpers;
using Ph.EasyApply.CvParsing.Text;

namespace Ph.EasyApply.CvParsing.Text
{
    /// <summary>
    /// RTF extraction service.
    /// </summary>
    internal sealed partial class RichTextExtractionService : ITextExtractionService
    {
        private static readonly Regex Token = RtfExtractorRegex();

        private static readonly HashSet<string> Destinations = new(StringComparer.OrdinalIgnoreCase)
        {
            "fonttbl","colortbl","stylesheet","info","pict","object","shp","*\0"
        };

        private static readonly Dictionary<string, string> Specials = new(StringComparer.OrdinalIgnoreCase)
        {
            ["par"] = "\n",
            ["line"] = "\n",
            ["tab"] = "\t",
            ["emdash"] = "\u2014",
            ["endash"] = "\u2013",
            ["bullet"] = "\u2022"
        };

        public TextResponse ExtractText(Stream fileStream, bool compact = false)
        {
            if (fileStream.CanSeek)
            {
                fileStream.Position = 0;
            }

            string? extractedText;

            using (var reader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true))
            {
                extractedText = reader.ReadToEnd();
            }

            string plainText = ToPlainText(extractedText ?? string.Empty);

            if (compact)
            {
                plainText = StringHelper.CompactWhitespace(plainText);
            }

            return new TextResponse
            {
                Text = plainText
            };
        }

        private static string ToPlainText(string rtf)
        {
            if (rtf is null) return string.Empty;

            var sb = new StringBuilder(rtf.Length / 8);
            var stack = new Stack<(int ucSkip, bool ignorable)>();

            int ucSkip = 1, curSkip = 0;
            bool ignorable = false;

            for (var m = Token.Match(rtf); m.Success; m = m.NextMatch())
            {
                if (m.Groups[5].Success)
                {
                    curSkip = 0;
                    if (m.Groups[5].Value == "{")
                    {
                        stack.Push((ucSkip, ignorable));
                    }
                    else if (stack.Count > 0)
                    {
                        (ucSkip, ignorable) = stack.Pop();
                    }

                    continue;
                }

                if (m.Groups[4].Success)
                {
                    curSkip = 0;
                    string g4 = m.Groups[4].Value;
                    char ch = g4[0];

                    if (!ignorable && "{}\\".Contains(ch))
                    {
                        sb.Append(ch);
                    }

                    if (ch == '*')
                    {
                        ignorable = true;
                    }

                    continue;
                }

                if (m.Groups[1].Success)
                {
                    curSkip = 0;
                    string word = m.Groups[1].Value;
                    string arg = m.Groups[2].Value;

                    if (Destinations.Contains(word))
                    {
                        ignorable = true;
                        continue;
                    }

                    if (Specials.TryGetValue(word, out var replacement) && !ignorable)
                    {
                        sb.Append(replacement);
                        continue;
                    }

                    if (word.Equals("uc", StringComparison.OrdinalIgnoreCase))
                    {
                        ucSkip = int.TryParse(arg, out var n) ? n : 1;
                        continue;
                    }

                    if (word.Equals("u", StringComparison.OrdinalIgnoreCase))
                    {
                        if (int.TryParse(arg, out var c))
                        {
                            if (c < 0) c += 0x10000;
                            if (!ignorable) sb.Append(char.ConvertFromUtf32(c));
                            curSkip = ucSkip;
                        }

                        continue;
                    }

                    continue;
                }

                if (m.Groups[3].Success)
                {
                    if (curSkip > 0)
                    {
                        curSkip--;
                        continue;
                    }

                    string hex = m.Groups[3].Value;
                    if (!ignorable && hex.Length == 2)
                    {
                        sb.Append((char)Convert.ToInt32(hex, 16));
                    }

                    continue;
                }

                if (m.Groups[6].Success)
                {
                    if (curSkip > 0)
                    {
                        curSkip--;
                        continue;
                    }

                    if (!ignorable)
                    {
                        sb.Append(m.Groups[6].Value);
                    }
                }
            }

            return sb.ToString();
        }

        [GeneratedRegex(@"\\([a-z]{1,32})(-?\d{1,10})?[ ]?|\\'([0-9a-f]{2})|\\([^a-z])|([{}])|[\r\n]+|(.)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
        private static partial Regex RtfExtractorRegex();
    }
}
