using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;

namespace Ph.Recognitions.Authentication
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class ApiKeyAuthorizationAttribute : Attribute, IAuthorizationFilter
    {
        private const string ApiKeyHeaderName = "X-Api-Key";
        private readonly UnauthorizedResult Unauthorized = new();

        private static Lazy<RecognitionsConfig?> GetRecognitionsConfig(HttpContext context)
        {
            return new Lazy<RecognitionsConfig?>(() =>
                    context.RequestServices.GetRequiredService<IConfiguration>()
                    .GetPhSection(RecognitionsConfig.ConfigSectionName)
                    .Get<RecognitionsConfig>()
                );
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            if (!IsApiKeyValid(context.HttpContext))
            {
                context.Result = Unauthorized;
            }
        }

        private static bool IsApiKeyValid(HttpContext context)
        {
            var apiKey = context.Request.Headers[ApiKeyHeaderName];

            if (string.IsNullOrEmpty(apiKey))
            {
                return false;
            }

            var config = GetRecognitionsConfig(context);

            if (config.Value == null)
            {
                return false;
            }

            return apiKey == config.Value.ApiKey;
        }
    }
}
