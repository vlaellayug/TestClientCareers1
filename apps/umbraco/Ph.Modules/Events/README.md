# Events Module

The Events module provides event listing and management functionality with support for multiple data providers. Events can be managed directly in Umbraco CMS or fetched from an external system such as Beamery Attract.

## Provider Overview

The module supports two event providers:

| Provider | Description |
|----------|-------------|
| `Umbraco` | Events are created and managed as content nodes within Umbraco. This is the default provider. |
| `Beamery` | Events are fetched from the Beamery Attract API. The backend provides lookup data (categories, locations, types) for filtering. **The frontend is responsible for querying events directly from the Beamery API.** |

Only one provider can be active at a time. The active provider determines which services are registered, which content types are visible in the backoffice, and how event data is retrieved.

## Configuration

Configure the events provider in `appsettings.json` under `PhCreative:Events`:

```json
{
  "PhCreative": {
    "Events": {
      "Provider": "Umbraco",
      "DevelopmentMode": false,
      "ProviderContentTypes": {
        "Beamery": {
          "TreeAliases": ["beameryEventListing"],
          "BlockAliases": ["blockBeameryEvents"]
        },
        "Umbraco": {
          "TreeAliases": ["eventListing"],
          "BlockAliases": ["blockEvents"]
        }
      }
    }
  }
}
```

### Configuration Properties

| Property | Type | Description |
|----------|------|-------------|
| `Provider` | string | The active provider. Valid values: `Umbraco`, `Beamery`. Defaults to `Umbraco`. |
| `DevelopmentMode` | bool | When `true`, enables development mode features. Defaults to `false`. See [Development Mode](#development-mode). |
| `ProviderContentTypes` | object | Defines content types associated with each provider. |
| `ProviderContentTypes.[Provider].TreeAliases` | string[] | Document type aliases to hide from the content tree when this provider is NOT active. |
| `ProviderContentTypes.[Provider].BlockAliases` | string[] | Block type aliases to hide from block pickers when this provider is NOT active. |

### Content Type Visibility

When a provider is selected, content types belonging to other providers are automatically hidden from the Umbraco backoffice:

- **TreeAliases**: Document types are hidden from the content tree navigation
- **BlockAliases**: Block types are hidden from block list property editors

This prevents editors from accidentally creating content for the wrong provider.

## Service Registration

Based on the configured provider, different service implementations are registered:

| Provider | IEventLookupsService | IEventLookupGenerationService |
|----------|---------------------|-------------------------------|
| `Umbraco` | `EventsService` | `NullEventLookupGenerationService` |
| `Beamery` | `BeameryEventsService` | `EventLookupGenerationService` |

Service registration occurs in `Ph.Modules/Composers/RegisterComposers.cs`.

## Module Structure

```
Events/
├── Configuration/
│   ├── EventsConfig.cs              # Main configuration class
│   ├── EventsProviderType.cs        # Provider constants
│   └── ProviderContentTypesConfig.cs
├── Beamery/                         # Beamery provider implementation
│   ├── BeameryEventsService.cs      # Fetches events from Beamery API
│   ├── EventLookupGenerationService.cs
│   ├── Datasources/                 # Backoffice dropdown data sources
│   └── README.md                    # Beamery-specific documentation
├── Umbraco/                         # Umbraco provider implementation
│   ├── EventsService.cs             # Queries Umbraco content for events
│   ├── EventListing.cs              # Content model
│   └── EventPost.cs                 # Event item model
├── EventsProviderBlockFilterNotification.cs
├── EventsProviderTreeRenderingNotification.cs
├── IEventLookupsService.cs          # Shared interface
├── IEventLookupsServiceResolver.cs  # Runtime provider selection
└── EventLookupsServiceResolver.cs   # Resolver implementation
```

## Switching Providers

To switch from Umbraco to Beamery events:

1. Update `appsettings.json`:
   ```json
   "Events": {
     "Provider": "Beamery"
   }
   ```

2. Configure Beamery API credentials in `PhCreative:Beamery`:
   ```json
   "Beamery": {
     "ApiBaseUri": "https://frontier.beamery.com/v1",
     "Username": "...",
     "Password": "..."
   }
   ```

3. Restart the application. The content tree will automatically hide Umbraco event content types and show Beamery event content types.

To switch back to Umbraco events, set `Provider` to `Umbraco` and restart.

## Development Mode

Development mode allows testing both providers simultaneously without switching configuration and restarting the application.

### Requirements

Development mode requires **both** conditions to be met:
1. `DevelopmentMode: true` in configuration
2. `ASPNETCORE_ENVIRONMENT` set to a non-production value (e.g., `Development`, `UAT`, `Staging`)

This dual requirement prevents accidental activation in production environments.

### Enabling Development Mode

Set `DevelopmentMode` to `true` in configuration:

```json
{
  "PhCreative": {
    "Events": {
      "Provider": "Umbraco",
      "DevelopmentMode": true
    }
  }
}
```

Ensure the environment is **not** set to `Production` (typically via `launchSettings.json` or environment variable).

### Behavior When Enabled

1. **Backoffice visibility**: All event content types and blocks from both providers are visible in the Umbraco backoffice. Content editors can create and manage content for both Umbraco and Beamery event listings.

2. **API provider selection**: The events lookups API accepts an optional `provider` query parameter to select which provider to use at runtime:
   - `GET /api/v1/eventlookups/all` - Uses the default provider (configured via `Provider` setting)
   - `GET /api/v1/eventlookups/all?provider=Beamery` - Uses Beamery provider
   - `GET /api/v1/eventlookups/all?provider=Umbraco` - Uses Umbraco provider

3. **Default provider**: The `Provider` setting still determines the default/primary provider used when no query parameter is specified, and for lookup generation during imports.

4. **Invalid provider handling**: If an invalid provider name is specified (e.g., `?provider=InvalidName`), a warning is logged and the default provider is used.

### Production Behavior

In production environments (`ASPNETCORE_ENVIRONMENT=Production`):
- The `DevelopmentMode` setting is ignored even if set to `true`
- Only the active provider's content types are visible in the backoffice
- The `provider` query parameter is ignored; requests always use the configured provider
- A debug log entry is recorded if someone attempts to use the provider parameter

## Shared Interface

Both providers implement `IEventLookupsService`, which provides common lookup data for filtering:

```csharp
public interface IEventLookupsService
{
    Task<EventLookupsResponse> GetEventLookupsAsync(string? culture = null);
}
```

This allows consuming code to work with either provider without modification.

## Frontend Integration

### Umbraco Provider

When using the Umbraco provider, events are managed as CMS content and can be queried through the custom Content API. The frontend application should:

1. **Query events via the Content API** - Events are returned as standard content items
2. **Use lookup data for filter dropdowns** - Fetch from `/api/v1/eventlookups/all`

### Beamery Provider

When using the Beamery provider, the backend provides **lookup data only** (categories, locations, types, dates) via the events lookups API. The frontend application is responsible for:

1. **Querying events directly from the Beamery Attract API** - The backend does not proxy event queries
2. **Using lookup data for filter dropdowns** - Fetch from `/api/v1/eventlookups/all`
3. **Handling event display and pagination** - All event rendering logic resides in the frontend

This architecture allows the frontend to have full control over event queries, filtering, and real-time data from Beamery without backend caching delays.

## Related Documentation

- [Beamery Provider](Beamery/README.md) - Beamery-specific implementation details, API filtering, and lookup file generation
