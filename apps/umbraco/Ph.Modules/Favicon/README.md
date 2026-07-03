# Favicon Module

This module customizes the Umbraco backoffice favicon to use the site's configured favicon from Site Settings.

## Overview

By default, Umbraco displays its own favicon in the backoffice. This module replaces it with the favicon configured in your Site Settings, providing a consistent branding experience across both the frontend and backoffice.

## Components

### C# (Backend)

| File | Description |
|------|-------------|
| `IFaviconService.cs` | Interface for retrieving the favicon URL |
| `FaviconService.cs` | Implementation that fetches and caches the favicon URL from Site Settings |
| `FaviconComposer.cs` | Registers services and notification handlers with Umbraco |
| `FaviconServerVariablesHandler.cs` | Exposes the favicon URL to the Angular backoffice via server variables |
| `LoginFaviconMiddleware.cs` | Middleware that redirects login page favicon requests to the custom favicon |

### JavaScript (Frontend)

| File | Description |
|------|-------------|
| `Ph.App_Plugins/wwwroot/Ph.Favicon/ph.favicon.js` | Angular module that replaces the backoffice favicon after login |

The JavaScript file is an Angular module that:
1. Runs after the backoffice loads (with a 1-second delay to ensure DOM is ready)
2. Reads the favicon URL from `Umbraco.Sys.ServerVariables.phBackofficeFavicon.faviconUrl`
3. Removes all existing favicon links from the document head
4. Injects new `<link rel="icon">` and `<link rel="apple-touch-icon">` elements pointing to the custom favicon

## How It Works

### Backoffice (Angular)

1. `FaviconComposer` registers the `FaviconService` and `FaviconServerVariablesHandler`
2. When the backoffice loads, `FaviconServerVariablesHandler` adds the favicon URL to server variables at `Umbraco.Sys.ServerVariables.phBackofficeFavicon.faviconUrl`
3. A JavaScript file (`ph.favicon.js`) reads this variable and dynamically replaces the backoffice favicon

### Login Page

The Umbraco login page (`/umbraco/login`) loads before the Angular backoffice, so JavaScript-based favicon injection doesn't work there. `LoginFaviconMiddleware` handles this by:

1. Intercepting requests to `/umbraco/login/favicon.svg`
2. Redirecting to the favicon URL configured in Site Settings

## Registration

### Middleware Registration

The `LoginFaviconMiddleware` must be registered in `Program.cs` or `Startup.cs`:

- **After** `BootUmbracoAsync()` - so Umbraco services are available
- **Before** `UseUmbraco()` - to intercept requests before Umbraco's static file handling

```csharp
app.UseMiddleware<LoginFaviconMiddleware>();
app.UseUmbraco();
```

### Service Registration

The `FaviconComposer` automatically registers all services via Umbraco's composer system - no manual registration required.

## Caching

The `FaviconService` caches the favicon URL using Umbraco's runtime cache. This cache is automatically cleared when content is published, ensuring the favicon stays in sync with CMS changes while avoiding repeated database lookups.

## Configuration

Set the favicon in Umbraco under **Site Settings > Favicon**. The module will automatically use this favicon for both the backoffice and login page.
