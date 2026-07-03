The `Ph.Modules/Webhooks` directory contains custom webhook implementations. These webhooks extend the default Umbraco webhook functionality to provide more detailed payloads and custom events.

Here's a list of the webhook events and their functions:

#### Content Events

*   **Content Moved To Recycle Bin (HD):** Triggered when content in Umbraco is moved to the recycle bin.
*   **Content Moved (HD):** Triggered when content in Umbraco is moved to a new location.
*   **Content Published (HD):** Triggered when content in Umbraco is published.
*   **Content Unpublished (HD):** Triggered when content in Umbraco is unpublished. Note: For multilingual sites, this event only triggers when all cultures have been unpublished. Unpublishing a single culture fires the Content Published webhook instead (Umbraco behavior).

#### Media Events

*   **Media Saved (HD):** Triggered when media in Umbraco is saved/updated.
*   **Media Deleted (HD):** Triggered when media in Umbraco is permanently deleted.
*   **Media Moved to Recycle Bin (HD):** Triggered when media in Umbraco is moved to the recycle bin.

These media webhooks include a `Pages` field that lists all content pages referencing the media item, allowing frontend applications to invalidate caches for pages that use the affected media.

#### Other Events

*   **Job Imported:** Triggered when jobs are imported into the system, providing details on deleted and updated job IDs.

### Multi-Culture Route Resolution

These custom content webhooks provide enhanced data in their payloads with route information. The behavior varies by event type:

*   **Content Published (HD) / Content Moved (HD):** Routes are built for the **current UI culture only** (the culture selected in Umbraco when the action was performed).
*   **Content Unpublished (HD) / Content Moved To Recycle Bin (HD):** Routes are built for **all available cultures** of the content.

Each route includes:

*   **Path**: The full URL path, including the domain name prefix if configured in Umbraco's "Culture and Hostnames" settings (e.g., `example.com/jobs/developer` or `/en/jobs/developer`).
*   **Culture**: The culture/language code (e.g., `en-us`).

The `ReferencedBy` field indicates other content nodes that link to the current content via the "Related Document" relation type. Each referenced item also includes routes for all its published cultures. This information is crucial for frontend applications to clear caches that reference the updated node across all language variants, ensuring data consistency.

### Dynamic Listing Dependencies

Some listing pages aggregate their items dynamically (via `Descendants<T>()` / `Children<T>()` queries) rather than through an explicit "Related Document" relation. When a child item is published, unpublished, moved or moved to the recycle bin, those listing pages would otherwise miss out on cache invalidation because nothing links back to them.

To handle this, content webhooks (Published / Unpublished / Moved / Moved to Recycle Bin) automatically append any configured ancestor "listing" nodes to the payload's `ReferencedBy` collection. The mapping of child content type alias to ancestor listing aliases is defined in `CustomContentWebhookEventBase.DynamicListingDependencies`. The defaults are:

| Child content type | Ancestor listing types appended to `ReferencedBy` |
| --- | --- |
| `blogPost` | `blog`, `blogCategory` |
| `blogAuthor` | `blogAuthorsFolder` |
| `team` | `teamListing` |
| `location` | `locationListing` |

For each configured ancestor alias, the nearest matching ancestor is resolved from the entity's ancestor chain and appended (deduped against existing entries). The lookup walks the chain only once and short-circuits as soon as every configured alias has been matched.

For the **Content Moved to Recycle Bin (HD)** event, the entity's `Path` no longer reflects the original location (it becomes `-1,-20,<entityId>`), so the ancestor chain is reconstructed via the `RelateParentDocumentOnDelete` relation — the same mechanism used for trashed route reconstruction (see below). This means dynamic listing ancestors are correctly resolved even for recycled content.

To add or change mappings, edit the `DynamicListingDependencies` dictionary in `CustomContentWebhookEventBase`.

### Trashed Content Route Reconstruction

When content is moved to the recycle bin, the webhook reconstructs the original routes by:
1. Traversing the content tree using the "RelateParentDocumentOnDelete" relation to find the original parent
2. Building URL segments for each ancestor using Umbraco's URL segment providers
3. Prepending the domain name from Culture and Hostnames settings where configured

This ensures the webhook payload contains the correct routes that need to be invalidated, even though the content is no longer accessible via normal URL resolution.

In summary, this module enhances the webhook capabilities of the Umbraco CMS by providing more granular control over content-related events and introducing a custom event for job imports, along with richer data payloads that support multi-culture sites.

### Sample JSON Payloads

#### Custom Content Webhook Events (e.g., Content Published, Moved)

```json
{
  "Name": "Sample Content Page",
  "Id": "c1a2b3c4-d5e6-7890-1234-567890abcdef",
  "ContentType": "contentPage",
  "Routes": [
    {
      "Path": "example.com/sample-content-page",
      "Culture": "en-us"
    }
  ],
  "ReferencedBy": [
    {
      "Name": "Another Page Referencing Sample",
      "Id": "f0e9d8c7-b6a5-4321-fedc-ba9876543210",
      "ContentType": "anotherContentType",
      "Routes": [
        {
          "Path": "example.com/another-page",
          "Culture": "en-us"
        }
      ]
    }
  ]
}
```

#### Media Webhook Events (e.g., Media Saved, Deleted)

```json
{
  "MediaId": 1234,
  "MediaKey": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "MediaType": "Image",
  "Name": "hero-banner.jpg",
  "UpdatedAt": "2024-01-15T10:30:00Z",
  "Pages": [
    {
      "Name": "Home Page",
      "Id": "c1a2b3c4-d5e6-7890-1234-567890abcdef",
      "ContentType": "homePage",
      "Routes": [
        {
          "Path": "example.com/",
          "Culture": "en-us"
        }
      ]
    },
    {
      "Name": "About Us",
      "Id": "f0e9d8c7-b6a5-4321-fedc-ba9876543210",
      "ContentType": "contentPage",
      "Routes": [
        {
          "Path": "example.com/about-us",
          "Culture": "en-us"
        }
      ]
    }
  ]
}
```

#### Job Imported Event

```json
{
  "DeletedIds": [
    "job-id-1",
    "job-id-2"
  ],
  "UpdatedIds": [
    "job-id-3",
    "job-id-4",
    "job-id-5"
  ]
}
```

### Known Limitations

1. **Multi-culture publishing**: When publishing multiple culture variants at once (e.g., selecting "Select all variants" in the publish dialog), the webhook only fires for the current UI culture. To trigger webhooks for all cultures, switch to each language in Umbraco and publish separately.

2. **Multi-culture unpublishing**: When unpublishing multiple cultures at once, only the current UI culture is included in the webhook. Additionally, if not all cultures are unpublished, Umbraco fires a "Content Published" event instead of "Content Unpublished" (Umbraco behavior).

3. **Content renaming**: When renaming a content node, the webhook payload only includes the new URL path. The old URL path is not included, which means the previous URL cannot be invalidated from cache.

4. **Content moving**: When moving content to a different parent, the webhook payload only includes the new URL path. The old URL path is not included, which means the previous URL cannot be invalidated from cache.

5. **Nested references**: The `ReferencedBy` field only includes direct references (one level deep) via the "Related Document" relation. If content A is referenced by widget B, and widget B is referenced by page C, only widget B will appear in the `ReferencedBy` list - page C will not be included. This means pages with nested/indirect references will not be invalidated. (See **Dynamic Listing Dependencies** above for the mechanism that handles ancestor listing pages, which is a separate concern.)