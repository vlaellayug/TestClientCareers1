using Ph.BasePackage.Core;
using Ph.Examine.Searcher;
using Ph.Modules.Language;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Services
{
    /// <summary>
    /// Defines the base class for services that search for nodes using Examine
    /// </summary>
    public abstract class SearchableNodeService
    {
        /// <summary>
        /// Gets the default fields to search
        /// </summary>
        protected static readonly List<SearchField> defaultFieldsToSearch =
        [
            new(PhConstants.Content.NodeName, 20, 0.6f),
            new(PhConstants.Content.Heading, 10, 0.6f),
            new(PhConstants.Content.Heading, 10, 0.6f, invariant: true),
            new(PhConstants.Content.MetaKeywords, 3, 0.7f),
            new(PhConstants.Content.Summary, 2, 0.9f),
            new(PhConstants.Content.ContentBlocks, 1, 0.9F),
            new(PhConstants.Content.BodyText, 1, 0.9f)
        ];

        protected readonly ILanguageSettings languageSettings;
        protected readonly IExamineSearcher examineSearcher;
        protected readonly IPublishedContentQuery contentQuery;

        protected SearchableNodeService(ILanguageSettings languageSettings, IExamineSearcher examineSearcher, IPublishedContentQuery contentQuery)
        {
            this.languageSettings = languageSettings;
            this.examineSearcher = examineSearcher;
            this.contentQuery = contentQuery;
        }

        /// <summary>
        /// Searches for nodes of a particular type using Examine
        /// </summary>
        /// <typeparam name="T">The model type to return results as</typeparam>
        /// <param name="startNodeId">The ID of the node beneath which to search</param>
        /// <param name="nodeAlias">The alias of the type of node to search</param>
        /// <param name="searchTerm">The optional search term to search for</param>
        /// <param name="culture">The optional culture</param>
        /// <param name="fieldsToSearch">The optional list of fields to search - when left empty uses the <see cref="defaultFieldsToSearch"/> </param>
        /// <returns></returns>
        protected IEnumerable<T> SearchNodesUsingExamine<T>(int startNodeId, string nodeAlias, string searchTerm, string? culture, List<SearchField>? fieldsToSearch = null) where T : IPublishedContent
        {
            fieldsToSearch ??= defaultFieldsToSearch;

            if (!languageSettings.IsMultiCulture)
            {
                culture = null;
            }

            this.examineSearcher.StartNodeId = startNodeId;
            this.examineSearcher.AliasesToSearch.Add(nodeAlias);

            var response = this.examineSearcher.Search(searchTerm, fieldsToSearch, PhConstants.Search.ExternalIndex, culture);

            if (response.HasResults)
            {
                var contentItems = (IEnumerable<IPublishedContent>)response.SearchResults.Select(x => this.contentQuery.Content(Convert.ToInt32(x.Id))).Where(x => x != null);

                return contentItems.Cast<T>() ?? [];
            }

            return [];
        }
    }
}
