# HD Content Delivery API

A modular API that provides content delivery, navigation, translations, search, and JobBoard endpoints with serialization capabilities for Umbraco CMS.

## Project Boundaries

The Content API is split across two projects:

| Project | Purpose |
|---|---|
| `Ph.ContentApi.Contracts` | Shared API contracts, route attributes, base controller support, DTOs, and lightweight helpers consumed by multiple projects |
| `Ph.ContentApi` | API controllers, Swagger configuration, preview tooling, serialization pipeline, value processors, Examine components, and implementation services |

JobBoard feature contracts and provider-neutral models live in `Ph.JobsBoard`. Azure and GTS provider implementations live in `Ph.JobsBoard.Azure` and `Ph.JobsBoard.Gts`. `Ph.ContentApi` should depend on provider-neutral JobBoard abstractions, not on provider implementation projects.

## Architecture Overview

The API uses a **modular pipeline architecture** with specialized value processors and multiple API endpoints for different data types.

### Key Features

- **Cached Reflection**: Reflection operations are cached to reduce repeated lookups during serialization.
- **Modular Design**: Processor pipeline architecture allows addition of new value processors without modifying core logic.
- **Block Support**: BlockListModel serialization with reflection-based block type discovery from the shared block model assembly.
- **Preview Mode**: Header-based preview content access for viewing unpublished content.
- **Internationalization**: Culture-aware content delivery with Accept-Language header support and multi-locale navigation.
- **Circular Reference Protection**: Serialization of complex object graphs handles circular references to prevent infinite loops.
- **Swagger Schema Generation**: `[SwaggerSchema]` attribute marks classes for inclusion in OpenAPI/Swagger documentation.
- **Content Querying**: Query API with filtering by content type, name, dates, and sorting with pagination via Examine index.
- **Full-Text Search**: Search endpoint with query parsing, filtering, and result mapping.
- **Navigation API**: Navigation structure with locale support, header settings, and page not found configuration.
- **Translations API**: Dictionary items and language management with 30-minute caching.
- **Job Board Integration**: Lookup values for job search functionality including contract types, countries, and teams.
- **Sitemap Generation**: Hierarchical sitemap of published content with culture-aware URLs.

## API Endpoints

**Base URL:** `/umbraco/hd/api/v1/`

### Content API

#### Get Content by Path
```http
GET /umbraco/hd/api/v1/content/item/{*path}
```

**Parameters:**
- `path` - Content path (e.g., "blog/my-post", "about-us")

**Headers:**
- `Preview: true` - Get preview/unpublished content (optional)
- `Accept-Language: culture-code` - Specify culture (optional)

#### Query Content
```http
GET /umbraco/hd/api/v1/content?fetch={fetch}&filter={filter}&sort={sort}&skip={skip}&take={take}
```

**Parameters:**
- `fetch` - Specifies content to fetch:
  - `""` (empty) - Select all
  - `ancestors:id` - All ancestors of node by ID
  - `ancestors:path` - All ancestors of node by path
  - `children:id` - All children of node by ID
  - `children:path` - All children of node by path
  - `descendants:id` - All descendants of node by ID
  - `descendants:path` - All descendants of node by path
- `filter` - Array of filter conditions:
  - `contentType:alias` - Filter by content type
  - `name:nodeName` - Filter by name (contains)
  - `createDate<2024-01-01` - Filter by creation date (less than)
  - `updateDate>:2023-01-01` - Filter by update date (greater than or equal)
- `sort` - Array of sort conditions:
  - `createDate:asc|desc` - Sort by creation date
  - `level:asc|desc` - Sort by level
  - `name:asc|desc` - Sort by name
  - `sortOrder:asc|desc` - Sort by sort order
  - `updateDate:asc|desc` - Sort by update date
- `skip` - Number of items to skip (default: 0)
- `take` - Number of items to take (default: 10)

#### Get Content by IDs
```http
GET /umbraco/hd/api/v1/content/items?ids={ids}
```

**Parameters:**
- `ids` - Comma-separated list of content IDs (maximum 100)

**Example:**
```bash
curl "https://yoursite.com/umbraco/hd/api/v1/content/items?ids=1234,5678,9012"
```

### Search API

#### Search Content
```http
GET /umbraco/hd/api/v1/search/items?query={query}&filter={filter}&sort={sort}&page={page}&pageSize={pageSize}
```

**Parameters:**
- `query` - Full-text search query
- `filter` - Array of filter conditions (same as Content Query API)
- `sort` - Array of sort conditions (same as Content Query API)
- `page` - Page number (default: 1)
- `pageSize` - Items per page (default: 10, max: 100)

