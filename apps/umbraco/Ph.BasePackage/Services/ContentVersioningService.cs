using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Service to help delete previous versions of content
    /// </summary>
    public sealed class ContentVersioningService : IContentVersioningService
    {
        private readonly IContentService contentService;

        /// <summary>
        /// Instantiate the service with Umbraco's current Content Service
        /// </summary>
        /// <param name="contentService">The content service</param>
        public ContentVersioningService(IContentService contentService)
        {
            this.contentService = contentService ?? throw new ArgumentNullException(nameof(contentService));
        }

        /// <summary>
        /// Gets all site content
        /// </summary>
        public List<IContent> GetAllSiteContent()
        {
            var siteContent = new List<IContent>();

            var rootContent = this.contentService.GetRootContent();

            siteContent.AddRange(rootContent);

            foreach (var content in rootContent)
            {
                siteContent.AddRange(this.contentService.GetPagedDescendants(content.Id, 0, int.MaxValue, out _).ToList());
            }

            return siteContent;
        }

        /// <summary>
        /// Deletes all but one of the content for EVERY page in the site
        /// </summary>
        public void DeleteAllPreviousVersions()
        {
            var siteContent = this.GetAllSiteContent();

            this.DeletePreviousVersions(siteContent);
        }

        /// <summary>
        /// Deletes all prior to the version passed
        /// </summary>
        /// <param name="versionsToKeep">The versions to keep</param>
        public void DeletePreviousVersions(int versionsToKeep)
        {
            var siteContent = this.GetAllSiteContent();

            foreach (var c in siteContent)
            {
                var versions = this.contentService.GetVersions(c.Id);

                if (versions.Count() > versionsToKeep)
                {
                    var content = versions.Take(versionsToKeep + 2).LastOrDefault();

                    ArgumentNullException.ThrowIfNull(content);

                    this.DeletePreviousVersions(c, content.VersionId);
                }
            }
        }

        /// <summary>
        /// Deletes all but one of the previous versions of the passed in content collection
        /// </summary>
        /// <param name="content">The content collection to prune</param>
        public void DeletePreviousVersions(IEnumerable<IContent> content)
        {
            ArgumentNullException.ThrowIfNull(content);

            foreach (var c in content)
            {
                this.DeletePreviousVersions(c);
            }
        }

        /// <summary>
        /// Deletes all previous versions of content based on it's content type Id (eg. Doc type Id)
        /// </summary>
        /// <param name="contentTypeId">The Id of the doc type</param>
        public void DeletePreviousVersionsOfType(int contentTypeId)
        {
            this.DeletePreviousVersions(this.contentService.GetPagedOfType(contentTypeId, 0, int.MaxValue, out _, filter: null!).ToList());
        }

        /// <summary>
        /// Deletes all previous versions of content based on it's content type alias
        /// </summary>
        /// <param name="contentTypeService">The content type service</param>
        /// <param name="alias">The doc type alias</param>
        public void DeletePreviousVersionsOfType(IContentTypeService contentTypeService, string alias)
        {
            ArgumentNullException.ThrowIfNull(contentTypeService);

            var contentType = contentTypeService.Get(alias);

            if (contentType != null)
            {
                this.DeletePreviousVersions(this.contentService.GetPagedOfType(contentType.Id, 0, int.MaxValue, out _, filter: null!).ToList());
            }
        }

        /// <summary>
        /// Deletes all but one of the previous versions of this content
        /// </summary>
        /// <param name="content">The content item to prune</param>
        /// <param name="content">The version to retain</param>
        public void DeletePreviousVersions(IContent content, int versionId = 0)
        {
            ArgumentNullException.ThrowIfNull(content);

            this.contentService.DeleteVersion(content.Id, versionId > 0 ? versionId : content.PublishedVersionId, true);
        }
    }
}
