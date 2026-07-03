# Processor Diagnostics

Development-only tooling for tracking which `IValueProcessor` handles each property during Content API serialization.

## Features

- **Startup logging**: Displays a table of all registered processors and their priority order
- **Runtime tracking**: Records which processor handled each property, with hit counts
- **API endpoint**: View the report as JSON or HTML table
- **Zero production overhead**: Completely inert in non-Development environments

## Usage

### API Endpoint

**GET** `/api/debug/processors` - Returns JSON report

```json
{
  "environment": "Development",
  "generatedAt": "2024-01-15T10:30:00Z",
  "registeredProcessors": [
    { "priority": 1, "processor": "BlockListValueProcessor", "handles": "BlockListModel" }
  ],
  "propertyUsage": [
    {
      "propertyName": "heroImage",
      "propertyType": "MediaWithCrops",
      "processor": "MediaValueProcessor",
      "hitCount": 45
    }
  ],
  "summary": {
    "totalProcessed": 1250,
    "uniqueProperties": 38
  }
}
```

**GET** `/api/debug/processors?format=html` - Returns styled HTML table

**DELETE** `/api/debug/processors` - Clears runtime statistics

### Production Safety

- Returns **404** in non-Development environments
- No memory allocations (ConcurrentDictionary, Lists) in production
- `RecordUsage()` is a single boolean check and immediate return
- Only the singleton instance with a `bool isEnabled = false` exists

## How It Works

1. `ProcessorUsageTracker` is registered as a singleton
2. `PropertySerializationPipeline` calls `RecordUsage()` when a processor handles a value
3. The tracker stores property name, property type, and processor name with hit counts
4. `ProcessorDebugController` exposes the data via API

## Files

| File | Purpose |
|------|---------|
| `ProcessorUsageTracker.cs` | Singleton service that tracks usage |
| `ProcessorUsageReport.cs` | Models for the report data |
| `ProcessorDebugController.cs` | API endpoint at `/api/debug/processors` |
