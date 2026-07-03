# Ph.ImageCrops

Automatic image crop generation for Umbraco 13 with Cloudflare R2 storage.

## Overview

This module automatically generates predefined image crops when media is uploaded or updated in Umbraco. Crops are stored alongside the original image in Cloudflare R2 and served directly via the CDN URL, bypassing runtime image processing.

## Features

- Automatic crop generation when images are uploaded or focal points change
- **Original image WebP conversion** - generates WebP version of original images alongside crops
- Focal point aware cropping using Umbraco's built-in focal point data
- User-defined crop support - respects manual crop adjustments (zoom/position) from Umbraco's Image Cropper
- Background processing using IRecurringBackgroundJob with MainDom protection
- Retry logic with configurable max retries
- R2 storage in the same bucket as original media
- WebP format with configurable quality
- Queue management via database with NPoco
- Dashboard API for monitoring status and retrying failures
- Umbraco backoffice dashboard for queue monitoring
- Property editor for viewing and regenerating crops on individual images
- Automatic cleanup when media is deleted

## Architecture

```
Media Upload → MediaSavedNotification
                     ↓
          [Queue Job in Database]
                     ↓
      Background Job (IRecurringBackgroundJob)
                     ↓
        ImageCropProcessor (ImageSharp)
                     ↓
              R2CropStorageService
                     ↓
         Cloudflare R2 (same bucket as media)
```

## Installation

1. The project is already referenced in `Ph.Umbraco.Web.csproj`
2. Configure in `appsettings.json` (see Configuration section)
3. Build and run - the database table will be created automatically

## Configuration

Add to `appsettings.json` under `PhCreative`:

```json
{
	"PhCreative": {
		"ImageCrops": {
			"Enabled": true,
			"Quality": 80,
			"Crops": [
				{ "Alias": "Mast", "Width": 1300, "Height": 731 },
				{ "Alias": "Portrait", "Width": 375, "Height": 210 },
				{ "Alias": "MastSmall", "Width": 390, "Height": 220 },
				{ "Alias": "Square", "Width": 100, "Height": 100 },
				{ "Alias": "Square", "Width": 200, "Height": 200 },
				{ "Alias": "Square", "Width": 500, "Height": 500 }
			],
			"Processing": {
				"PollingIntervalSeconds": 5,
				"MaxRetryCount": 2
			}
		}
	}
}
```

**Important Notes:**

- **R2 Configuration**: R2 bucket and CDN URL are taken from the existing `StorageProviders:Cloudflare:Media` configuration. No separate bucket configuration is needed.

- **Umbraco Image Cropper Integration**: The crop `Alias` values must match the crop aliases defined in your Umbraco **Image Cropper** data type. Editors can manually adjust crop positions (zoom/pan) in the Umbraco backoffice, and these adjustments will be respected during generation.

- **Multiple Sizes per Alias**: You can define multiple crops with the same alias but different dimensions (e.g., "Square" at 100x100, 200x200, and 500x500). When an editor manually adjusts a crop in Umbraco, all variants with that alias will use the same crop coordinates, scaled to their respective dimensions.

### Configuration Options

| Setting                             | Description                           | Default  |
| ----------------------------------- | ------------------------------------- | -------- |
| `Enabled`                           | Enable/disable crop generation        | `true`   |
| `Quality`                           | WebP quality (1-100)                  | `80`     |
| `Crops`                             | Array of crop definitions             | Required |
| `Processing.PollingIntervalSeconds` | How often to check queue (job Period) | `5`      |
| `Processing.MaxRetryCount`          | Max retries before failure            | `2`      |

## Cloudflare Cache Purge (Optional)

When crops are regenerated, the old cached versions may still be served by Cloudflare's CDN. Enable automatic cache purging to ensure users always see the latest crops.

### Configuration

Add to `appsettings.json` under `PhCreative.ImageCrops`:

```json
{
	"PhCreative": {
		"ImageCrops": {
			"Enabled": true,
			"Quality": 80,
			"Crops": [...],
			"CloudflareCachePurge": {
				"Enabled": true,
				"ZoneId": "your-zone-id",
				"ApiToken": "your-api-token"
			}
		}
	}
}
```

### Configuration Options

| Setting    | Description                                  | Default |
| ---------- | -------------------------------------------- | ------- |
| `Enabled`  | Enable/disable cache purging                 | `false` |
| `ZoneId`   | Cloudflare Zone ID for your domain           | -       |
| `ApiToken` | API Token with Cache Purge permission        | -       |

