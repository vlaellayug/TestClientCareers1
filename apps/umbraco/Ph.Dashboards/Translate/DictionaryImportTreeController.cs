using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models.Trees;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Trees;
using Umbraco.Cms.Web.BackOffice.Trees;
using Umbraco.Cms.Web.Common.Attributes;
using Umbraco.Cms.Web.Common.ModelBinders;

namespace Ph.Dashboards.Translate
{
    /// <summary>
    /// Registers the dictionary CSV import tree under the built-in Translation section.
    /// Registering a real tree (rather than a hand-rolled Angular route) lets Umbraco's native
    /// routing resolve the full-width view on hard-reload via its /section/tree/method convention.
    /// </summary>
    [Tree(DictionaryImportTreeSettings.SectionAlias, treeAlias: DictionaryImportTreeSettings.TreeAlias, TreeTitle = DictionaryImportTreeSettings.TreeTitle, SortOrder = 2)]
    [PluginController(DictionaryImportTreeSettings.PluginAreaName)]
    public sealed class DictionaryImportTreeController : TreeController
    {
        private static readonly string importRoute = $"{DictionaryImportTreeSettings.SectionAlias}/{DictionaryImportTreeSettings.TreeAlias}/{DictionaryImportTreeSettings.ImportMethod}";

        private readonly IMenuItemCollectionFactory menuItemCollectionFactory;

        public DictionaryImportTreeController(ILocalizedTextService localizedTextService, UmbracoApiControllerTypeCollection umbracoApiControllerTypeCollection, IEventAggregator eventAggregator, IMenuItemCollectionFactory menuItemCollectionFactory)
            : base(localizedTextService, umbracoApiControllerTypeCollection, eventAggregator)
        {
            this.menuItemCollectionFactory = menuItemCollectionFactory ?? throw new ArgumentNullException(nameof(menuItemCollectionFactory));
        }

        /// <summary>
        /// The root node routes straight to the import view; the tree has no children.
        /// </summary>
        protected override ActionResult<TreeNode?> CreateRootNode(FormCollection queryStrings)
        {
            var rootResult = base.CreateRootNode(queryStrings);

            if (rootResult.Result is not null)
            {
                return rootResult;
            }

            var root = rootResult.Value;

            if (root != null)
            {
                root.RoutePath = importRoute;
                root.Icon = "icon-page-up";
                root.HasChildren = false;
                root.MenuUrl = null;
            }

            return root;
        }

        protected override ActionResult<MenuItemCollection> GetMenuForNode(string id, [ModelBinder(typeof(HttpQueryStringModelBinder))] FormCollection queryStrings)
        {
            return this.menuItemCollectionFactory.Create();
        }

        protected override ActionResult<TreeNodeCollection> GetTreeNodes(string id, [ModelBinder(typeof(HttpQueryStringModelBinder))] FormCollection queryStrings)
        {
            // Single-purpose tree: no child nodes.
            return new TreeNodeCollection();
        }
    }
}