**Example:**
```bash
curl "https://yoursite.com/umbraco/hd/api/v1/search/items?query=career&filter=contentType:blogPost&pageSize=20"
```

### Navigation API

#### Get Navigation Structure
```http
GET /umbraco/hd/api/v1/navigation/items
```

Returns complete navigation structure by locale including:
- Top navigation items with children
- Language-specific content
- Header navigation settings
- Conversational navigation settings
- Page not found links
- MAST prompts

### Translations API

#### Get All Translations
```http
GET /umbraco/hd/api/v1/translations/items
```

Returns all dictionary items with translations across all languages.

### Job Board API

#### Search Jobs
```http
POST /umbraco/hd/api/v1/jobs/search
```

Search for jobs with filtering, pagination, and optional filter metadata with counts.

**Headers:**
- `Accept-Language: culture-code` - Specify culture (optional)

**Request Body:**
```json
{
  "keywords": "engineer",
  "team": ["Engineering", "Product"],
  "location": ["New York"],
  "contractType": ["Full-time"],
  "currentPage": 1,
  "pageSize": 20,
  "includeFilters": true
}
```

**Response:**
```json
{
  "totalCount": 150,
  "page": 1,
  "pageSize": 20,
  "totalPages": 8,
  "jobs": [
    {
      "id": "job123",
      "title": "Senior Software Engineer",
      "teams": ["Engineering"],
      "locations": ["New York, NY"],
      "displayDate": "2024-01-15",
      "fields": [
        { "field": "teams", "value": "Engineering", "icon": "briefcase", "format": "String" },
        { "field": "locations", "value": "New York, NY", "icon": "map-pin", "format": "String" }
      ]
    }
  ],
  "filters": { ... },
  "displayMetadata": { ... }
}
```

#### Get Job by ID
```http
GET /umbraco/hd/api/v1/jobs/{id}
```

Get full job details including description, salary, related teams, locations, and blog posts.

**Headers:**
- `Accept-Language: culture-code` - Specify culture (optional)

**Response:**
Returns complete job details including:
- `relatedTeams` - Related team pages
- `relatedLocations` - Related location pages
- `relatedCountries` - Related country pages
- `contentBlocks` - Content blocks including blog posts (when configured with `autoRelate: true`)

**Note:** This endpoint replaces the deprecated `/relatedcontent` endpoint. Related blog posts are included via the `BlogPostsBlock` content block when configured with `autoRelate: true`.

#### Get Recommended Jobs
```http
POST /umbraco/hd/api/v1/jobs/recommended
```

Get personalized job recommendations based on viewed jobs.

**Headers:**
- `Accept-Language: culture-code` - Specify culture (optional)

**Request Body:**
```json
{
  "viewedJobs": [
    { "jobId": "job123", "viewCount": 5 },
    { "jobId": "job456", "viewCount": 2 }
  ],
  "maxJobs": 5
}
```

#### Get Job Filters
```http
GET /umbraco/hd/api/v1/jobs/filters
```

Get available filter values including locations, departments, teams, and hierarchical mappings with counts.

**Headers:**
- `Accept-Language: culture-code` - Specify culture (optional)

**Query Parameters:**
- `useCache` - Whether to use cached results (default: true)

#### Get Contract Types
```http
GET /umbraco/hd/api/v1/joblookups/contracttypes
```

#### Get Countries
```http
GET /umbraco/hd/api/v1/joblookups/countries
```

#### Get Teams
```http
GET /umbraco/hd/api/v1/joblookups/teams
```

#### Get All Lookup Values
```http
GET /umbraco/hd/api/v1/joblookups/all
```

#### ~~Get Job Related Content~~ (OBSOLETE)
```http
GET /umbraco/hd/api/v1/relatedcontent?id={jobId}
```

**This endpoint is obsolete.** Use `GET /umbraco/hd/api/v1/jobs/{id}` instead, which returns:
- Related teams via `relatedTeams` property
- Related locations via `relatedLocations` and `relatedCountries` properties
- Related blog posts via `BlogPostsBlock` in content blocks (when configured with `autoRelate: true`)

**Examples:**
```bash
# Get published content
curl "https://yoursite.com/umbraco/hd/api/v1/content/item/blog/my-post"

# Get preview content
curl -H "Preview: true" \
  "https://yoursite.com/umbraco/hd/api/v1/content/item/blog/my-post"

# Query content with filtering and sorting
curl "https://yoursite.com/umbraco/hd/api/v1/content?fetch=children:1234&filter=contentType:blogPost&sort=createDate:desc&take=5"

# Get navigation structure
curl "https://yoursite.com/umbraco/hd/api/v1/navigation/items"

# Get all translations
curl "https://yoursite.com/umbraco/hd/api/v1/translations/items"
```

