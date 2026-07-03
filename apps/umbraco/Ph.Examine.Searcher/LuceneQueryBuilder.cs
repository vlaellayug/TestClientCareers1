using Examine;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Umbraco.Cms.Core;

namespace Ph.Examine.Searcher
{
    /// <summary>
    /// Used to construct a Lucene search query
    /// </summary>
    /// <remarks>
    /// See http://lucene.apache.org/core/3_0_3/queryparsersyntax.html for more information
    ///
    /// Offers more flexibility than using umbraco query language
    /// </remarks>
    public sealed partial class LuceneQueryBuilder : IQueryBuilder
    {
        // Common "stop" words to be stripped from any search phrase
        private static readonly string[] stopwords = ["a", "an", "and", "are", "as", "at", "be", "but", "by", "for", "if", "in", "into", "is", "no", "not", "of", "on", "or", "such", "that", "the", "their", "then", "there", "these", "they", "this", "to", "was", "will", "with"];

        private static readonly Regex exactMatchRegex = GenerateExactMatchRegex(); // used to determine if a string is surrounded by double quotes for "exact match" semantics

        private static readonly Regex splitOnWhiteSpaceRegex = SplitOnWhiteSpaceRegex(); // used to split a string on any whitespace

        private readonly IPublishedContentQuery contentQuery;

        private static readonly Regex nonAlphaChars = NonAlphaCharsRegex();

        private bool isExactMatch = false;

        public LuceneQueryBuilder(IPublishedContentQuery contentQuery)
        {
            this.contentQuery = contentQuery ?? throw new ArgumentNullException(nameof(contentQuery));
        }

        /// <summary>
        /// Gets the type of index to be searched (eg. Content, Media, All)
        /// </summary>
        public IndexType IndexType { get; set; }

        /// <summary>
        /// Get or set the ID of the Umbraco node to start searching from
        /// </summary>
        public int? StartNodeId { get; set; }

        /// <summary>
        /// Get or set a DateRange to search on (NOT CURRENTLY WORKING!)
        /// </summary>
        public DateRange? DateRangeToSearch { get; set; }

        /// <summary>
        /// Get or append to a "white list" of document type aliases to specifically include in the search (none means search all nodes)
        /// </summary>
        public List<string> AliasesToSearch { get; } = [];

        /// <summary>
        /// Get or append to a "black list" of document type aliases to ignore in the search
        /// </summary>
        public List<string> AliasesToIgnore { get; } = [];

        /// <summary>
        /// When true (default) documents with no template are not returned
        /// </summary>
        public bool IgnoreDocumentsWithNoTemplate { get; set; } = true;

        /// <summary>
        /// When set to a value then if a document has this property set to "true" for the named alias it will be ignored. Default is "doNotIndex";
        /// </summary>
        public string DoNotIndexProperty { get; set; } = "doNotIndex";

