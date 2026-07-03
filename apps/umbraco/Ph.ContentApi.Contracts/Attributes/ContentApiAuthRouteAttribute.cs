using Umbraco.Cms.Web.Common.Routing;

namespace Ph.Modules.ContentApi.Attributes
{
    /// <summary>
    /// Route attribute for auth-related endpoints that render views.
    /// Routes to /umbraco/hd/auth/{template}
    /// </summary>
    public class ContentApiAuthRouteAttribute : BackOfficeRouteAttribute
    {
        public ContentApiAuthRouteAttribute(string template = "")
            : base($"hd/auth/{template.TrimStart('/')}")
        {
        }
    }
}