## Response Formats

### Content API Response
```json
{
  "contentType": "blogPost",
  "name": "My Blog Post",
  "createDate": "2024-01-15T10:30:00Z",
  "updateDate": "2024-01-20T14:45:00Z",
  "route": "/blog/my-post",
  "id": 1234,
  "properties": {
    "heading": "My Amazing Blog Post",
    "content": "...",
    "contentBlocks": {
      "items": [
        {
          "content": {
            "contentType": "blockFeatures",
            "id": "12345678-1234-1234-1234-123456789012",
            "properties": {
              "heading": "Key Features",
              "features": [
                {
                  "contentType": "itemFeatureBlock",
                  "properties": {
                    "title": "Performance",
                    "description": "Lightning fast"
                  }
                }
              ]
            }
          }
        }
      ]
    }
  }
}
```

### Query Content Response
```json
{
  "total": 25,
  "items": [
    {
      "contentType": "blogPost",
      "name": "Latest Post",
      "route": "/blog/latest-post",
      "id": 1234,
      "properties": { "...": "..." }
    }
  ]
}
```

### Navigation API Response
```json
{
  "locales": {
    "en-us": {
      "isDefault": true,
      "label": "English (United States)",
      "isoCode": "en-US",
      "defaultPath": "/",
      "talentCommunityLink": {
        "path": "/talent-community",
        "title": "Join Our Community",
        "target": "_blank"
      },
      "navigation": [
        {
          "id": "1001",
          "title": "About Us",
          "path": "/about",
          "children": [
            {
              "id": "1002",
              "title": "Our Mission",
              "path": "/about/mission"
            }
          ]
        }
      ],
      "headerImage": { "...": "MediaWithCrops object" },
      "headerNavText": "Welcome to Happydance Careers",
      "conversationalNavigationSettings": {
        "pageNotFoundLinks": {
          "homePageLink": { "id": "1", "path": "/", "title": "Home" },
          "sitemapLink": { "id": "2", "path": "/sitemap", "title": "Sitemap" },
          "jobBoardLink": { "id": "3", "path": "/jobs", "title": "Search Jobs" },
          "siteSearchLink": { "id": "4", "path": "/search", "title": "Site Search" }
        },
        "mastPrompts": [
          {
            "heading": "Explore Opportunities",
            "image": { "...": "MediaWithCrops object" },
            "text": "Discover your next career move"
          }
        ]
      }
    }
  }
}
```

### Translations API Response
```json
{
  "languages": ["en-US", "fr-FR", "es-ES"],
  "dictionaries": [
    {
      "name": "welcome.message",
      "translations": {
        "en-US": "Welcome to Happydance",
        "fr-FR": "Bienvenue chez Happydance",
        "es-ES": "Bienvenido a Happydance"
      }
    }
  ]
}
```

### Search API Response
```json
{
  "totalResults": 42,
  "hasResults": true,
  "results": [
    {
      "contentType": "blogPost",
      "name": "Career Tips for 2024",
      "route": "/blog/career-tips",
      "id": 1234,
      "properties": { "...": "..." }
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalPages": 5
}
```

### Job Board API Responses
```json
// GET /joblookups/contracttypes
["Full-time", "Part-time", "Contract", "Internship"]

// GET /joblookups/countries
["United States", "United Kingdom", "Canada"]

// GET /joblookups/teams
["Engineering", "Operations", "Finance", "HR"]

// GET /joblookups/all
{
  "teams": ["Engineering", "Operations"],
  "subTeams": ["Account Management", "Accounting"],
  "locations": ["New York", "London"],
  "regions": ["North America", "Europe"],
  "countries": ["United States", "United Kingdom"],
  "contractTypes": ["Full-time", "Part-time"],
  "workPatterns": ["Hybrid", "Remote", "On-Site"],
  "companies": ["Company A", "Company B"],
  "experienceLevels": ["Entry", "Mid", "Senior"],
  "employmentTypes": ["Permanent", "Temporary"],
  "countryToRegionMapping": {
    "United States": ["North America"]
  },
  "countryToCityMapping": {
    "United States": ["New York", "Los Angeles"]
  },
  "regionToCityMapping": {
    "North America": ["New York", "Los Angeles"]
  },
  "teamToSubTeamMappings": {
    "Engineering": ["Frontend", "Backend"]
  },
  "orderByValues": {
    "relevance": 1,
    "date": 2
  }
}
```

