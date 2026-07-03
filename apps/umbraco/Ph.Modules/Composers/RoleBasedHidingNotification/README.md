# Role-Based Hiding Feature

Hide specific fields and content tree nodes from non-admin users in the Umbraco backoffice.

## Overview

This feature allows you to:
- **Hide properties/fields** from non-admin users when editing content
- **Hide content tree nodes** from non-admin users in the content tree
- **Define admin groups** that bypass all hiding rules

All configuration is done via `appsettings.json` under `PhCreative:RoleBasedHiding`.

## Configuration

Add the following section to your `appsettings.json` under `PhCreative`:

```json
{
  "PhCreative": {
    "RoleBasedHiding": {
      "AdminGroups": ["admin"],
      "HiddenProperties": [],
      "HiddenNodeIds": [],
      "HiddenDocTypeAliases": []
    }
  }
}
```

### Configuration Options

| Property | Type | Description |
|----------|------|-------------|
| `AdminGroups` | `string[]` | User group aliases that can see all fields/nodes. Users in these groups bypass all hiding rules. |
| `HiddenProperties` | `string[]` | Properties to hide from non-admin users. Format: `"docTypeAlias:propertyAlias"` or `"*:propertyAlias"` |
| `HiddenNodeIds` | `int[]` | Content node IDs to hide from the content tree |
| `HiddenDocTypeAliases` | `string[]` | Document type aliases - all nodes of these types will be hidden |

## Usage Examples

### Hide a Property on All Document Types

Use the wildcard `*` to hide a property across all document types:

```json
"HiddenProperties": ["*:footerSeoTextLabel"]
```

This hides the `footerSeoTextLabel` property on every document type.

### Hide a Property on a Specific Document Type

Specify the document type alias to target a specific type:

```json
"HiddenProperties": ["siteSettings:footerPoweredBy", "blogPost:internalNotes"]
```

This hides:
- `footerPoweredBy` only on `siteSettings` document type
- `internalNotes` only on `blogPost` document type

### Hide Content Nodes by ID

Hide specific nodes by their content ID:

```json
"HiddenNodeIds": [1050, 1051, 1052]
```

### Hide All Nodes of a Document Type

Hide all nodes that use specific document types:

```json
"HiddenDocTypeAliases": ["itemFolderLinks", "adminSettings"]
```

### Define Multiple Admin Groups

Allow multiple user groups to see everything:

```json
"AdminGroups": ["admin", "superAdmins", "contentManagers"]
```

### Complete Example

```json
"RoleBasedHiding": {
  "AdminGroups": ["admin", "superAdmins"],
  "HiddenProperties": [
    "*:footerSeoTextLabel",
    "siteSettings:footerPoweredBy",
    "blogPost:internalNotes"
  ],
  "HiddenNodeIds": [1050],
  "HiddenDocTypeAliases": ["itemFolderLinks", "sensitiveConfig"]
}
```

## How It Works

### Property Hiding

When a user opens a content node in the backoffice:

1. The system checks if the user belongs to any group in `AdminGroups`
2. If not an admin, properties matching `HiddenProperties` patterns are removed from the editor
3. Properties are filtered by matching:
   - `*:propertyAlias` - matches the property alias on ANY document type
   - `docType:propertyAlias` - matches only on the specified document type

### Node Hiding

When the content tree is rendered:

1. The system checks if the user belongs to any group in `AdminGroups`
2. If not an admin, nodes are filtered based on:
   - Node ID matching any value in `HiddenNodeIds`
   - Node's document type matching any alias in `HiddenDocTypeAliases`

## Important Notes

- **UI Only**: This feature only hides fields/nodes from the UI. It does not provide security-level access control. Data can still be accessed via API.
- **Case Insensitive**: All alias matching is case-insensitive.

## Files

| File | Description |
|------|-------------|
| `Ph.BasePackage/Configuration/RoleBasedHidingConfig.cs` | Configuration class |
| `Ph.Modules/Composers/RoleBasedHidingNotification/RoleBasedHidingHelper.cs` | Shared helper methods |
| `Ph.Modules/Composers/RoleBasedHidingNotification/OnHidePropertiesForNonAdmin.cs` | Property hiding handler |
| `Ph.Modules/Composers/RoleBasedHidingNotification/OnHideTreeNodesForNonAdmin.cs` | Tree node hiding handler |
| `Ph.Modules/Composers/RegisterComposers.cs` | DI registration |

