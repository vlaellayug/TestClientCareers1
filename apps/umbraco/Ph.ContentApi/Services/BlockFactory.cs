using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ph.ContentBlocks;
using Ph.Modules.Blocks;
using Ph.Modules.Blog;
using System.Collections.Concurrent;
using System.Reflection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

namespace Ph.ContentApi.Services
{
    /// <summary>
    /// Factory for creating typed block instances with reflection-based auto-discovery and proper dependency injection support.
    /// Uses PublishedModel attributes to automatically map content types to block classes.
    /// </summary>
    public class BlockFactory : IBlockFactory
    {
        private readonly IServiceProvider serviceProvider;
        private readonly ILogger<BlockFactory> logger;
        private static readonly ConcurrentDictionary<string, Func<BlockListItemExtended, IServiceProvider, ILogger?, object?>> blockCreators = new();
        private static readonly object initializationLock = new();
        private static bool isInitialized = false;

        public BlockFactory(IServiceProvider serviceProvider, ILogger<BlockFactory> logger, ITypeFinder typeFinder)
        {
            this.serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            ArgumentNullException.ThrowIfNull(typeFinder);

            // Initialize block creators on first use
            if (!isInitialized)
            {
                lock (initializationLock)
                {
                    if (!isInitialized)
                    {
                        InitializeBlockCreators(typeFinder);
                        isInitialized = true;
                    }
                }
            }
        }

        /// <summary>
        /// Initializes block creators using Umbraco's ITypeFinder to discover BlockBase subclasses
        /// across all scanned assemblies, then maps them by their PublishedModel attribute.
        /// </summary>
        private static void InitializeBlockCreators(ITypeFinder typeFinder)
        {
            var blockTypes = typeFinder.FindClassesOfType<BlockBase>();

            foreach (var blockType in blockTypes)
            {
                var publishedModelAttribute = blockType.GetCustomAttribute<Umbraco.Cms.Core.Models.PublishedContent.PublishedModelAttribute>();
                if (publishedModelAttribute?.ContentTypeAlias != null)
                {
                    var alias = publishedModelAttribute.ContentTypeAlias;

                    // Create factory function with automatic constructor selection
                    blockCreators[alias] = (block, serviceProvider, logger) => CreateBlockWithBestConstructor(blockType, block, serviceProvider, logger);
                }
            }
        }

        /// <summary>
        /// Creates a block instance using the best available constructor based on dependency availability.
        /// Automatically selects between basic constructor and dependency-injected constructors.
        /// </summary>
        private static object CreateBlockWithBestConstructor(Type blockType, BlockListItemExtended block, IServiceProvider serviceProvider, ILogger? logger = null)
        {
            // Get all constructors that take BlockListItemExtended as first parameter
            var constructors = blockType.GetConstructors()
                .Where(c =>
                {
                    var parameters = c.GetParameters();
                    return parameters.Length > 0 && parameters[0].ParameterType == typeof(BlockListItemExtended);
                })
                .OrderByDescending(c => c.GetParameters().Length) // Try most specific constructor first
                .ToList();

            foreach (var constructor in constructors)
            {
                try
                {
                    var parameters = constructor.GetParameters();
                    var args = new object[parameters.Length];
                    args[0] = block; // First parameter is always BlockListItemExtended

                    // Try to resolve remaining dependencies
                    bool canResolveAll = true;
                    for (int i = 1; i < parameters.Length; i++)
                    {
                        var dependency = serviceProvider.GetService(parameters[i].ParameterType);
                        if (dependency == null)
                        {
                            canResolveAll = false;
                            break;
                        }
                        args[i] = dependency;
                    }

                    if (canResolveAll)
                    {
                        return constructor.Invoke(args)
                            ?? throw new InvalidOperationException($"Failed to create instance of {blockType.Name}");
                    }
                }
                catch (Exception ex)
                {
                    // Log but continue to try next constructor
                    logger?.LogDebug(ex, "Constructor failed for {BlockType}. Attempting next constructor.", blockType.Name);
                    continue;
                }
            }

            throw new InvalidOperationException($"No suitable constructor found for {blockType.Name}");
        }

        /// <summary>
        /// Creates a typed block instance with appropriate dependencies injected.
        /// Now uses reflection-based auto-discovery instead of hardcoded dictionary.
        /// </summary>
        /// <param name="block">The block list item extended.</param>
        /// <returns>Typed block instance or null if not found.</returns>
        public object? CreateTypedBlock(BlockListItemExtended block)
        {
            if (block?.Content?.ContentType?.Alias == null)
                throw new ArgumentNullException(nameof(block));

            var contentTypeAlias = block.Content.ContentType.Alias;
            return blockCreators.TryGetValue(contentTypeAlias, out var creator)
                ? creator(block, this.serviceProvider, this.logger)
                : null;
        }

        /// <summary>
        /// Gets the registered block creators for debugging or testing purposes.
        /// </summary>
        public static IReadOnlyDictionary<string, Func<BlockListItemExtended, IServiceProvider, ILogger?, object?>> GetRegisteredCreators()
        {
            return blockCreators.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }
    }
}