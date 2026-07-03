using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Services;
using Ph.Modules.Events;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;

namespace Ph.ContentApi.Controllers.Events
{
    [ApiExplorerSettings(GroupName = "Events")]
    [ApiVersion("1.0")]
    [VersionedContentApiRoute("eventlookups")]
    public class EventsLookupsApiController : ContentApiControllerBase
    {
        private readonly IEventLookupsServiceResolver eventLookupsServiceResolver;


        public EventsLookupsApiController(IHttpContextAccessor httpContextAccessor, IEventLookupsServiceResolver eventLookupsServiceResolver, IContentJsonSerializationService contentJsonSerializationService, IDefaultLanguageService defaultLanguageService,
            IPublicAccessService publicAccessService, IPublishedUrlProvider publishedUrlProvider)
            : base(httpContextAccessor, contentJsonSerializationService, defaultLanguageService, publicAccessService, publishedUrlProvider)
        {
            this.eventLookupsServiceResolver = eventLookupsServiceResolver;
        }


        /// <summary>
        /// Returns a list of all events lookup values for the event listing page.
        /// </summary>
        /// <param name="acceptLanguage">The language/culture for the response.</param>
        /// <param name="provider">
        /// Optional. The events provider to use. Valid values: "Umbraco", "Beamery".
        /// Only effective when <c>DevelopmentMode</c> is enabled in configuration.
        /// When not specified or when not in development mode, uses the configured default provider.
        /// </param>
        /// <returns>Event lookup values for filtering.</returns>
        [HttpGet("all")]
        [MapToApiVersion("1.0")]
        [ProducesResponseType(typeof(EventLookupsResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetAll(
            [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null,
            [FromQuery] string? provider = null)
        {
            var culture = DefaultLanguageService.SetCultureOrDefault(acceptLanguage);

            var service = this.eventLookupsServiceResolver.GetService(provider);
            var response = await service.GetEventLookupsAsync(culture);

            return Ok(response);
        }
    }
}