using Microsoft.Extensions.DependencyInjection;
using Ph.ContentApi.BackOffice;
using Ph.ContentApi.Configuration;
using Ph.ContentApi.Contracts.Services;
using Ph.ContentApi.Examine;
using Ph.ContentApi.Services;
using Umbraco.Cms.Core.Composing;

namespace Ph.ContentApi
{
    /// <summary>
    /// Composer for registering the custom Content API services and transformers.
    /// </summary>
    public class ContentApiComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Register the refactored content serialization system
            builder.Services.AddContentJsonSerialization();

            // Register custom swagger configuration for delivery API
            builder.Services.AddHdContentApiSwagger();

            // The controllers will be automatically registered by ASP.NET Core
            // since they inherit from Controller or UmbracoApiController

            builder.Services.AddSingleton<ApiAccessService>();
            builder.Services.AddSingleton<INavigationService, NavigationService>();

            // Register Examine component for adding relationship fields (_parentId, _ancestorIds)
            builder.Components().Append<ContentRelationshipIndexComponent>();

            builder.ContentApps().Append<ContentApiPreviewContentAppFactory>();
        }
    }
}
