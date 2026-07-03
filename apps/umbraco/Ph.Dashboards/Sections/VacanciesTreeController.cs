using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.Import.Core.Services;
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
    /// The vacancies custom section tree controller
    /// </summary>
    [Tree(VacanciesSettings.SectionAlias, treeAlias: VacanciesSettings.TreeAlias, TreeTitle = VacanciesSettings.SectionName, SortOrder = 1)]
    [PluginController(VacanciesSettings.PluginAreaName)]
    public sealed class VacanciesTreeController : TreeController
    {
        private static readonly string baseUrl = $"{VacanciesSettings.SectionAlias}/{VacanciesSettings.TreeAlias}/";

        private readonly IBackOfficeSecurityAccessor backOfficeSecurityAccessor;
        private readonly IMenuItemCollectionFactory menuItemCollectionFactory;
        private readonly IOptions<FeaturesConfig> featuresConfig;
        private readonly IDashboardMaintenanceService dashboardMaintenanceService;
        private readonly IDashboardContentService dashboardContentService;

        public VacanciesTreeController(ILocalizedTextService localizedTextService, UmbracoApiControllerTypeCollection umbracoApiControllerTypeCollection, IEventAggregator eventAggregator, IMenuItemCollectionFactory menuItemCollectionFactory, IBackOfficeSecurityAccessor backOfficeSecurityAccessor, IOptions<FeaturesConfig> featuresConfigOptions, IDashboardMaintenanceService dashboardMaintenanceService, IDashboardContentService dashboardContentService)
            : base(localizedTextService, umbracoApiControllerTypeCollection, eventAggregator)
        {
            this.backOfficeSecurityAccessor = backOfficeSecurityAccessor ?? throw new ArgumentNullException(nameof(backOfficeSecurityAccessor));
            this.menuItemCollectionFactory = menuItemCollectionFactory ?? throw new ArgumentNullException(nameof(menuItemCollectionFactory));
            this.featuresConfig = featuresConfigOptions ?? throw new ArgumentNullException(nameof(featuresConfigOptions));
            this.dashboardMaintenanceService = dashboardMaintenanceService;
            this.dashboardContentService = dashboardContentService;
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
                root.RoutePath = string.Format("{0}/{1}/{2}", VacanciesSettings.SectionAlias, VacanciesSettings.TreeAlias, "intro");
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

            var tree = new TreeNodeCollection();

            if (parentId == Constants.System.RootString)
            {
                tree.Add(CreateTreeNode("intro", parentId, qs, "Overview", "icon-billboard", false, baseUrl + "intro"));
                tree.Add(CreateTreeNode("log", parentId, qs, "Import Log", "icon-server-alt", true, baseUrl + "log"));

                if (this.featuresConfig.Value.JobGrader)
                {
                    tree.Add(CreateTreeNode("grader", parentId, qs, "Job Grader", "icon-dashboard", false, baseUrl + "grader"));
                }

                var user = backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser;

                if (user != null && user.IsAdmin())
                {
                    tree.Add(CreateTreeNode("maintenance", parentId, qs, "Maintenance", "icon-settings", false, baseUrl + "maintenance"));

                    if (this.dashboardContentService.SupportsIntegrationInformation() || this.dashboardContentService.SupprtsIntegrationChecks())
                    {
                        tree.Add(CreateTreeNode("integration", parentId, qs, "Integration", "icon-handshake", false, baseUrl + "integration"));
                    }

                    if (this.dashboardMaintenanceService.GetType().Name == "GtsMaintenanceDashboardService")
                    {
                        tree.Add(CreateTreeNode("gtsInfo", parentId, qs, "GTS Management", "icon-cloud", false, baseUrl + "gtsInfo"));
                    }

                    if (this.dashboardContentService.SupportsAtsJobSearch())
                    {
                        tree.Add(CreateTreeNode("atsjobsearch", parentId, qs, "ATS Job Search", "icon-search", false, baseUrl + "atsJobSearch"));
                    }
                }

                if (this.dashboardContentService.SupportsApplicationsList())
                {
                    tree.Add(CreateTreeNode("applications", parentId, qs, "Applications", "icon-inbox-full", false, baseUrl + "applications"));
                }

                if (this.featuresConfig.Value.ApplicationsFormsEnabled)
                {
                    tree.Add(CreateTreeNode("applicationLogs", parentId, qs, "Application Logs", "icon-script", true, baseUrl + "applicationLogs"));
                }

                if (this.dashboardContentService.SupportsCandidatesSearch())
                {
                    tree.Add(CreateTreeNode("candidates", parentId, qs, "Candidates", "icon-employee", false, baseUrl + "candidates"));
                }
            }

            if (parentId == "log")
            {
                tree.Add(CreateTreeNode("logHistory", "log", qs, "Log History", "icon-calendar-alt", false, baseUrl + "logHistory"));
            }
            else if (parentId == "applicationLogs")
            {
                // New node for rolling 30-day stats
                tree.Add(CreateTreeNode("applicationLogRecent", "applicationLogs", qs, "Recent Activity", "icon-chart-curve", false, baseUrl + "applicationLogRecent"));

                // Existing historical node
                tree.Add(CreateTreeNode("applicationLogHistory", "applicationLogs", qs, "Monthly Aggregates", "icon-calendar-alt", false, baseUrl + "applicationLogHistory"));
            }

            return tree;
        }
    }
}
