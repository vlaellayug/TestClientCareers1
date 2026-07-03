using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.Controllers;

namespace Ph.Modules.BaseControllers
{
    /// <summary>
    /// Inherit from this to neaten up using async index methods
    /// </summary>
    public abstract class AsyncRenderController : RenderController
    {
        protected readonly ILogger<RenderController> logger;

        public AsyncRenderController(ILogger<RenderController> logger, ICompositeViewEngine compositeViewEngine, IUmbracoContextAccessor umbracoContextAccessor) : base(logger, compositeViewEngine, umbracoContextAccessor)
        {
            this.logger = logger;
        }

        /// <summary>
        /// Prevents the standard index running
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        [NonAction]
        public sealed override IActionResult Index() => throw new NotImplementedException();

        /// <summary>
        /// Handles rendering the home page
        /// </summary>
        [HttpGet]
        [ActionName("Index")]
        public abstract Task<IActionResult> IndexAsync(CancellationToken cancellationToken = default);
    }
}
