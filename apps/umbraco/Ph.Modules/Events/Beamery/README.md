# Beamery Events Module

Integration layer for Beamery Attract Events, providing event retrieval, filtering, and lookup management.

## Architecture

```
IBeameryEventsService
    └── BeameryEventsService          # Main service - fetches events, manages cached lookups

IEventLookupGenerationService
    ├── EventLookupGenerationService  # Generates JSON lookup files during import
    └── NullEventLookupGenerationService  # No-op when feature disabled

IDataListSource (Umbraco Contentment)
    ├── BeameryEventLocationDataSource  # Populates location dropdowns in backoffice
    └── BeameryEventTypeDataSource      # Populates type dropdowns in backoffice

BeameryEventListing                    # Umbraco content model for listing pages
```

## Configuration

### Beamery API and Events Settings

Configure the Beamery API connection and events-specific settings under `PhCreative:Beamery`:

```json
{
  "PhCreative": {
    "Beamery": {
      "ApiBaseUri": "https://frontier.beamery.com/v1",
      "Username": "...",
      "Password": "...",
      "Events": {
        "CategoryFieldName": "event-category",
        "PublishedFilterKey": "custom-field-id",
        "PublishedFilterValue": "option-id",
        "ShowAllEvents": false
      }
    }
  }
}
```

#### Beamery Events Configuration Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `CategoryFieldName` | string | `event-category` | The name of the custom field used for event categories. This varies by client. |
| `PublishedFilterKey` | string | `null` | Custom field ID used to filter published events. |
| `PublishedFilterValue` | string | `null` | Option ID within the custom field that indicates "published" status. |
| `ShowAllEvents` | bool | `false` | When `true`, bypasses custom field filtering and returns all events. Useful for debugging. |

### Events Provider Configuration

The events module supports multiple providers configured via `PhCreative:Events`:

```json
{
  "PhCreative": {
    "Events": {
      "Provider": "Beamery",
      "ProviderContentTypes": {
        "Beamery": {
          "TreeAliases": ["beameryEventListingPage"],
          "BlockAliases": ["blockBeameryEvents"]
        },
        "Umbraco": {
          "TreeAliases": ["eventListingPage"],
          "BlockAliases": []
        }
      }
    }
  }
}
```

### Available Providers

| Provider | Description |
|----------|-------------|
| `Umbraco` | Default. Events managed in Umbraco CMS |
| `Beamery` | Events fetched from Beamery Attract API |

### Content Type Visibility

When a provider is selected, content types from other providers are automatically hidden:
- **TreeAliases**: Hidden from the content tree in the backoffice
- **BlockAliases**: Hidden from block list pickers

For example, when `Provider: "Umbraco"`:
- Beamery content types (`beameryEventListingPage`) are hidden from the tree
- Beamery blocks (`blockBeameryEvents`) are hidden from block pickers

### Service Registration

Based on the configured provider:
- **Beamery**: `IEventLookupsService` → `BeameryEventsService`, lookup generation enabled
- **Umbraco**: `IEventLookupsService` → `EventsService`, lookup generation disabled (no-op)

Registration in `Ph.Modules/Composers/RegisterComposers.cs`.

## Tree Rendering

`EventsProviderTreeRenderingNotification` controls visibility of content types in the Umbraco backoffice content tree based on the active provider. Content types listed in `TreeAliases` for inactive providers are hidden.

## Block List Filtering

`EventsProviderBlockFilterNotification` hides blocks from inactive providers in block list pickers. Block content type aliases are configured in `ProviderContentTypes.[Provider].BlockAliases`.

The aliases are resolved to content type keys at runtime and cached using Umbraco's `AppPolicyCache` for the lifetime of the application (cache clears on restart).

## Lookup Files

Generated to `PhData/Lookups/events/` by `EventLookupGenerationService`:

| File | Contents |
|------|----------|
| `eventsLocations.json` | County/region names |
| `eventsCountries.json` | Country names |
| `eventsCountryLocation.json` | Country → locations mapping |
| `eventsTypes.json` | Event types (display name → code) |
| `eventsDates.json` | Available months |
| `eventsCustomFields.json` | Custom field name → ID mapping |
| `eventsCustomFields{name}.json` | Individual field options |

Lookups are cached in Umbraco runtime cache for 30 minutes.

## Event Types

Beamery event type codes mapped to display names:

| Code | Display Name |
|------|--------------|
| `openDay` | Open House |
| `campus` | Campus |
| `careerFair` | Career Fair |
| `conference` | Conference |
| `hackathon` | Hackathon |
| `meetup` | Meet Up |
| `networking` | Networking |
| `webinar` | Webinar |
| `other` | Other |

## Filtering

`BeameryEventsService.GetAllEvents()` supports:

- **Text search**: Full-text prefix matching on name/description
- **Geographic**: Country, county/region, location type (virtual/physical)
- **Temporal**: Start date, end date range
- **Categorical**: Event type, custom field values (e.g., "Event Category")
- **Pagination**: Limit and page parameters

Events are filtered server-side via Beamery API, then post-filtered to include only published events (flowReg, page, or flowCheckIn status = "published").

## Dependencies

- `Ph.Beamery.Api` - Low-level API client (`IBeameryService`)
- `Ph.Import.Core` - Configuration (`ImportConfig`)
- `Umbraco.Community.Contentment` - Backoffice data sources

## Usage

```csharp
// Inject the service
public class MyController(IBeameryEventsService eventsService)
{
    public async Task<IActionResult> GetEvents(string? country, string? type)
    {
        var events = await eventsService.GetAllEvents(
            country: country,
            eventType: type,
            limit: 20
        );
        return Ok(events.AttractEventsList);
    }

    public Dictionary<string, string> GetLocationOptions()
    {
        return eventsService.GetLocations();
    }
}
```

## Related

- [Ph.Beamery.Api](../../Ph.Beamery.Api/) - API client layer
- [EventsLookupsApiController](../ContentApi/Controllers/Events/) - REST endpoint for lookups
