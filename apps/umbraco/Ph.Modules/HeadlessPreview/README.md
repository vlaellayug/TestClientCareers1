# Ph.HeadlessPreview

A customized implementation of headless preview functionality for Umbraco CMS, based on the [Our.Umbraco.HeadlessPreview](https://github.com/jesperweber/Our.Umbraco.HeadlessPreview) package.

## Why This Was Moved From NuGet Package to In-Project Code

The original `Our.Umbraco.HeadlessPreview` NuGet package was replaced with this in-project implementation for the following reasons:

### 1. **Project-Specific Customization**
The original package's URL template configuration was not flexible enough for our requirements. By bringing the code in-house, we can:
- Customize the preview URL format to match our frontend routing
- Integrate with our existing `FrontendConfig` configuration system
- Add project-specific logic without forking the original repository

### 2. **Simplified Configuration**
The original package provided three configuration methods (UI dashboard, appsettings, and code-based). We simplified this to:
- Use only `appsettings.json` via the existing `FrontendConfig` class
- Remove the configuration dashboard UI (reduces complexity and maintenance)

### 3. **Faster Iteration**
With the code in our solution, we can:
- Quickly modify behavior without waiting for package updates
- Debug issues directly in our development environment
- Add new features immediately as requirements change

### 4. **Reduced Dependencies**
- Fewer external NuGet packages to maintain and update
- No risk of package abandonment or breaking changes from upstream
- Full control over the codebase

## Features

- **Headless Preview**: Replaces Umbraco's default preview button with a custom implementation that opens the headless frontend
- **Auto-Activation**: Automatically enabled when `AddHeadlessPreview()` is called in `Program.cs`. If not called, standard Umbraco preview is used.
- **JWT Authentication**: Generates short-lived JWT tokens (15 minutes) for secure preview access
- **Language-Aware**: Automatically detects the correct language prefix (e.g., `/en`, `/uk`) based on Umbraco's domain configuration
- **Culture Support**: Handles multi-language content with culture-specific preview URLs
- **Unpublished Content**: Supports previewing content that hasn't been published yet

## Configuration

Add the following to your `appsettings.json`:

```json
{
  "FrontendConfig": {
    "BaseUrl": "https://example.com/",
    "PreviewSecretKey": "your-secret-key-minimum-32-characters-long"
  }
}
```

### Configuration Options

| Setting | Description | Required |
|---------|-------------|----------|
| `BaseUrl` | Base URL prefix for the preview URL template | Yes |
| `PreviewSecretKey` | Secret key for JWT token signing (minimum 32 bytes) | Yes |

## Registration

In `Program.cs`, add the headless preview services:

```csharp
using Ph.Modules.HeadlessPreview.Extensions;

// ...

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddHeadlessPreview()  // Add this line
    .Build();
```

### Custom URL Template

If you need a different URL template format, create a custom configurator:

```csharp
public class MyCustomConfigurator : ITemplateUrlConfigurator
{
    public string Configure() => "https://preview.example.com/{hostname}{slug}?token={token}";
}
```

Then register it:

```csharp
.AddHeadlessPreview<MyCustomConfigurator>()
```

## URL Template Placeholders

| Placeholder | Description | Example |
|-------------|-------------|---------|
| `{hostname}` | Language/culture prefix from Umbraco domain configuration | `/en`, `/uk` |
| `{slug}` | Content URL path | `/about-us/team` |
| `{token}` | JWT authentication token | `eyJhbGciOiJIUzI1NiIs...` |

**Default Template**: `{BaseUrl}{hostname}{slug}/preview?token={token}`

## API Endpoints

The following backoffice API endpoints are available:

| Endpoint | Method | Description |
|----------|--------|-------------|
| `/umbraco/backoffice/headlesspreview/HeadlessPreviewApi/GetPreviewUrl` | GET | Returns the preview URL as JSON |
| `/umbraco/backoffice/headlesspreview/HeadlessPreviewApi/GetPreviewMode` | GET | Returns the preview mode configuration |

## Frontend Integration

Your headless frontend should:

1. Accept the `token` query parameter
2. Validate the JWT token using the same secret key
3. Enable Umbraco's preview mode for the request
4. Render the content using the preview API

### JWT Token Claims

| Claim | Value | Description |
|-------|-------|-------------|
| `purpose` | `"preview"` | Identifies this as a preview token |
| `iat` | Unix timestamp | Token issue time |
| `exp` | Unix timestamp | Token expiry (15 minutes from issue) |

## Project Structure

```
Ph.Modules/HeadlessPreview/
├── Controllers/
│   └── HeadlessPreviewApiController.cs  # API endpoints
├── Extensions/
│   ├── HeadlessPreviewExtensions.cs     # DI registration
│   └── PublishedContentExtensions.cs    # URL building helpers
├── Models/
│   ├── HeadlessPreviewOptions.cs        # Feature configuration options
│   └── TemplateUrlPlaceHolder.cs        # Placeholder enum
├── Services/
│   ├── ITemplateUrlConfigurator.cs      # URL template interface
│   └── ITemplateUrlParser.cs            # URL parser interface
│   └── TemplateUrlConfigurator.cs       # Default URL configurator
│   └── TemplateUrlParser.cs             # URL parsing and JWT generation
└── README.md                            # This file

Ph.App_Plugins/wwwroot/Ph.HeadlessPreview/
├── js/
│   ├── headlessPreview.decorator.js     # Event handling
│   ├── headlessPreview.service.js       # Preview button logic
│   └── resources.js                     # HTTP API calls
├── lang/
│   └── en-US.xml                        # Localization
└── package.manifest                     # Umbraco plugin manifest
```

## Differences from Original Package

| Aspect | Original Package | This Implementation |
|--------|------------------|---------------------|
| Configuration | Dashboard UI, appsettings, or code | appsettings only (via FrontendConfig) |
| URL Template | Hardcoded patterns | Customizable via ITemplateUrlConfigurator |
| Registration | IComposer pattern | Extension method pattern |
| Activation | Always active when installed | Auto-enabled via `AddHeadlessPreview()` |
| Package Name | Our.Umbraco.HeadlessPreview | Ph.HeadlessPreview |

## Credits

This implementation is based on the excellent [Our.Umbraco.HeadlessPreview](https://github.com/jesperweber/Our.Umbraco.HeadlessPreview) package by Jesper Weber. The original package is licensed under the MIT License.
