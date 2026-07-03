using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Trees;
using Umbraco.Cms.Web.BackOffice.Trees;
using Umbraco.Cms.Web.Common.Attributes;
using Umbraco.Cms.Web.Common.ModelBinders;

namespace Ph.Recognitions.Sections
{
    /// <summary>
    /// The recognitions custom section tree controller
    /// </summary>
    [Tree(RecognitionsConfig.SectionAlias, treeAlias: RecognitionsConfig.TreeAlias, TreeTitle = RecognitionsConfig.SectionName, SortOrder = 5)]
    [PluginController(RecognitionsConfig.PluginAreaName)]
    public sealed class RecognitionsTreeController : TreeController
    {
        private static readonly string baseUrl = $"{RecognitionsConfig.SectionAlias}/{RecognitionsConfig.TreeAlias}/";

        private readonly IMenuItemCollectionFactory menuItemCollectionFactory;
        private readonly IOptions<FeaturesConfig> featuresConfig;

        public RecognitionsTreeController(ILocalizedTextService localizedTextService, UmbracoApiControllerTypeCollection umbracoApiControllerTypeCollection, IEventAggregator eventAggregator, IMenuItemCollectionFactory menuItemCollectionFactory, IOptions<FeaturesConfig> featuresConfigOptions)
            : base(localizedTextService, umbracoApiControllerTypeCollection, eventAggregator)
        {
            this.menuItemCollectionFactory = menuItemCollectionFactory ?? throw new ArgumentNullException(nameof(menuItemCollectionFactory));
            this.featuresConfig = featuresConfigOptions ?? throw new ArgumentNullException(nameof(featuresConfigOptions));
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
                root.RoutePath = string.Format("{0}/{1}/{2}", RecognitionsConfig.SectionAlias, RecognitionsConfig.TreeAlias, "overview");
                root.Icon = "icon-billboard";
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
                CreateTreeNode("overview", parentId, qs, "Overview", "icon-award", false, baseUrl + "overview"),
                CreateTreeNode("docs", parentId, qs, "Docs", "icon-help-alt", false, baseUrl + "docs")
            };

            return tree;
        }
    }
}
