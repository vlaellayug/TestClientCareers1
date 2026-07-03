using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.Geocoding.HttpRest;
using Ph.Geocoding.Services;
using Umbraco.Cms.Core.Composing;

namespace Ph.Geocoding
{
    /// <summary>
    /// Registers the Google Geocoding services and REST client with the Umbraco dependency injection container
    /// </summary>
    public sealed class GoogleComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<GoogleApiConfig>(builder.Config.GetPhSection(GoogleApiConfig.ConfigSectionName));

            builder.Services.AddHttpClient<GoogleRestClient>().SetHandlerLifetime(TimeSpan.FromMinutes(5));

            builder.Services.AddScoped<GeocodingRestService>();

            builder.Services.AddScoped<IGeocodingService, GoogleGeocodingService>(); // can swap for FakeGeocodingService in dev/testing

            builder.Services.AddSingleton<IGeoCacheService, GeoJsonCacheService>();
        }
    }
}