### Sitemap API

#### Get Sitemap
```http
GET /umbraco/hd/api/v1/sitemap/items
```

Returns a hierarchical sitemap of all published content with culture-aware URLs.

**Response:**
```json
{
  "items": [
    {
      "id": 1001,
      "name": "Home",
      "path": "/",
      "contentType": "home",
      "children": [
        {
          "id": 1002,
          "name": "About Us",
          "path": "/about",
          "contentType": "contentPage",
          "children": []
        }
      ]
    }
  ]
}
```

## Technical Architecture

### Core Components

#### **Value Processing Pipeline**
The system uses a registration-order processor pipeline. Processors are registered in `ServiceRegistration.cs` and checked in order until one can handle the value:

1. **BlockListValueProcessor** - Handles Umbraco `BlockListModel` objects, serializing each block through the block serialization service into `ApiBlockListModel`
2. **RichTextValueProcessor** - Handles `RichTextValue` objects, returning them unchanged (already processed by `RichTextValueConverter`)
3. **TypedElementProcessor** - Handles `IPublishedElement` instances (both single and collections)
4. **MediaValueProcessor** - Processes `MediaWithCrops` objects into structured `MediaItem` representations with crop information
5. **TypedContentProcessor** - Serializes typed `IPublishedContent` models by processing their public properties
6. **LinkValueProcessor** - Converts Umbraco `Link` objects to structured `LinkItem` representations
7. **ProjectTypeProcessor** - Processes classes from `Ph.*` project assemblies (based on assembly membership, not attribute) by serializing their public properties with camelCase conversion
8. **DefaultValueProcessor** - Fallback processor with enum-to-string conversion and type filtering

#### **Block Processing**
Uses reflection-based auto-discovery for block types:
- **BlockFactory** scans the assembly containing `BlockBase` for classes extending `BlockBase` with `[PublishedModel]` attributes
- Automatically creates typed block instances with dependency injection support
- Block creators are cached in a thread-safe concurrent dictionary for performance
- Supports async population via `IPopulatableContent` interface for blocks requiring additional data

#### **Caching and Processing**
- **Reflection Caching** - `PropertyInfoCache` stores reflection results in a thread-safe cache
- **Ordered Processing** - Processors checked in registration order, first match handles the value
- **Modular Services** - Separate services for blocks, elements, and properties

### Supported Content Types

The API processes all content types without restrictions, providing universal content serialization for:
- Blog posts with rich content blocks
- Content pages with complex layouts
- Media items with crops and metadata
- Any custom content types
- Nested block structures

## Configuration & Extensibility

### Service Registration
The system uses a clean extension method for DI registration:

```csharp
// In ContentApiComposer.cs
builder.Services.AddContentJsonSerialization();
```

### Custom Model Processing

**Automatic Processing**: Any class from a `Ph.*` project assembly will be automatically processed by the `ProjectTypeProcessor`. This serializes all public properties with camelCase conversion.

```csharp
// This class will be automatically processed if it is in a Ph.* project assembly.
public class RichTextValue
{
    public string Markup { get; set; } = string.Empty;
    public IEnumerable<ApiBlockItem> Blocks { get; set; } = [];
}
```

Add the `[SwaggerSchema]` attribute to include the class in Swagger documentation:

```csharp
[SwaggerSchema]
public class RichTextValue
{
    public string Markup { get; set; } = string.Empty;
    public IEnumerable<ApiBlockItem> Blocks { get; set; } = [];
}
```

### Adding Custom Value Processors (Advanced)
For specialized processing beyond automatic handling, create new processors by implementing `IValueProcessor`. It is recommended to extend `BaseValueProcessor` which provides collection handling:

```csharp
public class SpecializedProcessor : BaseValueProcessor
{
    protected override bool CanHandleSingleValue(object value, Type valueType)
    {
        return typeof(MySpecialType).IsAssignableFrom(valueType);
    }

    protected override Task<object?> ProcessSingleValueAsync(
        object value,
        IValueProcessorContext context,
        PropertyInfo? propertyInfo)
    {
        // Custom processing logic
        return Task.FromResult<object?>(processedValue);
    }
}

// Register in ServiceRegistration.cs (order matters - earlier = higher priority)
services.AddSingleton<IValueProcessor, SpecializedProcessor>();
```

### Adding New Block Types
Block types are automatically discovered via reflection. To add a new block type:

