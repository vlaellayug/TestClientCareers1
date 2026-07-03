using System.Reflection;
using Ph.BasePackage.Configuration;
using Ph.JobsBoard.Apply;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

namespace Ph.JobsBoard.Services
{
    /// <inheritdoc/>
    public sealed class JobBoardSiteService : IJobBoardSiteService
    {
        private readonly ISiteService siteService;
        private readonly IUmbracoContextFactory umbracoContextFactory;

        public JobBoardSiteService(ISiteService siteService, IUmbracoContextFactory umbracoContextFactory)
        {
            this.siteService = siteService;
            this.umbracoContextFactory = umbracoContextFactory;
        }

        /// <inheritdoc/>
        public JobBoard GetJobsBoard()
        {
            // SiteService.GetHomePage() disposes its own Umbraco context before returning, so the
            // subsequent FirstChild/Children navigation must run inside a context kept active here,
            // otherwise published-content access throws "Wasn't possible to get a valid Snapshot".
            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            return siteService.GetHomePage().FirstChild<JobBoard>()
                ?? throw new InvalidOperationException("A Job Board page needs to have been created before we can use this service");
        }

        /// <inheritdoc/>
        public JobSaved? GetSavedJobsPage()
        {
            using var _ = umbracoContextFactory.EnsureUmbracoContext();
            return GetJobsBoard().FirstChild<JobSaved>();
        }

        /// <inheritdoc/>
        public JobDetail? GetJobDetailPage()
        {
            using var _ = umbracoContextFactory.EnsureUmbracoContext();
            return GetJobsBoard().FirstChild<JobDetail>();
        }

        /// <inheritdoc/>
        public JobAlertSubscribe? GetJobAlertSubscribePage()
        {
            using var _ = umbracoContextFactory.EnsureUmbracoContext();
            return GetJobsBoard().ChildrenForAllCultures?.FirstOrDefault(x => x.IsDocumentType("jobAlertSubscribe")) as JobAlertSubscribe;
        }

        /// <inheritdoc/>
        public JobAlertUnsubscribe? GetJobAlertUnsubscribePage()
        {
            using var _ = umbracoContextFactory.EnsureUmbracoContext();
            return GetJobsBoard().ChildrenForAllCultures?.FirstOrDefault(x => x.IsDocumentType("jobAlertUnsubscribe")) as JobAlertUnsubscribe;
        }

        /// <inheritdoc/>
        public JobXmlFeed? GetJobXmlFeedPage()
        {
            using var _ = umbracoContextFactory.EnsureUmbracoContext();
            return GetJobsBoard().ChildrenForAllCultures?.FirstOrDefault(x => x.IsDocumentType("jobXmlFeed")) as JobXmlFeed;
        }

        /// <inheritdoc/>
        public T? GetApplicationPage<T>() where T : ApplicationPageBase
        {
            var attribute = typeof(T).GetCustomAttribute<PublishedModelAttribute>(inherit: false);
            var alias = attribute?.ContentTypeAlias;

            if (string.IsNullOrEmpty(alias))
            {
                return null;
            }

            using var _ = umbracoContextFactory.EnsureUmbracoContext();
            return GetJobsBoard().ChildrenForAllCultures?.FirstOrDefault(x => x.IsDocumentType(alias)) as T;
        }

        /// <inheritdoc/>
        public ApplicationPageBase? GetApplicationPage(ApplicationFormProvider provider)
        {
            if (!ApplyPageHelper.TryGetApplyPageAlias(provider, out var alias))
            {
                return null;
            }

            using var _ = umbracoContextFactory.EnsureUmbracoContext();
            return GetJobsBoard().ChildrenForAllCultures?.FirstOrDefault(x => x.IsDocumentType(alias)) as ApplicationPageBase;
        }
    }
}
