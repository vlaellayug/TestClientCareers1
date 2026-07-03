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

namespace Ph.Alumni.BackOffice;

/// <summary>
/// Second tree under the Alumni section, sibling to the Members tree.
/// Surfaces the queue of pending access requests so admins can approve or
/// reject in one click without leaving the section.
/// </summary>
[Tree("alumni", "alumniAccessRequests", TreeTitle = "Access Requests", SortOrder = 1)]
[PluginController("Ph")]
public sealed class AlumniAccessRequestsTreeController : TreeController
{
    private readonly IMenuItemCollectionFactory menuItemCollectionFactory;

    public AlumniAccessRequestsTreeController(
        ILocalizedTextService localizedTextService,
        UmbracoApiControllerTypeCollection umbracoApiControllerTypeCollection,
        IEventAggregator eventAggregator,
        IMenuItemCollectionFactory menuItemCollectionFactory)
        : base(localizedTextService, umbracoApiControllerTypeCollection, eventAggregator)
    {
        this.menuItemCollectionFactory = menuItemCollectionFactory;
    }

    protected override ActionResult<TreeNode?> CreateRootNode(FormCollection queryStrings)
    {
        var root = base.CreateRootNode(queryStrings);
        root.Value!.RoutePath = "alumni/alumniAccessRequests/list";
        root.Value.Icon = "icon-application-window-alt";
        root.Value.HasChildren = false;
        return root;
    }

    protected override ActionResult<TreeNodeCollection> GetTreeNodes(string id, [ModelBinder(typeof(HttpQueryStringModelBinder))] FormCollection queryStrings)
        => new TreeNodeCollection();

    protected override ActionResult<MenuItemCollection> GetMenuForNode(string id, [ModelBinder(typeof(HttpQueryStringModelBinder))] FormCollection queryStrings)
        => menuItemCollectionFactory.Create();
}
