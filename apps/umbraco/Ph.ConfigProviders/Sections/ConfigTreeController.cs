using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Trees;
using Umbraco.Cms.Web.BackOffice.Trees;
using Umbraco.Cms.Web.Common.Attributes;
using Umbraco.Cms.Web.Common.ModelBinders;

namespace Ph.ConfigProviders.Sections
{
    /// <summary>
    /// The App Settings section tree controller
    /// </summary>
    [Tree(SectionConstants.SectionAlias, treeAlias: SectionConstants.TreeAlias, TreeTitle = SectionConstants.SectionName, SortOrder = 5)]
    [PluginController(SectionConstants.PluginAreaName)]
    public sealed class ConfigTreeController : TreeController
    {
        private static readonly string baseUrl = $"{SectionConstants.SectionAlias}/{SectionConstants.TreeAlias}/";
        private static readonly string[] environments = ["Production", "Staging", "Development"];

        private readonly IMenuItemCollectionFactory menuItemCollectionFactory;

        public ConfigTreeController(ILocalizedTextService localizedTextService, UmbracoApiControllerTypeCollection umbracoApiControllerTypeCollection, IEventAggregator eventAggregator, IMenuItemCollectionFactory menuItemCollectionFactory)
            : base(localizedTextService, umbracoApiControllerTypeCollection, eventAggregator)
        {
            this.menuItemCollectionFactory = menuItemCollectionFactory ?? throw new ArgumentNullException(nameof(menuItemCollectionFactory));
        }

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
                root.RoutePath = string.Format("{0}/{1}/{2}", SectionConstants.SectionAlias, SectionConstants.TreeAlias, "list");
                root.Icon = "icon-script-alt";
                root.HasChildren = true;
                root.MenuUrl = null;
            }

            return root;
        }

        protected override ActionResult<MenuItemCollection> GetMenuForNode(string id, [ModelBinder(typeof(HttpQueryStringModelBinder))] FormCollection queryStrings)
        {
            var menu = menuItemCollectionFactory.Create();
            return menu;
        }

        protected override ActionResult<TreeNodeCollection> GetTreeNodes(string id, [ModelBinder(typeof(HttpQueryStringModelBinder))] FormCollection queryStrings)
        {
            var tree = new TreeNodeCollection();

            const string rootId = "Global";

            if (id == Constants.System.RootString)
            {
                tree.Add(CreateTreeNode(rootId, id, queryStrings, "Global Settings", "icon-settings", hasChildren: true, baseUrl + "list"));
                tree.Add(CreateTreeNode(rootId, id, queryStrings, "Environment", "icon-terminal", hasChildren: false, baseUrl + "env"));
                tree.Add(CreateTreeNode(rootId, id, queryStrings, "Help", "icon-help-alt", hasChildren: false, baseUrl + "help"));
            }

            if (id == rootId)
            {
                tree.AddRange(PopulateTreeNodes(rootId, queryStrings));
            }

            return tree;
        }

        private TreeNodeCollection PopulateTreeNodes(string parentId, FormCollection qs)
        {
            TreeNodeCollection nodes = new();

            // path is PluginController name + area name + template name

            foreach (var env in environments)
            {
                nodes.Add(CreateTreeNode(env, parentId, qs, env, "icon-settings-alt", false, baseUrl + "list/" + env));
            }

            return nodes;
        }
    }
}
