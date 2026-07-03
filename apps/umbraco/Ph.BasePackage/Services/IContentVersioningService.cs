using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Service for versioning and deleting old content
    /// </summary>
    public interface IContentVersioningService
    {
        void DeleteAllPreviousVersions();

        void DeletePreviousVersions(IContent content, int versionId);

        void DeletePreviousVersions(int versionsToKeep);

        void DeletePreviousVersions(IEnumerable<IContent> content);

        void DeletePreviousVersionsOfType(IContentTypeService contentTypeService, string alias);

        void DeletePreviousVersionsOfType(int contentTypeId);
    }
}