1. Create a class extending `BlockBase` in the shared block model assembly
2. Add the `[PublishedModel]` attribute with the content type alias
3. The `BlockFactory` will automatically discover and register it

```csharp
[PublishedModel("myCustomBlock")]
public class MyCustomBlock : BlockBase
{
    public MyCustomBlock(BlockListItemExtended block, IServiceProvider? serviceProvider = null)
        : base(block, serviceProvider)
    {
    }

    public string Title => GetValue<string>("title") ?? string.Empty;
}
```

For blocks that need async data loading, implement `IPopulatableContent`:

```csharp
[PublishedModel("dataBlock")]
public class DataBlock : BlockBase, IPopulatableContent
{
    public DataBlock(BlockListItemExtended block, IServiceProvider? serviceProvider = null)
        : base(block, serviceProvider) { }

    public List<ExternalData> Items { get; private set; } = [];

    public async Task PopulateAsync(IServiceProvider serviceProvider)
    {
        var dataService = serviceProvider.GetRequiredService<IDataService>();
        Items = await dataService.GetItemsAsync();
    }
}
```

## Caching

The API caches reflection operations:
- **PropertyInfoCache** - Stores reflection results to avoid repeated lookups
- **Thread-Safe** - Cache supports concurrent access
- **Ordered Processing** - Processors checked in registration order

## Error Handling

The API provides structured error responses:

```json
{
  "error": {
    "code": "CONTENT_NOT_FOUND",
    "message": "Content not found at path: invalid-path"
  }
}
```

Common error codes:
- `CONTENT_NOT_FOUND` - Content doesn't exist at specified path
- `INTERNAL_ERROR` - Server-side processing error

## Development & Debugging

### File Structure
```
Ph.ContentApi.Contracts/
├── ApiConstants.cs                            # API versioning and route groups
├── IPopulatableContent.cs                     # Content population interface
├── Attributes/
│   ├── ApiAccessAttribute.cs                  # API access validation
│   ├── SwaggerSchemaAttribute.cs              # Marks top-level API response classes for Swagger docs
│   └── VersionedContentApiRouteAttribute.cs   # Versioned routing
├── Controllers/
│   └── ApiControllerBase.cs                   # Base controller
├── Extensions/                                # Shared content/API helper extensions
├── Models/                                    # Shared API DTOs and serialization models
└── Services/                                  # Shared API service contracts and lightweight services
Ph.ContentApi/
├── ContentApiComposer.cs                      # DI composition entry point
├── Caching/
│   └── PropertyInfoCache.cs                   # Thread-safe reflection caching
├── Configuration/
│   ├── ContentApiParameterFilter.cs           # Swagger parameter documentation
│   ├── ContentApiSwaggerConfiguration.cs      # Swagger setup
│   ├── SerializationOptions.cs                # JSON serializer options
│   └── ServiceRegistration.cs                 # DI registration extension
├── Controllers/
│   ├── ContentApiControllerBase.cs            # Content-specific base
│   ├── Apply/
│   │   └── ApplyPageApiController.cs          # Apply page endpoint
│   ├── Blog/
│   │   └── BlogRssFeedApiController.cs        # Blog RSS feed
│   ├── Content/
│   │   ├── ByIdsContentApiController.cs       # GET /content/items (by IDs)
│   │   ├── ByRouteContentApiController.cs     # GET /content/item/{path}
│   │   └── QueryContentApiController.cs       # GET /content (query)
│   ├── JobBoard/
│   │   ├── JobLookupsApiController.cs         # Job lookup values
│   │   ├── JobRelatedContentApiController.cs  # Job-related content (OBSOLETE - use GET /jobs/{id} instead)
│   │   ├── JobSearchApiController.cs          # Job search, filters, and job details
│   │   └── JobXmlFeedApiController.cs         # Job XML feed
│   ├── JobCount/
│   │   └── JobCountApiController.cs           # Job count endpoint
│   ├── Navigation/
│   │   └── NavigationApiController.cs         # Navigation structure
│   ├── Search/
│   │   └── SearchApiController.cs             # Full-text search
│   ├── Sitemap/
│   │   └── SitemapApiController.cs            # Sitemap generation
│   └── Translations/
│       └── TranslationsApiController.cs       # Dictionary translations
├── Examine/
│   └── ContentRelationshipIndexComponent.cs   # Search indexing component
├── Filters/
│   └── BlockTypesDocumentFilter.cs            # Swagger block schema generation
├── Processing/
│   ├── BaseValueProcessor.cs                  # Base processor class
│   ├── IValueProcessor.cs                     # Processor interface
│   ├── PropertySerializationPipeline.cs       # Main processor chain
│   ├── Diagnostics/                           # Development diagnostics
│   │   ├── ProcessorDebugController.cs        # Debug endpoint (dev only)
│   │   ├── ProcessorUsageReport.cs            # Usage reporting
│   │   └── ProcessorUsageTracker.cs           # Usage tracking
│   └── Processors/
│       ├── ProjectTypeProcessor.cs            # Processes classes from Ph.* project assemblies
│       ├── BlockListValueProcessor.cs         # BlockListModel processing
│       ├── DefaultValueProcessor.cs           # Fallback processor
│       ├── LinkValueProcessor.cs              # Link processing
│       ├── MediaValueProcessor.cs             # MediaWithCrops processing
│       ├── RichTextValueProcessor.cs          # Rich text processing
│       ├── TypedContentProcessor.cs           # IPublishedContent processing
│       └── TypedElementProcessor.cs           # IPublishedElement processing
└── Services/
    ├── BlockFactory.cs                        # Reflection-based block creation
    ├── BlockSerializationService.cs           # Block item serialization
    ├── ContentJsonSerializationService.cs     # Main serialization service
    ├── IBlockFactory.cs                       # Block factory interface
    ├── IBlockSerializationService.cs          # Block service interface
    ├── IPropertySerializationService.cs       # Property service interface
    ├── PropertySerializationService.cs        # Property reflection/serialization
    ├── RichTextValueConverter.cs              # Rich text conversion
    └── Search/
        ├── ISearchFilterParser.cs             # Filter parser interface
        ├── ISearchQueryBuilder.cs             # Query builder interface
        ├── ISearchResultMapper.cs             # Result mapper interface
        ├── SearchConstants.cs                 # Search constants
        ├── SearchFilterParser.cs              # Query filter parsing
        ├── SearchQueryBuilder.cs              # Examine query building
        └── SearchResultMapper.cs              # Result to ApiContent mapping
```

