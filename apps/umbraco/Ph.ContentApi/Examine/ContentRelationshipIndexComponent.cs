using Examine;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Examine;

namespace Ph.ContentApi.Examine
{
    /// <summary>
    /// Component that adds custom relationship fields to the Examine index for content items.
    /// Adds _parentId and _ancestorIds for fetch parameter support.
    /// </summary>
    public class ContentRelationshipIndexComponent : IComponent
    {
        private readonly IExamineManager examineManager;
        private readonly IUmbracoContextFactory umbracoContextFactory;

        public ContentRelationshipIndexComponent(
            IExamineManager examineManager,
            IUmbracoContextFactory umbracoContextFactory)
        {
            this.examineManager = examineManager;
            this.umbracoContextFactory = umbracoContextFactory;
        }

        public void Initialize()
        {
            // Get the external index
            if (!examineManager.TryGetIndex(Constants.UmbracoIndexes.ExternalIndexName, out var index))
            {
                return;
            }

            // Subscribe to the TransformingIndexValues event
            if (index is BaseIndexProvider baseIndex)
            {
                baseIndex.TransformingIndexValues += BaseIndex_TransformingIndexValues;
            }
        }

        private void BaseIndex_TransformingIndexValues(object? sender, IndexingItemEventArgs e)
        {
            // Only process content items (not media or members)
            if (e.ValueSet.Category != IndexTypes.Content)
            {
                return;
            }

            // Get the content key from the value set
            if (!int.TryParse(e.ValueSet.Id, out var contentId))
            {
                return;
            }

            // Get the published content to access tree structure
            using var umbracoContext = umbracoContextFactory.EnsureUmbracoContext();
            var publishedContent = umbracoContext.UmbracoContext.Content?.GetById(contentId);

            if (publishedContent == null)
            {
                return;
            }

            // Create a new dictionary with the existing values plus our custom fields
            var updatedValues = e.ValueSet.Values.ToDictionary(
                x => x.Key,
                x => (IEnumerable<object>)x.Value.ToList());

            // Add parent ID
            if (publishedContent.Parent != null)
            {
                updatedValues["_parentId"] = new List<object> { publishedContent.Parent.Key.ToString() };
            }

            // Add ancestor IDs (all ancestors up to root, excluding root itself)
            var ancestorIds = publishedContent.Ancestors()
                .Select(a => (object)a.Key.ToString())
                .ToList();

            if (ancestorIds.Count != 0)
            {
                updatedValues["_ancestorIds"] = ancestorIds;
            }

            // Replace the ValueSet with a new one containing the updated values
            e.SetValues(updatedValues);
        }

        public void Terminate()
        {
            // Unsubscribe from events if needed
            if (examineManager.TryGetIndex(Constants.UmbracoIndexes.ExternalIndexName, out var index))
            {
                if (index is BaseIndexProvider baseIndex)
                {
                    baseIndex.TransformingIndexValues -= BaseIndex_TransformingIndexValues;
                }
            }
        }
    }
}
