using Umbraco.Cms.Web.Common.Routing;

namespace Ph.ContentApi.Contracts.Attributes
{
    public class VersionedContentApiRouteAttribute : BackOfficeRouteAttribute
    {
        public VersionedContentApiRouteAttribute(string template)
             : base($"hd/api/v{{version:apiVersion}}/{template.TrimStart('/')}")
        {
        }
    }
}