### Local Development

**Available Endpoints:**
- **Content API**: `/umbraco/hd/api/v1/content/item/{*path}`, `/umbraco/hd/api/v1/content`, `/umbraco/hd/api/v1/content/items`
- **Search API**: `/umbraco/hd/api/v1/search/items`
- **Navigation API**: `/umbraco/hd/api/v1/navigation/items`
- **Translations API**: `/umbraco/hd/api/v1/translations/items`
- **Sitemap API**: `/umbraco/hd/api/v1/sitemap/items`
- **Job Board API**: `/umbraco/hd/api/v1/joblookups/*`

**Development Tips:**
- Use `Preview: true` header for testing unpublished content
- Monitor response headers for `X-Preview-Mode` confirmation
- All APIs support versioning through the route structure
- Swagger documentation available at `/swagger`
- Processor diagnostics available at `/api/debug/processors` (Development environment only)

### Monitoring
- Cache usage can be monitored via `PropertyInfoCache`
- Processor usage patterns available via pipeline diagnostics

## Architecture Design

The API follows these architectural principles:
- **Modular Processor Pipeline** - Separation of concerns with specialized value processors
- **Universal Content Support** - Handles all Umbraco content types without restrictions
- **Cached Operations** - Reflection results are cached to reduce repeated lookups
- **Extensible Design** - New processors and block types can be added

## Circular Reference Protection

The system handles circular references:

- **IPublishedContent Handling** - All `IPublishedContent` objects are processed through the serialization pipeline
- **Nesting** - Referenced content gets basic info only (id, name, contentType, route)
- **Collection Handling** - IPublishedContent collections return simple reference objects instead of full nested content

## API Integration & Usage

The HD Content Delivery API is designed for:

### Frontend Applications
- **React/Vue/Angular SPAs** - Complete headless CMS integration
- **Mobile Apps** - Cross-platform content delivery
- **Static Site Generators** - Build-time content fetching

### Use Cases
- **Content Management** - Fetch any page or content item by path
- **Content Discovery** - Advanced querying with filters and sorting  
- **Site Navigation** - Complete navigation structure with locale support
- **Internationalization** - Multi-language content and dictionary translations
- **Job Board Integration** - Dynamic lookup values for job search filters
- **Preview Systems** - Draft content access for editorial workflows

### Characteristics
- **Cached Operations** - Reflection results are cached
- **Paginated Results** - Configurable page sizes for datasets
- **Circular Reference Handling** - Handles complex content relationships

## Developer Guidelines