### Getting Cloudflare Credentials

#### Step 1: Find Your Zone ID

1. Log in to the [Cloudflare Dashboard](https://dash.cloudflare.com/)
2. Select your domain/website
3. On the **Overview** page, scroll down to the **API** section on the right sidebar
4. Copy the **Zone ID**

#### Step 2: Create an API Token

1. Go to **My Profile** → **API Tokens** (or visit https://dash.cloudflare.com/profile/api-tokens)
2. Click **Create Token**
3. Select **Create Custom Token**
4. Configure the token:
   - **Token name**: `Image Crops Cache Purge` (or any descriptive name)
   - **Permissions**:
     - Zone → Cache Purge → Purge
   - **Zone Resources**:
     - Include → Specific zone → Select your domain
5. Click **Continue to summary** → **Create Token**
6. Copy the token immediately (it won't be shown again)

### How It Works

- Cache purge runs automatically after each crop is uploaded to R2
- URLs are batched (max 30 per API request) per Cloudflare limits
- Failures are logged but won't fail the crop generation
- When disabled, no API calls are made

### Rate Limits

Cloudflare imposes rate limits on cache purge API calls:

- **Free plan**: 1000 URLs/min, token bucket of 25 requests
- **Pro/Business**: Higher limits (10 requests/second for Business)
- **Max URLs per request**: 30

For most use cases, these limits are more than sufficient.

## Database Schema

The module creates a `CropGenerationQueue` table:

| Column         | Type          | Description                 |
| -------------- | ------------- | --------------------------- |
| `Id`           | INT (PK)      | Auto-increment              |
| `MediaId`      | INT           | Umbraco media node ID       |
| `MediaKey`     | GUID          | Umbraco media GUID          |
| `Status`       | NVARCHAR(20)  | Pending, Processing, Failed |
| `ErrorMessage` | NVARCHAR(MAX) | Error details if failed     |
| `RetryCount`   | INT           | Number of retry attempts    |
| `CreatedUtc`   | DATETIME2     | When queued                 |
| `ProcessedUtc` | DATETIME2     | When processed              |

**Note:** Successfully processed records are deleted from the queue. Only Pending, Processing, and Failed records remain in the table.

## URL Pattern

Crops and original WebP versions are stored alongside the original image in the same folder:

### Crop URLs

```
{CdnUrl}/{mediaFolderPath}/{alias}_{width}x{height}_q{quality}.webp
```

### Original WebP URL

```
{CdnUrl}/{mediaFolderPath}/{baseFileName}_original_q{quality}.webp
```

Examples (where original is at `media/0rek0mq5/corporate-page-header.png` and quality is 80):

- Original WebP: `https://cdn.example.com/media/0rek0mq5/corporate-page-header_original_q80.webp`
- Mast crop: `https://cdn.example.com/media/0rek0mq5/mast_1300x731_q80.webp`
- Portrait crop: `https://cdn.example.com/media/0rek0mq5/portrait_375x210_q80.webp`
- Square crop: `https://cdn.example.com/media/0rek0mq5/square_500x500_q80.webp`

## API Endpoints

The module provides backoffice API endpoints for dashboard integration:

### Get Queue Statistics

```
GET /Umbraco/backoffice/PhImageCrops/ImageCropsApi/GetStats
```

Returns:

```json
{
	"pending": 5,
	"processing": 1,
	"failed": 2
}
```

### Get Failed Jobs

```
GET /Umbraco/backoffice/PhImageCrops/ImageCropsApi/GetFailed?count=50
```

### Retry Failed Job

```
POST /Umbraco/backoffice/PhImageCrops/ImageCropsApi/RetryJob?mediaId=2915
```

### Get Media Status

```
GET /Umbraco/backoffice/PhImageCrops/ImageCropsApi/GetMediaStatus?mediaId=2915
```

### Get Media Crops (with URLs)

```
GET /Umbraco/backoffice/PhImageCrops/ImageCropsApi/GetMediaCrops?mediaId=2915
```

Returns:

```json
{
  "mediaId": 2915,
  "mediaFolderPath": "media/0rek0mq5",
  "status": { "Status": "Pending", ... },
  "crops": [
    { "alias": "Mast", "width": 1300, "height": 731, "url": "https://cdn.example.com/media/0rek0mq5/mast_1300x731_q80.webp" },
    { "alias": "Portrait", "width": 375, "height": 210, "url": "https://cdn.example.com/media/0rek0mq5/portrait_375x210_q80.webp" }
  ],
  "originalWebPUrl": "https://cdn.example.com/media/0rek0mq5/corporate-header_original_q80.webp"
}
```

### Regenerate Single Crop

```
POST /Umbraco/backoffice/PhImageCrops/ImageCropsApi/RegenerateCrop?mediaId=2915&cropAlias=Mast
```

### Regenerate All Crops

```
POST /Umbraco/backoffice/PhImageCrops/ImageCropsApi/RegenerateAllCrops?mediaId=2915
```

## Umbraco Backoffice UI

### Dashboard

A dashboard is available in the Media section showing:

- Queue statistics (Pending, Processing, Failed counts)
- Failed jobs list with error messages and retry button
- Auto-refresh capability

### Image Crops Property Editor

Add the "Image Crops Viewer" property editor to your Image media type to display a "Crops" tab showing:

- All configured crops with preview thumbnails
- Crop URLs (clickable links to view in new tab)
- Regenerate buttons for individual crops or all at once
- Current processing status

**Setup:**

1. Go to Settings → Media Types → Image
2. Add a new property with the editor "Image Crops Viewer"
3. Set the alias to "imageCrops" (or any preferred alias)
4. Set the label to "Crops"
5. Save the media type

The "Crops" tab will now appear when editing any image in the Media section.

## Usage in Delivery API

To use the generated crop URLs in your custom delivery API:

```csharp
using Ph.ImageCrops.Services;

public class MediaController : ControllerBase
{
    private readonly ICropUrlBuilder _cropUrlBuilder;

    public MediaController(ICropUrlBuilder cropUrlBuilder)
    {
        _cropUrlBuilder = cropUrlBuilder;
    }

    [HttpGet("{id}")]
    public IActionResult GetMedia(int id, string mediaFolderPath)
    {
        // Get all crop URLs for a media folder path (e.g., "media/0rek0mq5")
        var cropUrls = _cropUrlBuilder.BuildAllCropUrls(mediaFolderPath);

        return Ok(new
        {
            id = id,
            crops = cropUrls.Select(kvp => new
            {
                alias = kvp.Key,
                url = kvp.Value
            })
        });
    }
}
```

## Original Image WebP Conversion

In addition to generating crops, the module automatically creates a WebP version of the original image:

- **Format**: Stored alongside crops with naming pattern `{baseFileName}_original_q{quality}.webp`
- **Quality**: Uses the same quality setting as crops (configurable via `Quality` setting)
- **Smart Detection**: Only converts non-WebP images - if original is already `.webp`, conversion is skipped
- **Original Preserved**: The original format is kept intact; WebP is an additional variant
- **Use Case**: Serve optimized WebP images while maintaining original resolution and quality
- **Automatic Regeneration**: When focal point changes or "Regenerate All Crops" is used, original WebP is also regenerated
- **Cleanup**: When media is deleted, both crops and original WebP are removed from R2

### Example

Original file: `corporate-header.png` (3200 x 1800, PNG format)

Generated files in R2:

- `corporate-header_original_q80.webp` (3200 x 1800, WebP format, 80% quality)
- `mast_1300x731_q80.webp` (crop)
- `portrait_375x210_q80.webp` (crop)
- ... other crops

The original `corporate-header.png` remains in Umbraco's media folder unchanged.

## Crop Positioning

The module supports two methods for determining crop regions, with user-defined crops taking priority:

### User-Defined Crops (Priority)

When a user manually adjusts a crop in Umbraco's Image Cropper (zoom, pan, position), those coordinates are stored in the `umbracoFile` JSON and used directly:

```json
{
	"crops": [
		{
			"alias": "Summary",
			"coordinates": {
				"x1": 0.15, // offset from left (0.0-1.0)
				"y1": 0.24, // offset from top (0.0-1.0)
				"x2": 0.14, // offset from right (0.0-1.0)
				"y2": 0.06 // offset from bottom (0.0-1.0)
			}
		}
	]
}
```

The crop rectangle is calculated as:

- `x = x1 * sourceWidth`
- `y = y1 * sourceHeight`
- `width = sourceWidth * (1 - x1 - x2)`
- `height = sourceHeight * (1 - y1 - y2)`

**Note:** User-defined crops are matched by alias (case-insensitive). If a configured crop alias matches a user-defined crop, those coordinates are used.

### Focal Point Fallback

If no user-defined coordinates exist for a crop, the module falls back to focal point-based cropping:

- Focal points are read from `umbracoFile` JSON (`focalPoint.left`, `focalPoint.top`)
- Default focal point is center (0.5, 0.5)
- The crop rectangle is calculated to center on the focal point while maintaining the target aspect ratio

### Regeneration Behavior

Crops are regenerated whenever an image is saved:

- Any save operation on an image media item triggers crop regeneration
- This includes changes to focal point, user-defined crop coordinates, or any other property
- Successfully processed crops are removed from the queue automatically

## Error Handling

- Failed jobs are retried up to `MaxRetryCount` times
- After max retries, jobs are marked as `Failed`
- Error messages are stored in the database
- Failed jobs can be manually retried via the API

## Background Processing

The `CropGenerationBackgroundService` implements `IRecurringBackgroundJob` and runs continuously:

1. Executes every `PollingIntervalSeconds` (managed by Umbraco's scheduling system)
2. Processes one job at a time (FIFO)
3. Marks jobs as Processing → deletes on success or marks as Failed
4. Implements retry logic for failures
5. Includes Runtime State checks and MainDom protection
6. Supports Server Role filtering for load-balanced deployments

## Media Deletion

When media is deleted from Umbraco:

1. Queue entries are removed
2. All crops and original WebP are deleted from R2 (using the media folder path)
3. Cleanup happens synchronously in the notification handler

## Logging

The module uses `ILogger` throughout. Log levels:

- **Information**: Job queued, processing started/completed
- **Debug**: Individual crop generation, R2 operations
- **Warning**: Focal point extraction failures (falls back to center)
- **Error**: Processing failures, R2 errors

## Dependencies

- **Umbraco.Cms.Core** 13.13.0
- **Umbraco.Cms.Infrastructure** 13.13.0
- **SixLabors.ImageSharp** 3.1.5
- **AWSSDK.S3** 3.7.309 (via Ph.StorageProviders.Cloudflare)
- **NPoco** (via Umbraco)
- **Ph.StorageProviders.Cloudflare** (for R2 configuration)

## Project Structure

```
Ph.ImageCrops/
├── Composers/
│   ├── ImageCropsDatabaseComposer.cs    # Database migration
│   ├── ImageCropsComposer.cs            # DI registration
│   └── ImageCropsDashboard.cs           # Dashboard registration
├── Configuration/
│   ├── ImageCropSettings.cs             # Settings classes
│   └── CloudflareCachePurgeConfig.cs    # Cache purge settings
├── Controllers/
│   └── ImageCropsApiController.cs       # Backoffice API
├── Data/
│   ├── CropGenerationQueueItem.cs       # NPoco entity
│   └── CropGenerationQueueRepository.cs # Repository
├── Notifications/
│   ├── MediaSavedNotificationHandler.cs
│   └── MediaDeletedNotificationHandler.cs
├── Services/
│   ├── CropGenerationBackgroundService.cs
│   ├── ImageCropProcessor.cs
│   ├── R2CropStorageService.cs
│   ├── CropUrlBuilder.cs
│   └── CloudflareCachePurgeService.cs   # CDN cache purge
└── PRD.md                               # Product requirements

App_Plugins/Ph.Dashboard.ImageCrops/     # Backoffice UI
├── package.manifest                     # Property editor + dashboard registration
├── imagecrops.html                      # Dashboard view
├── mediacrops.html                      # Media detail dialog (legacy)
├── cropsproperty.html                   # Property editor view
├── ph.ImageCrops.Controller.js          # AngularJS controllers
├── ph.ImageCrops.Resources.js           # API resource service
└── ph.ImageCrops.css                    # Styles
```

## Future Enhancements

Potential improvements not yet implemented:

- Bulk regeneration of all existing media
- Retina/2x crop variants
- Additional image formats (AVIF, PNG)
- Parallel processing of multiple jobs
- Progress reporting via SignalR
- Crop generation prioritization

## Troubleshooting

### Crops not generating

1. Check `Enabled` is `true` in configuration
2. Verify R2 credentials in `StorageProviders:Cloudflare:Media` are correct
3. Check logs for error messages
4. Verify media type is "Image"
5. Check queue status via API

### Background service not running

1. Ensure service is registered in composer
2. Check application logs for startup errors
3. Verify configuration is valid

### R2 upload failures

1. Verify R2 credentials in `StorageProviders:Cloudflare:Media`
2. Check bucket exists and has correct permissions
3. Review error messages in database

## Support

For issues or questions, refer to:

- [PRD.md](./PRD.md) - Full product requirements
- Project logs
- Umbraco logs in `umbraco/Logs/`
