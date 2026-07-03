using Lucene.Net.Analysis;
using Lucene.Net.Analysis.Core;
using Lucene.Net.Search;

namespace Ph.Examine.Searcher
{
    public static class ParserHelper
    {
        /// <summary>
        /// Parses a raw query
        /// </summary>
        /// <param name="rawQuery">The raw query</param>
        /// <param name="analyzer">The analyzer to use</param>
        /// <returns>A query</returns>
        public static Query ParseRawQuery(string rawQuery, Analyzer analyzer)
        {
            var parser = new Lucene.Net.QueryParsers.Analyzing.AnalyzingQueryParser(Lucene.Net.Util.LuceneVersion.LUCENE_48, "", analyzer);
            return parser.Parse(rawQuery);
        }

        /// <summary>
        /// Parses a raw query using the <see cref="KeywordAnalyzer"/>
        /// </summary>
        /// <param name="rawQuery">The raw query</param>
        /// <returns>A query</returns>
        public static Query ParseRawQuery(string rawQuery)
        {
            return ParseRawQuery(rawQuery, new KeywordAnalyzer());
        }

        /// <summary>
        /// Converts the culture name to the format appended to an index field
        /// </summary>
        /// <param name="culture">The culture to convert</param>
        public static string ConvertCultureToIndexFormat(string? culture)
        {
            return !string.IsNullOrEmpty(culture) ? "_" + culture.ToLowerInvariant() : string.Empty;
        }
    }
}