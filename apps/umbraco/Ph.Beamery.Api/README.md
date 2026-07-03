# Ph.Beamery.Api

Low-level HTTP client library for the Beamery Attract Events API.

## Architecture

```
IBeameryService                    # Service interface
    └── BeameryService             # Implementation - calls REST endpoints
        └── BeameryRestClient      # HTTP client with auth
            └── BeameryTokenService # Token management (30-min cache)

BeameryConfig                      # Configuration (credentials, base URL)
```

## Configuration

Add to `appsettings.json`:

```json
{
  "Beamery": {
    "ApiBaseUri": "https://api.beamery.com/v2/",
    "Username": "<your-api-key>",
    "Password": "<your-api-secret>",
    "PublishedFilterKey": "<custom-field-id>",
    "PublishedFilterValue": "<option-id>",
    "ShowAllEvents": false
  }
}
```

| Setting | Description |
|---------|-------------|
| `ApiBaseUri` | Beamery API base URL |
| `Username`/`Password` | API credentials for Basic Auth |
| `PublishedFilterKey` | Custom field ID for filtering published events |
| `PublishedFilterValue` | Option ID that indicates "published" status |
| `ShowAllEvents` | Debug flag - bypasses publish filtering when `true` |

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/attractEvents/search` | Search events with filters |
| GET | `/attractEvents/{id}` | Get single event |
| GET | `/attractEvents/customfields` | List custom field definitions |

See [Beamery API Docs](https://frontier.beamery.com/swagger-ui/)

## Request Models

### AttractEventRequest

Search request with filter criteria:

```csharp
var request = new AttractEventRequest
{
    Data = new[]
    {
        new Datum
        {
            // Full-text search
            FullTextPrefix = new FullTextPrefix { Op = "FULL_TEXT_PREFIX", Value = "engineering" },

            // Date range
            Starttimestamp = new StartTimestamp { Op = "GTE", Value = DateTime.Today },

            // Location filter
            LocationCountry = new LocationCountry { Op = "EQ", Value = "United States" },

            // Event type (multiple values)
            Type = new Type
            {
                Op = "ANY",
                Value = new[] { new Value1 { Op = "EQ", Value = "careerFair" } }
            }
        }
    },
    Limit = 20,
    Skip = 0,
    SortDir = "asc",
    SortFieldId = "start/timestamp"
};
```

### Filter Operators

| Operator | Usage |
|----------|-------|
| `EQ` | Exact match |
| `GTE` | Greater than or equal (dates) |
| `LTE` | Less than or equal (dates) |
| `ANY` | Match any of multiple values |
| `FULL_TEXT_PREFIX` | Prefix text search |
| `FIND` | Search within arrays (custom fields) |

## Response Models

### AttractEvent

Key properties:

| Property | Type | Description |
|----------|------|-------------|
| `Id` | string | Unique event ID |
| `Name` | string | Event title |
| `Description` | string | Event description (HTML) |
| `Start` / `End` | Start/End | Date/time info |
| `Location` | EventLocation | Venue details |
| `LocationType` | string | "virtual", "physical", "virtual_physical" |
| `Type` | string | Event type code |
| `Relations` | Relations | Publication status |
| `CustomFields` | Customfield[] | Client-specific fields |
| `Metrics` | AttractEventMetrics | Attendance analytics |

### Event Types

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

### Publication Status

Events are published when `Relations.FlowReg.Status`, `Relations.Page.Status`, or `Relations.FlowCheckIn.Status` equals `"published"`.

## Authentication

`BeameryTokenService` handles token management:
- Fetches token via HTTP Basic Auth to `/auth`
- Caches token for 30 minutes in Umbraco runtime cache
- Automatically adds `X-Beamery-Token` header to requests

## DI Registration

Registered in `BeameryApiComposer`:

```csharp
services.Configure<BeameryConfig>(config.GetSection("Beamery"));
services.AddTransient<BeameryTokenService>();
services.AddHttpClient<BeameryRestClient>()
    .SetHandlerLifetime(TimeSpan.FromMinutes(5))
    .AddPolicyHandler(GetRetryPolicy());
services.AddScoped<IBeameryService, BeameryService>();
```

## Extensions

### TimezoneExtensions

Maps IANA timezone identifiers to compact abbreviations:

```csharp
var tz = new Timezone { Value = "America/New_York" };
string abbr = tz.MapToTwoLetterAbbreviation(); // "ET"
```

### CustomFieldExtensions

Search custom field values:

```csharp
bool hasCategory = event.CustomFields.IsValueExistsByFieldName("Event Category", "Tech");
```

## Related

- [Ph.Modules/Events/Beamery](../Ph.Modules/Events/Beamery/) - Higher-level service with caching
- [Ph.Rest](../Ph.Rest/) - Base REST client infrastructure
