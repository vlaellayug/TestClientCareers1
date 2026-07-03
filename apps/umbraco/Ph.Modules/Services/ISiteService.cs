using Ph.Modules.Blog;
using Ph.Modules.Cookies;
using Ph.Modules.Events.Beamery;
using Ph.Modules.Events.Umbraco;
using Ph.Modules.Home;
using Ph.Modules.Locations;
using Ph.Modules.NotFound;
using Ph.Modules.Search;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Services
{
    /// <summary>
    /// Represents a service that gets key sitewide pages
    /// </summary>
    public interface ISiteService
    {
        /// <summary>
        /// Gets the 404 Not Found page, if present
        /// </summary>
        PageNotFound? Get404Page();

        /// <summary>
        /// Gets the root blog listing page, if present
        /// </summary>
        BlogListing? GetBlog();

        /// <summary>
        /// Gets the home page of the site, if present
        /// </summary>
        HomePage GetHomePage();

        /// <summary>
        /// Returns the home page for the current variation context, or null if it is unpublished or absent.
        /// </summary>
        HomePage? TryGetHomePage();

        /// <summary>
        /// Gets the locations listing page, if present
        /// </summary>
        LocationListing? GetLocationsPage();

        /// <summary>
        /// Gets the sitemap page, if present
        /// </summary>
        Sitemap? GetSiteMapPage();

        /// <summary>
        /// Gets the site-wide search page, if present
        /// </summary>
        SiteSearch? GetSiteSearchPage();

        /// <summary>
        /// Gets the site settings page, if present
        /// </summary>
        SiteSettings GetSiteSettings();

        /// <summary>
        /// Gets the team listing page, if present
        /// </summary>
        TeamListing? GetTeamsPage();

        /// <summary>
        /// Get the job alert configuration and settings, if present
        /// </summary>
        JobAlertSettings? GetJobAlertSettings();

        /// <summary>
        /// Get the recognition email configuration and settings, if present
        /// </summary>
        RecognitionsSettings? GetRecognitionSettings();

        /// <summary>
        /// Get the job data configuration and settings, if present
        /// </summary>
        JobDataSettings? GetJobDataSettings();

        /// <summary>
        /// Get the company data settings, if present
        /// </summary>
        CompanyDataSettings? GetCompanyDataSettings();

        /// <summary>
        /// Gets the Cookie management page
        /// </summary>
        CookiePage? GetCookiesPage();

        /// <summary>
        /// Gets the events listing page, if present
        /// </summary>
        EventListing? GetEventsPage() => this.GetHomePage().FirstChild<EventListing>();

        /// <summary>
        /// Gets the beamert events listing page, if present
        /// </summary>
        BeameryEventListing? GetBeameryEventsPage() => this.GetHomePage().FirstChild<BeameryEventListing>();

        /// <summary>
        /// Gets the BlogRssFeed page under the Blog, if present
        /// </summary>
        IPublishedContent? GetBlogRssFeedPage();

    }
}
