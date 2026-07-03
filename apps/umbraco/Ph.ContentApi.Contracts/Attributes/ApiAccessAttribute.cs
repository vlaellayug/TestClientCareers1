using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Ph.ContentApi.Contracts.Services;

namespace Ph.ContentApi.Contracts.Attributes
{
    /// <summary>
    /// Attribute to check if the user has access to the HD Content API.
    /// </summary>
    public class ApiAccessAttribute : TypeFilterAttribute
    {
        private class ApiAccessFilter : IActionFilter, IFilterMetadata
        {
            private readonly ApiAccessService apiAccessService;

            public ApiAccessFilter(ApiAccessService apiAccessService)
            {
                this.apiAccessService = apiAccessService;
            }

            public void OnActionExecuting(ActionExecutingContext context)
            {
                // Skip API key check when the endpoint is explicitly public.
                if (context.ActionDescriptor.EndpointMetadata.Any(m => m is IAllowAnonymous))
                {
                    return;
                }

                // Skip when authenticated via an OAuth bearer token (member auth).
                // We check for the OpenIddict-style "sub" claim specifically (rather than just
                // User.IsAuthenticated) so that ambient schemes like the back-office cookie —
                // which use ClaimTypes.NameIdentifier, not "sub" — don't bypass the API key.
                var user = context.HttpContext.User;
                if (user?.Identity?.IsAuthenticated == true
                    && user.HasClaim(c => c.Type == "sub"))
                {
                    return;
                }

                if (!this.apiAccessService.HasPublicAccess())
                {
                    context.Result = new UnauthorizedResult();
                }
            }

            public void OnActionExecuted(ActionExecutedContext context)
            {
            }
        }

        public ApiAccessAttribute()
            : base(typeof(ApiAccessFilter))
        {
        }
    }
}