        /// <summary>
        /// Builds the Lucene search query
        /// </summary>
        /// <returns>The raw Lucene search query string</returns>
        public string BuildQuery(string searchPhrase, IEnumerable<ISearchField> fieldsToSearch, string? culture = null)
        {
            if (string.IsNullOrEmpty(searchPhrase))
            {
                throw new ArgumentException("The search phrase cannot be null or empty.", nameof(searchPhrase));
            }

            this.isExactMatch = exactMatchRegex.IsMatch(searchPhrase); // if search phrase quoted then use an exact match search

            searchPhrase = nonAlphaChars.Replace(searchPhrase.ToLower(), " ").Trim();

            if (searchPhrase.Length < 2)
            {
                throw new ArgumentException("The search phrase must be longer than one character when stripped of special characters.", nameof(searchPhrase));
            }

            if (fieldsToSearch == null || !fieldsToSearch.Any())
            {
                throw new ArgumentException("The fields to search cannot be null or empty", nameof(fieldsToSearch));
            }

            if (stopwords.Contains(searchPhrase, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException(string.Format("Your search phrase contained a single common word ('{0}') that would return no results.\nPlease try a different word or phrase.", searchPhrase));
            }

            if (searchPhrase.Length > 256)
            {
                searchPhrase = searchPhrase[..256];
            }

            searchPhrase = searchPhrase.Trim();

            culture = ParserHelper.ConvertCultureToIndexFormat(culture);

            // Split the search phrase into individual words (splitting on whitespace)
            var words = splitOnWhiteSpaceRegex.Split(searchPhrase);

            var query = new StringBuilder();

            // If we are not searching all indexes then append the index to search to the query
            if (this.IndexType != IndexType.All)
            {
                query.AppendFormat(CultureInfo.InvariantCulture, " +__IndexType:{0} +", this.IndexType.ToString().ToLowerInvariant());
            }

            query.Append('(');

            // If using exact match OR there is more than one search term then add the entire phrase as a search to see if anything matches it all
            if (this.isExactMatch || words.Length > 1)
            {
                query.Append('(');
                foreach (var field in fieldsToSearch)
                {
                    string? cultureToSet = field.Invariant ? null : culture;
                    query.AppendFormat(CultureInfo.InvariantCulture, "{0}{1}:\"{2}\"{3} ", field.Name, cultureToSet, searchPhrase.Escape().Value, field.Boost.HasValue ? "^" + field.Boost.Value.ToString(CultureInfo.InvariantCulture) : string.Empty);
                }
                query.Append(") ");
            }

            if (!this.isExactMatch)
            {
                // Now add each individual word (over 1 character and not in stop words) in the search phrase
                var wordsToSearch = words.Where(w => w.Length > 1 && !stopwords.Contains(w)).ToList();

                // If a word contains a hyphen we add two words - one with space replacing hyphen and one as a single word
                for (int i = 0; i < wordsToSearch.Count; i++)
                {
                    var word = wordsToSearch[i];

                    if (word.Contains('-'))
                    {
                        wordsToSearch.Add(word.Replace("-", string.Empty));
                        wordsToSearch[i] = wordsToSearch[i].Replace('-', ' ');
                    };
                }

                foreach (var word in wordsToSearch)
                {
                    query.Append('(');

                    // Now add earch field with the word
                    foreach (var field in fieldsToSearch)
                    {
                        string? cultureToSet = field.Invariant ? null : culture;
                        query.AppendFormat(CultureInfo.InvariantCulture, "{0}{1}:{2}{3} ", field.Name, cultureToSet, word.Escape().Value, field.ToTermModifier());
                    }

                    query.Append(") ");
                }
            }

            query.Append(')');

            // If searching from a specific node add this to the query
            // Need to determine if this is root node or whether it has a parent
            if (this.StartNodeId.HasValue && this.StartNodeId.Value > -1 && this.IndexType != IndexType.Media)
            {
                var startNode = this.contentQuery.Content(this.StartNodeId.Value);

                if (startNode != null)
                {
                    if (startNode.Parent != null)
                    {
                        query.AppendFormat(CultureInfo.InvariantCulture, " AND __Path:\\-1,*,{0}*", this.StartNodeId.Value);
                    }
                    else
                    {
                        query.AppendFormat(CultureInfo.InvariantCulture, " AND __Path:\\-1,{0}*", this.StartNodeId.Value);
                    }
                }
            }

            // If a date range has been added then add this to the query
            if (this.DateRangeToSearch != null)
            {
                query.AppendFormat(CultureInfo.InvariantCulture, " AND {0}", this.DateRangeToSearch.ToLuceneDateRange());
            }

            // Extend query for any aliases to specifically include
            GenerateAliasesQuery(this.AliasesToSearch, query, "AND");

            // And any aliases to ignore
            GenerateAliasesQuery(this.AliasesToIgnore, query, "NOT");

            // Optionally ignore documents with no templates and a specified "do not index" property
            if (this.IgnoreDocumentsWithNoTemplate)
            {
                query.Append(" NOT templateID:0");
            }

            if (!string.IsNullOrWhiteSpace(this.DoNotIndexProperty))
            {
                query.AppendFormat(CultureInfo.InvariantCulture, " NOT {0}:1", this.DoNotIndexProperty);
            }

            return query.ToString().Trim();
        }

        /// <summary>
        /// Used to generate a list of nodeTypeAliases to append to the query
        /// </summary>
        /// <param name="aliasList">The list of aliases</param>
        /// <param name="query">The query to be appended to</param>
        /// <param name="logicOperator">The logical operator to use (eg. AND or NOT)</param>
        private static void GenerateAliasesQuery(List<string>? aliasList, StringBuilder query, string logicOperator)
        {
            if (aliasList == null)
            {
                return;
            }

            int aliasCount = aliasList.Count;

            if (aliasCount < 1)
            {
                return;
            }

            query.AppendFormat(CultureInfo.InvariantCulture, " {0} __NodeTypeAlias:(", logicOperator);

            for (int i = 0; i < aliasCount; i++)
            {
                query.AppendFormat(CultureInfo.InvariantCulture, "{0}", aliasList[i]);
                if (i < (aliasCount - 1))
                {
                    query.Append(" OR ");
                }
            }

            query.Append(") ");
        }

        [GeneratedRegex(@"^"".+""$", RegexOptions.Compiled)]
        private static partial Regex GenerateExactMatchRegex();

        [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
        private static partial Regex SplitOnWhiteSpaceRegex();

        [GeneratedRegex("[^\\p{L}\\p{N}]+")]
        private static partial Regex NonAlphaCharsRegex();
    }
}