### Custom Model Processing

**Automatic Processing**: Classes from `Ph.*` project assemblies are automatically processed by the `ProjectTypeProcessor`. This serializes their public properties with camelCase conversion and handles nested objects through the pipeline. The processor checks assembly membership, not attributes.

**The `[SwaggerSchema]` Attribute**: This attribute is used exclusively by `BlockTypesDocumentFilter` for Swagger/OpenAPI schema generation. It does not affect runtime serialization. The attribute marks **top-level entry points** for Swagger documentation.

**Automatic nested type discovery**: When a `[SwaggerSchema]` class has properties that are "project types" from `Ph.*` assemblies, those nested types are automatically added to Swagger documentation. This works for direct property types and collection element types (e.g., `List<T>`, `IEnumerable<T>`).

**Limitation**: Dictionary value types are NOT auto-discovered. If you have `Dictionary<string, MyType>`, you must add `[SwaggerSchema]` to `MyType`.

```csharp
// Top-level API response needs [SwaggerSchema]:
[SwaggerSchema]
public class NavigationApiResponse
{
    public Dictionary<string, Locale> Locales { get; set; } = new();
}

// Dictionary value types need [SwaggerSchema] (NOT auto-discovered):
[SwaggerSchema]
public class Locale
{
    public string Label { get; set; } = string.Empty;
    public IEnumerable<NavigationItem> Navigation { get; set; } = [];
}

// Collection element types ARE auto-discovered - no attribute needed:
public class NavigationItem
{
    public string Title { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
}
```

**When to use `[SwaggerSchema]`:**
- Top-level API response models (e.g., `NavigationApiResponse`, `SitemapPageItem`)
- Dictionary value types (e.g., `Locale` in `Dictionary<string, Locale>`)
- Standalone data transfer objects not used as properties of auto-discovered types

**When NOT to use `[SwaggerSchema]`:**
- Block types (inherit from BlockBase) - automatically discovered
- Element types (inherit from ElementBase) - automatically discovered
- Widget types (inherit from WidgetBase) - automatically discovered
- Page types (inherit from PublishedContentModel) - automatically discovered
- Collection element types (e.g., items in `List<T>`) - automatically discovered
- Direct property types of documented classes - automatically discovered
- Internal/private classes not exposed in APIs

**Assembly scope:** Content-model auto-discovery (Block/Element/Widget/Page types)
and `[SwaggerSchema]` scanning both run across all loaded `Ph.*` project assemblies,
so content models defined in feature projects (e.g. `Ph.JobsBoard`, `Ph.Alumni`) are
documented without needing `[SwaggerSchema]`.

**Name collisions:** Schemas are keyed by the simple type name. If two project types
share a simple name, the first registered wins (which one is load-order dependent).
For top-level discovered types this is logged (`Swagger schema name collision: ...`);
collisions among types that appear only as nested `$ref` properties are not detected
and resolve silently to the first. Rename or qualify a type to avoid it.

### Image Crop Property Handling

**Use `[Crop]` attributes on `MediaWithCrops` properties to control which crop sizes are returned and tag each with a target device and layout.**

Stack multiple attributes to request several sizes — each attribute produces its own entry in the response, so the same size can be tagged for different devices or layouts. When no attributes are present, every configured crop is returned tagged as `Device: "All"` / `Layout: "None"`.

```csharp
// ❌ No attributes — all configured crops returned, untagged:
public MediaWithCrops? Image => this.Value<MediaWithCrops>("image");

// ✅ Scoped per device / layout:
[Crop(CropSize.Summary_592x395, CropDevice.Desktop, CropLayout.TwoColumn)]
[Crop(CropSize.Summary_384x256, CropDevice.Desktop, CropLayout.ThreeColumn)]
[Crop(CropSize.Summary_280x187, CropDevice.Desktop, CropLayout.FourColumn)]
[Crop(CropSize.Summary_344x229, CropDevice.Mobile)]
public MediaWithCrops? Image { get; private set; }
```

**`CropSize`** — enum of available alias/dimension combos declared in [`CropSize.cs`](Attributes/CropSize.cs). The name encodes the alias and dimensions as `{Alias}_{Width}x{Height}` (parsed at construction). Keep the enum in sync with the `ImageCrops:Crops` entries in `appsettings.json`.

**`CropDevice`** (`All` | `Desktop` | `Mobile`) — signals the target viewport so the frontend can pick the right size per breakpoint.

