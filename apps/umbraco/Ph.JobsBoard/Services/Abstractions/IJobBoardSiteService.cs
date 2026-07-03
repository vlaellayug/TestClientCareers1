using Ph.BasePackage.Configuration;
using Ph.JobsBoard.Apply;
using Ph.JobsBoard.Content;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Provides access to JobBoard-specific pages.
    /// </summary>
    public interface IJobBoardSiteService
    {
        JobBoard GetJobsBoard();

        JobSaved? GetSavedJobsPage();

        JobDetail? GetJobDetailPage();

        JobAlertSubscribe? GetJobAlertSubscribePage();

        JobAlertUnsubscribe? GetJobAlertUnsubscribePage();

        JobXmlFeed? GetJobXmlFeedPage();

        T? GetApplicationPage<T>() where T : ApplicationPageBase;

        /// <summary>
        /// Gets the application page configured for the specified <paramref name="provider"/>.
        /// </summary>
        ApplicationPageBase? GetApplicationPage(ApplicationFormProvider provider);
    }
}
