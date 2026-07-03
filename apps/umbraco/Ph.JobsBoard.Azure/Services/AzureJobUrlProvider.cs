using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Helpers;
using Ph.JobsBoard.Content;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Used to generate URLs for jobs
    /// </summary>
    /// <remarks>
    /// This lets things like language switcher continue to work
    /// </remarks>
    public sealed class AzureJobUrlProvider : DefaultUrlProvider
    {
        private readonly IHttpContextAccessor httpContextAccessor;

        public AzureJobUrlProvider(IOptionsMonitor<RequestHandlerSettings> requestSettings, ILogger<DefaultUrlProvider> logger, ISiteDomainMapper siteDomainMapper, IUmbracoContextAccessor umbracoContextAccessor, UriUtility uriUtility, ILocalizationService localizationService, IHttpContextAccessor httpContextAccessor)
            : base(requestSettings, logger, siteDomainMapper, umbracoContextAccessor, uriUtility, localizationService)
        {
            this.httpContextAccessor = httpContextAccessor;
        }

        public override UrlInfo? GetUrl(IPublishedContent content, UrlMode mode, string? culture, Uri current)
        {
            //only apply this to product pages
            if (content is JobDetail job)
            {
                if (job.AzureJob != null)
                {
                    string url = job.AzureJob.Url(culture);

                    if (mode == UrlMode.Absolute && httpContextAccessor.HttpContext != null)
                    {
                        url = UriHelper.MakeAbsoluteUrl(url, httpContextAccessor.HttpContext);
                    }

                    return new UrlInfo(url, true, culture);
                }
            }

            //otherwise return the base GetUrl result:
            return base.GetUrl(content, mode, culture, current);
        }

        public sealed class RegisterCustomUrlProviderComposer : IComposer
        {
            public void Compose(IUmbracoBuilder builder)
            {
                builder.UrlProviders().Insert<AzureJobUrlProvider>();
            }
        }
    }
}