**`CropLayout`** (`None` | `TwoColumn` | `ThreeColumn` | `FourColumn`) — distinguishes Desktop crops that vary by the number of grid columns the card is rendered in (e.g., Feature / Summary / PageSummary cards). Mobile typically uses a single size regardless of layout.

**Emission rules** — implemented in [`MediaValueProcessor`](Processing/Processors/MediaValueProcessor.cs):
1. If any `[Crop]` attributes are present, the processor iterates the configured crops and emits **one `CropInfo` entry per matching attribute** (match = alias + width + height).
2. If no attributes are present, every configured crop is emitted once with `Device = "All"`, `Layout = "None"`.
3. Crops with no generated URL are skipped.

**Sample `MediaItem.crops` payload:**

```json
[
  { "cropAlias": "Summary", "width": 592, "height": 395, "device": "Desktop", "layout": "TwoColumn",   "url": "..." },
  { "cropAlias": "Summary", "width": 384, "height": 256, "device": "Desktop", "layout": "ThreeColumn", "url": "..." },
  { "cropAlias": "Summary", "width": 280, "height": 187, "device": "Desktop", "layout": "FourColumn",  "url": "..." },
  { "cropAlias": "Summary", "width": 344, "height": 229, "device": "Mobile",  "layout": "None",        "url": "..." }
]
```

The frontend picks a crop with a three-tier fallback: exact match (alias + device + layout) → device-only match → first entry for the alias (legacy-payload safety net).

### Rich Text Property Handling

**For all rich text properties, use your custom `RichTextValue` instead of `RichTextModel` or `IHtmlEncodedString`.**

```csharp
// ❌ Don't do this:
public IHtmlEncodedString? IntroText => this.Value<IHtmlEncodedString>("introText");
public RichTextModel? IntroText => this.GetRichText("introText");

// ✅ Do this instead:
public RichTextValue? IntroText => ConvertToRichTextValue(this.GetRichText("introText"));
```

**Why Custom Models?**
- **Full Control** - You define exactly what properties are exposed
- **Automatic Processing** - Classes from project assemblies are processed automatically
- **Swagger Integration** - `[SwaggerSchema]` attribute ensures classes appear in API documentation
- **Clean JSON Output** - camelCase properties and safe serialization  


## Recent Updates

### Version 1.2 Features (Latest)
- **Job Search API**: Complete job board API with search, filters, recommendations, and job details
- **Job Details with Related Content**: `GET /jobs/{id}` endpoint returns full job details including related teams, locations, and blog posts via content blocks
- **SetCurrentPublishedContent**: Added to `ContentApiControllerBase` for proper context setting, enabling auto-related content in blocks
- **BlogPostsBlock Auto-Relate**: Blog posts automatically populate based on job context when `autoRelate: true`
- **Job Related Content Obsolescence**: Deprecated `/relatedcontent` endpoint - use `/jobs/{id}` instead for all related content

### Version 1.1 Features
- **SwaggerSchema Attribute**: Marks classes for Swagger/OpenAPI schema generation
- **Swagger Integration**: `BlockTypesDocumentFilter` generates schemas for `[SwaggerSchema]` classes
- **Search API**: Full-text search endpoint with query parsing and result mapping
- **Sitemap API**: Sitemap generation with culture-aware URLs
- **Rich Text Processing**: `RichTextValueProcessor` for rich text with embedded blocks
- **Pipeline Processing**: Handling of collections and nested objects
- **CamelCase JSON Output**: Property name conversion for API responses
- **Reflection-Based Block Discovery**: Block type registration via assembly scanning
- **Swagger Cleanup**: Hide unwanted API definitions, show only HD Delivery API

### Version 1.0 Features
- **Content Query API**: Filtering, sorting, and pagination via Examine index
- **Navigation API**: Site navigation with locale support
- **Translations API**: Dictionary items across all languages with 30-minute caching
- **Job Board API**: Lookup values for job search functionality
- **Swagger Documentation**: API documentation with examples
- **Versioned Routing**: API versioning support
- **Response Models**: Response models for navigation and translations
- **Access Control**: API key support and member access integration
- **Custom Model Support**: Processor for custom API models

## Future Enhancements

Potential areas for expansion:
1. **GraphQL Support** - Add GraphQL endpoint for flexible queries
2. **Real-time Updates** - SignalR integration for live content updates
3. **Advanced Caching** - Response-level caching strategies with cache invalidation
4. **Custom Serialization Rules** - Content-type-specific output formatting
5. **Bulk Operations** - Multi-item operations for improved performance
6. **Webhook Integration** - Content change notifications

---

## Tests

Tests go in `Ph.ContentApi.Tests`.
