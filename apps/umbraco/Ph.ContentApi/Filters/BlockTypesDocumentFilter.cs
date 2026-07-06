using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Microsoft.Spatial;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Processing.Processors;
using Ph.ContentBlocks;
using Ph.Modules.Blocks;
using Ph.ContentBlocks.Widgets;
using Swashbuckle.AspNetCore.SwaggerGen;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.ContentApi.Filters
{
    /// <summary>
    /// Document filter that automatically discovers and generates OpenAPI schemas for content model types.
    /// This filter scans all loaded project (Ph.*) assemblies for classes inheriting from BlockBase,
    /// PublishedElementModel, WidgetBase, or PublishedContentModel, as well as classes marked with the
    /// [SwaggerSchema] attribute, and creates comprehensive Swagger documentation including property
    /// types, required fields, and default values.
    /// </summary>
    public class BlockTypesDocumentFilter : IDocumentFilter
    {
        private readonly ILogger<BlockTypesDocumentFilter> logger;

        /// <summary>
        /// Initializes a new instance of the BlockTypesDocumentFilter with dependency injection.
        /// </summary>
        /// <param name="logger">Logger instance for structured logging and error reporting</param>
        public BlockTypesDocumentFilter(ILogger<BlockTypesDocumentFilter> logger)
        {
            this.logger = logger;
        }

        /// <summary>
        /// Main entry point that applies the document filter to generate schemas for the OpenAPI document.
        /// Discovers and processes Block, Element, Widget, and Page types, as well as [SwaggerSchema]-marked
        /// classes, adding their schemas to the Swagger documentation with comprehensive type information.
        /// </summary>
        /// <param name="swaggerDoc">The OpenAPI document to modify</param>
        /// <param name="context">Context containing information about the API being documented</param>
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            try
            {
                // Scan all project (Ph.*) assemblies once so content models defined in feature
                // projects (e.g. Ph.JobsBoard) are documented, not just those in Ph.Modules.
                var projectTypes = GetProjectTypes().ToList();

                // Tracks which CLR type produced each top-level schema name so cross-assembly name
                // collisions (otherwise silently dropped, first-wins) are logged. This covers
                // top-level registrations only; nested $ref collisions resolved inside
                // GenerateSchemaForType (against context.SchemaRepository) are not detected here.
                var schemaTypesByName = new Dictionary<string, Type>(StringComparer.Ordinal);

                // First, add our model schemas that processors return
                AddModelSchemas(swaggerDoc, context, projectTypes, schemaTypesByName);

                // Find all Block types (inherit from BlockBase).
                // NOTE: the "Extended" exclusion is a name-based heuristic; a feature-project type
                // legitimately named *Extended* would be excluded. Prefer a marker if that ever bites.
                var blockTypes = projectTypes
                    .Where(t => t.IsSubclassOf(typeof(BlockBase)) &&
                               !t.Name.Contains("Extended"));

                // Find all Element types (inherit from PublishedElementModel)
                var elementTypes = projectTypes
                    .Where(t => t.IsSubclassOf(typeof(PublishedElementModel)));

                // Find all Widget types (inherit from WidgetBase)
                var widgetTypes = projectTypes
                    .Where(t => t.IsSubclassOf(typeof(WidgetBase)));

                // Find all Page types (inherit from PublishedContentModel)
                var pageTypes = projectTypes
                    .Where(t => t.IsSubclassOf(typeof(PublishedContentModel)));

                // Distinct() because base-class categories can overlap (e.g. a block is also an element),
                // which would otherwise process the same type twice and fire a false collision warning.
                var allTypes = blockTypes.Concat(elementTypes).Concat(widgetTypes).Concat(pageTypes).Distinct();

                // Generate schemas for element and block types
                foreach (var blockType in allTypes)
                {
                    try
                    {
                        var schema = GenerateSchemaForType(blockType, context);
                        AddSchema(swaggerDoc, blockType, schema, schemaTypesByName);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Failed to generate schema for {BlockTypeName}", blockType.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Critical error in BlockTypesDocumentFilter.Apply");
                throw;
            }
        }

        /// <summary>
        /// Discovers and adds schemas for model classes marked with the [SwaggerSchema] attribute.
        /// Inspects the supplied project (Ph.*) types and generates comprehensive OpenAPI schemas
        /// for any decorated with [SwaggerSchema], regardless of which feature project they live in.
        /// </summary>
        /// <param name="swaggerDoc">The OpenAPI document to add schemas to</param>
        /// <param name="context">Document filter context for schema generation</param>
        /// <param name="projectTypes">Pre-scanned concrete project types to inspect (shared to avoid a second reflection scan).</param>
        /// <param name="schemaTypesByName">Accumulator of schema name to producing type, used for collision detection.</param>
        private void AddModelSchemas(OpenApiDocument swaggerDoc, DocumentFilterContext context, IEnumerable<Type> projectTypes, Dictionary<string, Type> schemaTypesByName)
        {
            try
            {
                var autoProcessTypes = projectTypes
                    .Where(t => t.GetCustomAttribute<SwaggerSchemaAttribute>() != null);

                foreach (var modelType in autoProcessTypes)
                {
                    try
                    {
                        var schema = GenerateSchemaForType(modelType, context);
                        AddSchema(swaggerDoc, modelType, schema, schemaTypesByName);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Failed to generate schema for model {ModelTypeName}", modelType.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in AddModelSchemas");
                throw;
            }
        }

        /// <summary>
        /// Adds a generated schema to the document under the type's simple name, guarding against
        /// duplicate registrations. If a different CLR type already claimed the same schema name,
        /// the collision is logged (the first registration wins, matching prior behavior) so that
        /// otherwise-silent cross-assembly name clashes are visible. Detection covers top-level
        /// schema registrations only, not nested $ref types emitted by GenerateSchemaForType.
        /// </summary>
        /// <param name="swaggerDoc">The OpenAPI document to add the schema to.</param>
        /// <param name="type">The CLR type the schema was generated for.</param>
        /// <param name="schema">The generated schema, or null if generation produced nothing.</param>
        /// <param name="schemaTypesByName">Accumulator mapping schema name to the type that produced it.</param>
        private void AddSchema(OpenApiDocument swaggerDoc, Type type, OpenApiSchema? schema, Dictionary<string, Type> schemaTypesByName)
        {
            if (schema == null)
            {
                return;
            }

            var schemaName = type.Name;

            if (schemaTypesByName.TryGetValue(schemaName, out var existingType))
            {
                if (existingType != type)
                {
                    logger.LogWarning(
                        "Swagger schema name collision: '{SchemaName}' is produced by both {ExistingType} and {NewType}; only the first is documented. Rename one type or qualify the schema name.",
                        schemaName, existingType.FullName, type.FullName);
                }

                return;
            }

            // Already present from another part of the pipeline (e.g. an Umbraco/base type
            // emitted by Swashbuckle); leave it untouched but record ownership.
            if (!swaggerDoc.Components.Schemas.ContainsKey(schemaName))
            {
                swaggerDoc.Components.Schemas.Add(schemaName, schema);
            }

            schemaTypesByName[schemaName] = type;
        }

        /// <summary>
        /// Enumerates all concrete (non-abstract) class types across loaded project (Ph.*) assemblies,
        /// safely handling assemblies whose types fail to load. This is the shared type source for both
        /// the base-class content model scan and the [SwaggerSchema] attribute scan, so content models
        /// are discovered regardless of which feature project they live in.
        /// </summary>
        /// <returns>All concrete class types from Ph.* assemblies.</returns>
        private static IEnumerable<Type> GetProjectTypes()
        {
            // Filter by the "Ph." assembly-name prefix (the same project-assembly convention used by
            // ProjectTypeProcessor.IsProjectType) so we only reflect over project assemblies and avoid
            // GetTypes() on framework/Umbraco assemblies.
            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name?.StartsWith("Ph.", StringComparison.Ordinal) == true)
                .SelectMany(a =>
                {
                    try
                    {
                        return a.GetTypes();
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        return ex.Types.OfType<Type>();
                    }
                })
                .Where(t => t.IsClass && !t.IsAbstract);
        }

        /// <summary>
        /// Generates a comprehensive OpenAPI schema for a given .NET type.
        /// Creates object schemas with properties, required fields, and handles
        /// inheritance chains while respecting project-specific type boundaries.
        /// </summary>
        /// <param name="type">The .NET type to generate a schema for</param>
        /// <param name="context">Document filter context for additional schema information</param>
        /// <param name="processingTypes">Set of types currently being processed to prevent infinite recursion</param>
        /// <returns>An OpenAPI schema representing the type structure</returns>
        private OpenApiSchema GenerateObjectSchema(Type type, DocumentFilterContext context, HashSet<Type> processingTypes)
        {
            var schema = new OpenApiSchema
            {
                Type = "object",
                Properties = new Dictionary<string, OpenApiSchema>(),
                Required = new HashSet<string>()
            };

            // Get properties from this type and inherited project base classes
            var properties = GetAllValidProperties(type);

            foreach (var prop in properties)
            {
                try
                {
                    var propertySchema = GeneratePropertySchema(prop, context, processingTypes);
                    if (propertySchema != null)
                    {
                        var jsonPropertyName = prop.GetCustomAttribute<JsonPropertyNameAttribute>();
                        var propertyName = jsonPropertyName?.Name ?? prop.Name.ToCamelCase();
                        schema.Properties[propertyName] = propertySchema;

                        // Check if property is required
                        if (IsPropertyRequired(prop))
                        {
                            schema.Required.Add(propertyName);
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger.LogDebug(ex, "Skipping property {PropertyName} on type {TypeName}", prop.Name, type.Name);
                }
            }

            // Remove empty required collection to keep schema clean
            if (!schema.Required.Any())
            {
                schema.Required = null;
            }

            return schema;
        }

        /// <summary>
        /// Retrieves all valid properties from the type and its inheritance chain up to project base classes.
        /// Walks up the type hierarchy collecting properties while filtering out Umbraco system types,
        /// removes duplicates (keeping most derived versions), and validates properties for schema inclusion.
        /// </summary>
        /// <param name="type">The type to analyze for valid properties</param>
        /// <returns>Array of PropertyInfo objects representing valid schema properties</returns>
        private static PropertyInfo[] GetAllValidProperties(Type type)
        {
            var properties = new List<PropertyInfo>();
            var currentType = type;

            // Walk up the inheritance chain until we hit Umbraco base classes
            while (currentType != null && ProjectTypeProcessor.IsProjectType(currentType))
            {
                // Get properties declared directly on this type
                var declaredProperties = currentType.GetProperties(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance)
                    .Where(IsValidPropertyForSchema);

                properties.AddRange(declaredProperties);

                currentType = currentType.BaseType;
            }

            // Remove duplicates (in case of property overrides) - keep the most derived version
            return properties
                .GroupBy(p => p.Name)
                .Select(g => g.First()) // Take the first (most derived) property with each name
                .ToArray();
        }

        private static readonly Dictionary<Type, Func<OpenApiSchema>> BasicTypeSchemas = new()
        {
            [typeof(string)] = () => new OpenApiSchema { Type = "string" },
            [typeof(int)] = () => new OpenApiSchema { Type = "integer" },
            [typeof(long)] = () => new OpenApiSchema { Type = "integer" },
            [typeof(bool)] = () => new OpenApiSchema { Type = "boolean" },
            [typeof(decimal)] = () => new OpenApiSchema { Type = "number" },
            [typeof(double)] = () => new OpenApiSchema { Type = "number" },
            [typeof(float)] = () => new OpenApiSchema { Type = "number" },
            [typeof(DateTime)] = () => new OpenApiSchema { Type = "string", Format = "date-time" },
            [typeof(Guid)] = () => new OpenApiSchema { Type = "string", Format = "uuid" },
            [typeof(IHtmlEncodedString)] = () => new OpenApiSchema { Type = "string", Description = "HTML encoded string content" }
        };

        private static readonly Dictionary<Type, string> UmbracoTypeReferences = new()
        {
            [typeof(MediaWithCrops)] = nameof(MediaItem),
            [typeof(Link)] = nameof(LinkItem),
            [typeof(EnhancedLink)] = nameof(LinkItem),
            [typeof(BlockListModel)] = nameof(ApiBlockListModel),
            [typeof(IPublishedContent)] = nameof(ApiContentSummary),
            [typeof(IHtmlEncodedString)] = "string", // Handled by BasicTypeSchemas, but needs to be here for validation
            [typeof(GeographyPoint)] = nameof(GeoJsonPoint)
        };

        /// <summary>
        /// Generates an OpenAPI schema for a specific property, including type information,
        /// descriptions, and default values. Delegates to GenerateSchemaForType for complex type handling.
        /// </summary>
        /// <param name="property">The property to generate a schema for</param>
        /// <param name="context">Document filter context for schema generation</param>
        /// <param name="processingTypes">Set of types currently being processed to prevent infinite recursion</param>
        /// <returns>An OpenAPI schema for the property, or null if the property cannot be processed</returns>
        private OpenApiSchema? GeneratePropertySchema(PropertyInfo property, DocumentFilterContext context, HashSet<Type>? processingTypes = null)
        {
            processingTypes ??= new HashSet<Type>();
            var schema = GenerateSchemaForType(property.PropertyType, context, processingTypes);

            if (schema != null)
            {
                // Add default value if available
                var defaultValue = GetDefaultValue(property);
                if (defaultValue != null)
                {
                    schema.Default = ConvertToOpenApiAny(defaultValue);
                }
            }

            return schema;
        }

        /// <summary>
        /// Converts .NET primitive values to their corresponding OpenAPI representations for use in schemas.
        /// Supports common types like strings, numbers, booleans, dates, and GUIDs.
        /// Used primarily for setting default values in OpenAPI property schemas.
        /// </summary>
        /// <param name="value">The .NET value to convert</param>
        /// <returns>An IOpenApiAny representation of the value, or null if the type is not supported</returns>
        private static IOpenApiAny? ConvertToOpenApiAny(object value)
        {
            return value switch
            {
                string s => new OpenApiString(s),
                int i => new OpenApiInteger(i),
                long l => new OpenApiLong(l),
                float f => new OpenApiFloat(f),
                double d => new OpenApiDouble(d),
                bool b => new OpenApiBoolean(b),
                Guid g => new OpenApiString(g.ToString()),
                _ => null
            };
        }

        /// <summary>
        /// Core schema generation method that handles individual types with recursion protection.
        /// Supports primitive types, enums, collections, dictionaries, and complex objects.
        /// Includes special handling for Umbraco types and project-specific type references.
        /// </summary>
        /// <param name="type">The .NET type to generate a schema for</param>
        /// <param name="context">Document filter context for schema generation</param>
        /// <param name="processingTypes">Set of types currently being processed to prevent infinite recursion</param>
        /// <returns>An OpenAPI schema for the type, or null if the type cannot be processed</returns>
        private OpenApiSchema? GenerateSchemaForType(Type type, DocumentFilterContext context, HashSet<Type>? processingTypes = null)
        {
            processingTypes ??= new HashSet<Type>();

            // Prevent infinite recursion by checking if we're already processing this type
            if (processingTypes.Contains(type))
            {
                // Return a reference instead of recursing
                return new OpenApiSchema
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.Schema,
                        Id = type.Name
                    }
                };
            }

            var schema = new OpenApiSchema();

            // Handle nullable types
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                type = type.GetGenericArguments()[0];
                schema.Nullable = true;
            }

            // Handle basic types
            if (BasicTypeSchemas.TryGetValue(type, out var basicSchemaFactory))
            {
                var basicSchema = basicSchemaFactory();
                schema.Type = basicSchema.Type;
                schema.Format = basicSchema.Format;
                if (string.IsNullOrEmpty(schema.Description))
                    schema.Description = basicSchema.Description;
            }
            // Handle enums
            else if (type.IsEnum)
            {
                schema.Type = "string";
                schema.Enum = Enum.GetNames(type).Select(name => (IOpenApiAny)new OpenApiString(name)).ToList();
            }
            // Handle specific Umbraco types
            else if (UmbracoTypeReferences.TryGetValue(type, out var referenceId))
            {
                schema.Reference = new OpenApiReference
                {
                    Type = ReferenceType.Schema,
                    Id = referenceId
                };
            }
            // Handle collections
            else if (IsCollectionType(type, out var elementType) && elementType != null)
            {
                schema.Type = "array";
                processingTypes.Add(type);
                schema.Items = GenerateSchemaForType(elementType, context, processingTypes);
                processingTypes.Remove(type);
            }
            // Handle project types that should reference schemas
            else if (ProjectTypeProcessor.IsProjectType(type))
            {
                // Ensure the schema exists in the document
                var schemaName = type.Name;
                if (!context.SchemaRepository.Schemas.ContainsKey(schemaName))
                {
                    // Generate and add the schema for this type
                    processingTypes.Add(type);
                    var typeSchema = GenerateObjectSchema(type, context, processingTypes);
                    processingTypes.Remove(type);

                    context.SchemaRepository.AddDefinition(schemaName, typeSchema);
                }

                schema.Reference = new OpenApiReference
                {
                    Type = ReferenceType.Schema,
                    Id = schemaName
                };
            }
            else
            {
                // For other complex types, mark as object
                schema.Type = "object";
            }

            return schema;
        }

        private static readonly HashSet<Type> CollectionTypeDefinitions = new()
        {
            typeof(List<>),
            typeof(IList<>),
            typeof(ICollection<>),
            typeof(IEnumerable<>),
            typeof(HashSet<>),
            typeof(ISet<>),
            typeof(Collection<>),
            typeof(ObservableCollection<>),
            typeof(ReadOnlyCollection<>),
            typeof(IReadOnlyCollection<>),
            typeof(IReadOnlyList<>)
        };

        private static readonly HashSet<Type> DictionaryTypeDefinitions = new()
        {
            typeof(Dictionary<,>),
            typeof(IDictionary<,>),
            typeof(IReadOnlyDictionary<,>),
            typeof(SortedDictionary<,>),
            typeof(ConcurrentDictionary<,>)
        };

        /// <summary>
        /// Determines if a type represents a collection and extracts the element type.
        /// Supports arrays, generic collections (List, IEnumerable, etc.), and dictionaries.
        /// Dictionaries are treated as collections of KeyValuePair elements.
        /// </summary>
        /// <param name="type">The type to evaluate</param>
        /// <param name="elementType">The element type of the collection, or null if not a collection</param>
        /// <returns>True if the type is a collection type, false otherwise</returns>
        private static bool IsCollectionType(Type type, out Type? elementType)
        {
            elementType = null;

            // Handle arrays
            if (type.IsArray)
            {
                elementType = type.GetElementType();
                return true;
            }

            // Handle generic collections
            if (type.IsGenericType)
            {
                var genericDefinition = type.GetGenericTypeDefinition();

                // Handle dictionaries (treat as array of key-value pairs)
                if (DictionaryTypeDefinitions.Contains(genericDefinition))
                {
                    var keyType = type.GetGenericArguments()[0];
                    var valueType = type.GetGenericArguments()[1];

                    // Create a synthetic KeyValuePair type for the schema
                    elementType = typeof(KeyValuePair<,>).MakeGenericType(keyType, valueType);
                    return true;
                }

                // Handle regular collections
                if (CollectionTypeDefinitions.Contains(genericDefinition))
                {
                    elementType = type.GetGenericArguments()[0];
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Validates whether a property should be included in the generated OpenAPI schema.
        /// Filters out indexers, write-only properties, and complex Umbraco types while
        /// allowing specific processed Umbraco types like MediaWithCrops and Link.
        /// </summary>
        /// <param name="prop">The property to validate</param>
        /// <returns>True if the property should be included in the schema, false otherwise</returns>
        private static bool IsValidPropertyForSchema(PropertyInfo prop)
        {
            // Skip indexers
            if (prop.GetIndexParameters().Length > 0)
                return false;

            // Only include readable properties
            if (!prop.CanRead)
                return false;

            // Skip ignored properties
            if (prop.GetCustomAttribute<JsonIgnoreAttribute>() != null)
                return false;

            // Skip properties with complex Umbraco types (but allow specific processed types)
            if (prop.PropertyType.Namespace?.StartsWith("Umbraco") == true)
            {
                // Allow any Umbraco type that we have a reference mapping for
                return UmbracoTypeReferences.ContainsKey(prop.PropertyType);
            }

            return true;
        }

        /// <summary>
        /// Determines if a property should be marked as required in the OpenAPI schema.
        /// Checks for [Required] attribute.
        /// </summary>
        /// <param name="property">The property to evaluate for requirement status</param>
        /// <returns>True if the property should be marked as required, false otherwise</returns>
        private static bool IsPropertyRequired(PropertyInfo property)
            => property.GetCustomAttribute<RequiredAttribute>() != null;

        /// <summary>
        /// Extracts the default value for a property from [DefaultValue] attributes or type defaults.
        /// Used to populate the 'default' field in OpenAPI schemas to help API consumers
        /// understand what values properties will have if not explicitly set.
        /// </summary>
        /// <param name="property">The property to extract a default value from</param>
        /// <returns>The default value for the property, or null if no default can be determined</returns>
        private static object? GetDefaultValue(PropertyInfo property)
        {
            try
            {
                var defaultValueAttr = property.GetCustomAttribute<DefaultValueAttribute>();
                if (defaultValueAttr != null)
                    return defaultValueAttr.Value;

                // Try to get default from property initializer (limited support)
                var propertyType = property.PropertyType;
                if (propertyType.IsValueType)
                {
                    return Activator.CreateInstance(propertyType);
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

    }
}
