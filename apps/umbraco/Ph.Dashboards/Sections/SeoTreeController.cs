using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Trees;
using Umbraco.Cms.Web.BackOffice.Trees;
using Umbraco.Cms.Web.Common.Attributes;
using Umbraco.Cms.Web.Common.ModelBinders;

namespace Ph.Dashboards.Sections
{
    /// <summary>
    /// The SEO section custom tree controller (which houses the bulk metadata editor etc)
    /// </summary>
    [Tree(SeoTreeSettings.SectionAlias, treeAlias: SeoTreeSettings.TreeAlias, TreeTitle = SeoTreeSettings.SectionName, SortOrder = 1)]
    [PluginController(SeoTreeSettings.PluginAreaName)]
    public sealed class SeoTreeController : TreeController
    {
        private static readonly string baseUrl = $"{SeoTreeSettings.SectionAlias}/{SeoTreeSettings.TreeAlias}/";

        private readonly IMenuItemCollectionFactory menuItemCollectionFactory;

        public SeoTreeController(ILocalizedTextService localizedTextService, UmbracoApiControllerTypeCollection umbracoApiControllerTypeCollection, IEventAggregator eventAggregator, IMenuItemCollectionFactory menuItemCollectionFactory)
            : base(localizedTextService, umbracoApiControllerTypeCollection, eventAggregator)
        {
            this.menuItemCollectionFactory = menuItemCollectionFactory ?? throw new ArgumentNullException(nameof(menuItemCollectionFactory));
        }

        /// <summary>
        /// Enables the root node to load the 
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
                root.RoutePath = string.Format("{0}/{1}/{2}", SeoTreeSettings.SectionAlias, SeoTreeSettings.TreeAlias, "intro");
                root.Icon = "icon-console";
                root.HasChildren = true;
                root.MenuUrl = null;
            }

            return root;
        }

        protected override ActionResult<MenuItemCollection> GetMenuForNode(string id, [ModelBinder(typeof(HttpQueryStringModelBinder))] FormCollection queryStrings)
        {
            var menu = this.menuItemCollectionFactory.Create();
            return menu;
        }

        protected override ActionResult<TreeNodeCollection> GetTreeNodes(string id, [ModelBinder(typeof(HttpQueryStringModelBinder))] FormCollection queryStrings)
        {
            return PopulateTreeNodes(id, queryStrings);
        }

        private TreeNodeCollection PopulateTreeNodes(string parentId, FormCollection qs)
        {
            // path is PluginController name + area name + template name

            var tree = new TreeNodeCollection
            {
                CreateTreeNode("intro", parentId, qs, "Bulk Update", "icon-page-up", false, baseUrl + "intro")
            };

            return tree;
        }
    }
}
