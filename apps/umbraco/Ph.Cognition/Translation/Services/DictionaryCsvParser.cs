using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Ph.Cognition.Translation.Models;

namespace Ph.Cognition.Translation.Services
{
    /// <summary>
    /// Parses a dictionary import CSV and normalises cultures and parent keys.
    /// Stateless and free of Umbraco dependencies so it can be unit tested in isolation.
    /// </summary>
    public sealed class DictionaryCsvParser
    {
        /// <summary>
        /// The action value that triggers an item to be added. Every other action is a no-op.
        /// </summary>
        public const string AddAction = "ADD";

        /// <summary>
        /// Column headers that are not language cultures
        /// </summary>
        private static readonly HashSet<string> ReservedColumns = new(StringComparer.OrdinalIgnoreCase)
        {
            "action",
            "parent_dictionary",
            "item_name",
            "key",
            "notes"
        };

        /// <summary>
        /// The outcome of parsing a CSV: the header cultures and the parsed rows, or a validation failure.
        /// </summary>
        public sealed class ParseResult
        {
            public bool IsValid { get; set; }
            public string? ValidationMessage { get; set; }
            public IList<string> CultureColumns { get; } = new List<string>();
            public IList<DictionaryImportRow> Rows { get; } = new List<DictionaryImportRow>();
        }

        /// <summary>
        /// Reads and validates the CSV stream into structured rows.
        /// </summary>
        /// <param name="csvStream">The CSV content stream.</param>
        public ParseResult Parse(Stream csvStream)
        {
            ArgumentNullException.ThrowIfNull(csvStream);

            var result = new ParseResult();

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                TrimOptions = TrimOptions.Trim,
                MissingFieldFound = null,
                BadDataFound = null,
                DetectColumnCountChanges = false,
                IgnoreBlankLines = true
            };

            // UTF-8 with BOM detection; leave the underlying stream owned by the caller.
            using var reader = new StreamReader(csvStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            using var csv = new CsvReader(reader, config);

            if (!csv.Read() || !csv.ReadHeader())
            {
                result.ValidationMessage = "The CSV file is empty or has no header row.";
                return result;
            }

            string[] header = csv.HeaderRecord ?? Array.Empty<string>();

            if (!header.Any(h => h.Equals("item_name", StringComparison.OrdinalIgnoreCase)))
            {
                result.ValidationMessage = "The CSV header is missing the required 'item_name' column.";
                return result;
            }

            foreach (var column in header)
            {
                if (!ReservedColumns.Contains(column) && !string.IsNullOrWhiteSpace(column))
                {
                    result.CultureColumns.Add(NormaliseCulture(column));
                }
            }

            if (result.CultureColumns.Count == 0)
            {
                result.ValidationMessage = "The CSV header has no language/culture columns.";
                return result;
            }

            while (csv.Read())
            {
                // CsvHelper rows are 1-based after the header, so add 1 to align with the file line number.
                int line = csv.Parser.Row;

                var row = new DictionaryImportRow
                {
                    SourceLine = line,
                    Action = (csv.GetField("action") ?? string.Empty).Trim(),
                    ParentDictionary = (csv.GetField("parent_dictionary") ?? string.Empty).Trim(),
                    ItemName = (csv.GetField("item_name") ?? string.Empty).Trim(),
                    Key = (csv.GetField("key") ?? string.Empty).Trim()
                };

                foreach (var rawHeader in header)
                {
                    if (ReservedColumns.Contains(rawHeader) || string.IsNullOrWhiteSpace(rawHeader))
                    {
                        continue;
                    }

                    string culture = NormaliseCulture(rawHeader);
                    string? value = csv.GetField(rawHeader);
                    row.Translations[culture] = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
                }

                result.Rows.Add(row);
            }

            result.IsValid = true;
            return result;
        }

        /// <summary>
        /// Normalises a culture code so that, for example, en_us matches en-US.
        /// </summary>
        public static string NormaliseCulture(string culture)
        {
            return (culture ?? string.Empty).Trim().Replace('_', '-');
        }

        /// <summary>
        /// Expands a camelCase parent key into the Title Case dictionary item key,
        /// e.g. applyForm => "Apply Form".
        /// </summary>
        public static string ExpandParentKey(string camelCaseKey)
        {
            if (string.IsNullOrWhiteSpace(camelCaseKey))
            {
                return string.Empty;
            }

            string trimmed = camelCaseKey.Trim();
            var builder = new StringBuilder(trimmed.Length + 8);

            for (int i = 0; i < trimmed.Length; i++)
            {
                char current = trimmed[i];

                // Insert a space before an upper-case letter that follows a lower-case letter or digit.
                if (i > 0 && char.IsUpper(current) && (char.IsLower(trimmed[i - 1]) || char.IsDigit(trimmed[i - 1])))
                {
                    builder.Append(' ');
                }

                builder.Append(current);
            }

            // Title-case each space-separated word (uppercasing the first character only).
            string spaced = builder.ToString();
            var words = spaced.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
            {
                words[i] = char.ToUpperInvariant(words[i][0]) + words[i].Substring(1);
            }

            return string.Join(' ', words);
        }
    }
}
