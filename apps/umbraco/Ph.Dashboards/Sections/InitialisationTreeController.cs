using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Trees;
using Umbraco.Cms.Web.BackOffice.Trees;
using Umbraco.Cms.Web.Common.Attributes;
using Umbraco.Cms.Web.Common.ModelBinders;

namespace Ph.Dashboards.Sections
{
    /// <summary>
    /// Tree Controller custom section for Initialising the site
    /// </summary>
    [Tree(Constants.Applications.Settings, treeAlias: InitialisationTreeSettings.TreeAlias, TreeTitle = "Initialisation", TreeGroup = Constants.Trees.Groups.ThirdParty, SortOrder = 15)]
    [PluginController(InitialisationTreeSettings.PluginAreaName)]
    public sealed class InitialisationTreeController : TreeController
    {
        private readonly IBackOfficeSecurityAccessor backOfficeSecurityAccessor;
        private readonly IMenuItemCollectionFactory menuItemCollectionFactory;

        public InitialisationTreeController(ILocalizedTextService localizedTextService, UmbracoApiControllerTypeCollection umbracoApiControllerTypeCollection, IEventAggregator eventAggregator, IMenuItemCollectionFactory menuItemCollectionFactory, IBackOfficeSecurityAccessor backOfficeSecurityAccessor)
            : base(localizedTextService, umbracoApiControllerTypeCollection, eventAggregator)
        {
            this.backOfficeSecurityAccessor = backOfficeSecurityAccessor ?? throw new ArgumentNullException(nameof(backOfficeSecurityAccessor));
            this.menuItemCollectionFactory = menuItemCollectionFactory ?? throw new ArgumentNullException(nameof(menuItemCollectionFactory));
        }

        private static readonly string baseUrl = $"{Constants.Applications.Settings}/{InitialisationTreeSettings.TreeAlias}/";

        /// <summary>
        /// Enables the root node to load the default template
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
                root.RoutePath = string.Format("{0}/{1}/{2}", Constants.Applications.Settings, InitialisationTreeSettings.TreeAlias, "intro");
                root.Icon = "icon-umb-developer";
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
                CreateTreeNode("intro", parentId, qs, "Overview", "icon-umb-developer", false, baseUrl + "intro"),
                CreateTreeNode("variations", parentId, qs, "Page Variations", "icon-page-add", false, baseUrl + "variations"),
                CreateTreeNode("clone", parentId, qs, "Site Cloning", "icon-umb-translation", false, baseUrl + "clone"),
                CreateTreeNode("userReferences", parentId, qs, "User Cleanup", "icon-users", false, baseUrl + "userReferences")
            };

            return tree;
        }
    }
}
