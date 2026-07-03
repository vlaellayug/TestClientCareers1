using Microsoft.Extensions.DependencyInjection;
using Ph.ContentApi.Contracts.Services;
using Ph.ContentApi.Processing;
using Ph.ContentApi.Processing.Diagnostics;
using Ph.ContentApi.Processing.Processors;
using Ph.ContentApi.Services;
using Ph.ContentApi.Services.Search;

namespace Ph.ContentApi.Configuration
{
    public static class ServiceRegistration
    {
        public static IServiceCollection AddContentJsonSerialization(this IServiceCollection services)
        {
            // Register value processors in priority order (lower numbers = higher priority)
            services.AddSingleton<IValueProcessor, BlockListValueProcessor>();           // Priority 1 - blocks first
            services.AddSingleton<IValueProcessor, RichTextValueProcessor>();            // Priority 2 - rich text values with blocks
            services.AddSingleton<IValueProcessor, TypedElementProcessor>();             // Priority 3 - Ph.Modules.Blocks elements (single & collections)
            services.AddSingleton<IValueProcessor, MediaValueProcessor>();               // Priority 3 - media objects
            services.AddSingleton<IValueProcessor, ContentPageProcessor>();              // Priority 4 - routable content (pages with templates)
            services.AddSingleton<IValueProcessor, ContentItemProcessor>();              // Priority 5 - non-routable content (widgets, settings)
            services.AddSingleton<IValueProcessor, EnhancedLinkValueProcessor>();          // Priority 6 - enhanced links (before plain links)
            services.AddSingleton<IValueProcessor, LinkValueProcessor>();                // Priority 6 - plain links (after button links)
            services.AddSingleton<IValueProcessor, AzureSearchValueProcessor>();         // Priority 7 - Azure Search types (pass-through for JsonConverter)
            services.AddSingleton<IValueProcessor, ProjectTypeProcessor>();              // Priority 8 - project assembly types
            services.AddSingleton<IValueProcessor, DefaultValueProcessor>();             // Priority 9 - primitives & fallback

            // Register diagnostics (development only tracking)
            services.AddSingleton<ProcessorUsageTracker>();

            // Register pipeline
            services.AddSingleton<PropertySerializationPipeline>();

            // Register core services
            services.AddSingleton<IBlockFactory, BlockFactory>();
            services.AddSingleton<IPropertySerializationService, PropertySerializationService>();
            services.AddSingleton<IBlockSerializationService, BlockSerializationService>();
            services.AddSingleton<IRichTextValueConverter, RichTextValueConverter>();

            // Register main serialization service
            services.AddSingleton<IContentJsonSerializationService, ContentJsonSerializationService>();

            services.AddSingleton<ISearchFilterParser, SearchFilterParser>();
            services.AddSingleton<ISearchQueryBuilder, SearchQueryBuilder>();
            services.AddSingleton<ISearchResultMapper, SearchResultMapper>();

            return services;
        }
    }
}