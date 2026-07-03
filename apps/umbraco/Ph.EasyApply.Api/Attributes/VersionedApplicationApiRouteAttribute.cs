using Microsoft.AspNetCore.Mvc;

namespace Ph.EasyApply.Api.Attributes
{
    /// <summary>
    /// Applies the versioned lowercase route convention for the application API.
    /// </summary>
    public sealed class VersionedApplicationApiRouteAttribute : RouteAttribute
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="VersionedApplicationApiRouteAttribute"/> class.
        /// </summary>
        /// <param name="template">The route template to append after the version segment.</param>
        public VersionedApplicationApiRouteAttribute(string template)
            : base($"{ApplicationApiConstants.Path.ApiRoot}/{ApplicationApiConstants.Path.VersionSegment}/{template.TrimStart('/')}")
        {
        }
    }
}
