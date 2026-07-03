# Enhanced Link Picker

A custom Umbraco 13 data type: a link picker (like the built-in Multi Url Picker)
where each link also carries configurable extra **fields** (currently a single
`dropdown` type, used for **Button Type**). The link + its fields are surfaced in
the headless Content API, with the recognised fields exposed as **typed,
Swagger-visible** properties on `LinkItem`.

- **Editor alias:** `Ph.EnhancedLinkPicker`
- **Recognised typed field:** `buttonType` → `LinkItem.ButtonType`

---

## Where everything lives

| Concern | Location |
|---|---|
| Back-office editor (AngularJS) | `Ph.App_Plugins/wwwroot/Ph.EnhancedLinkPicker/` |
| Model + resolver + converter (this folder) | `Ph.BasePackage/Converters/EnhancedLinkPicker/` |
| DI registration of the resolver | `Ph.BasePackage/BasePackageComposer.cs` |
| Content API mapping (model → DTO) | `Ph.ContentApi/Processing/Processors/EnhancedLinkValueProcessor.cs` |
| API output contract | `Ph.ContentApi.Contracts/Models/LinkItem.cs` (`ButtonType`) |
| Processor registration | `Ph.ContentApi/Configuration/ServiceRegistration.cs` |
| Swagger schema mapping (`EnhancedLink` → `LinkItem`) | `Ph.ContentApi/Filters/BlockTypesDocumentFilter.cs` |
| Data type instance | Created/configured in the back office (**Settings → Data Types → Enhanced Link Picker**). The uSync source is **not** committed to the repo. |
| Example consumers (typed models) | `Ph.Modules/Blocks/Elements/Feature.cs`, `Ph.Modules/Blocks/RichTextBlock.cs` |

### Data flow
```
Editor (App_Plugins)  →  stored JSON  →  EnhancedLinkResolver  →  EnhancedLink
   stores fields.buttonType                (Ph.BasePackage)        { Link, Fields }
                                                                        │
typed model (Feature/RichTextBlock) reads EnhancedLink  ◄──────────────┘
                                                                        │
EnhancedLinkValueProcessor (Ph.ContentApi) maps EnhancedLink → LinkItem │
   item.ButtonType = Fields["buttonType"]                               ▼
                                                            API JSON: { ...link..., "buttonType": "primary" }
```

### Stored JSON shape (one entry per link)
```json
[
  { "name": "Apply", "target": "_self", "udi": null, "url": "/apply", "queryString": null,
    "fields": { "buttonType": "primary" } }
]
```
> **Why a processor and not the converter?** The converter lives in
> `Ph.BasePackage`, but `LinkItem` lives in `Ph.ContentApi.Contracts`, which
> *depends on* `Ph.BasePackage`. The converter therefore cannot reference
> `LinkItem` (it would be a circular dependency). `EnhancedLinkValueProcessor`
> (in `Ph.ContentApi`, which references both) is the bridge — same pattern as the
> built-in `LinkValueProcessor` for plain links.

---

## How to change the DATA TYPE (no code)

Configure in **Settings → Data Types → Enhanced Link Picker**. (uSync source files
are not committed to this repo, so create/configure the data type in the back office.)
Config keys:

| Key | Meaning |
|---|---|
| `fields` | The list of field definitions (see below). |
| `minNumber` / `maxNumber` | Link count limits. **`maxNumber: 1` makes it a single link** (see "single vs collection"). `0` = unlimited. |
| `overlaySize` | `small` / `medium` / `large` — passed to the link-picker overlay. |
| `hideAnchor` | Hide the anchor/query-string field in the link overlay. |
| `ignoreUserStartNodes` | Passed to the link-picker overlay. |

Each entry in `fields`:

| Attribute | Meaning |
|---|---|
| `key` | Storage key (e.g. `buttonType`). Must be unique and **not a reserved key** (below). |
| `label` | Label shown in the editor. |
| `type` | Field type. Only `dropdown` is implemented. |
| `options` | For `dropdown`: list of `{ "value": "...", "label": "..." }`. |
| `required` | Editor flags the row invalid until set. |
| `default` | Value preselected on new rows. |

**Reserved field keys** (would collide with `LinkItem`'s own properties — the
prevalue editor warns, and the resolver/processor skip them):
`route`, `queryString`, `title`, `target`, `destinationId`, `destinationType`, `linkType`.

**Changing the Button Type options** (e.g. Primary / Secondary / Tertiary): edit
the `buttonType` field's `options` list in the data type config. No code change.

---

## What's needed in CODE to change

### 1. Expose another field as a typed, Swagger-visible property
e.g. add `buttonColor`:

1. **Data type:** add a `dropdown` field with `key: "buttonColor"` (config only).
2. **`LinkItem.cs`** — add the typed property:
   ```csharp
   [System.Text.Json.Serialization.JsonIgnore(
       Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
   public string? ButtonColor { get; set; }
   ```
3. **`EnhancedLinkValueProcessor.cs`** — map it (mirror `ButtonType`):
   ```csharp
   item.ButtonColor = GetField(enhancedLink, "buttonColor");
   ```
   (generalise the existing `GetButtonType` into a `GetField(enhancedLink, key)` helper.)

That's it — `EnhancedLink.Fields` already carries every configured field; only the
**typed output** needs the two lines above. (If you don't need it typed/in Swagger,
you don't need any code — it's just in `Fields`.)

### 2. Add a new field *type* (e.g. text, multi-checkbox)
The field-type handling is a small registry, so this is additive:

1. **`enhanced-link-picker.controller.js`** — add an entry to the `fieldTypes`
   map (`edit` / `display` / `hasValue`), plus a control/overlay if the type needs
   one. The row loop is type-agnostic and needs no change.
2. **`fields.prevalue.controller.js`** — add the new type to `vm.fieldTypes` so it
   can be chosen in the data type config.
3. **C#:** `EnhancedLink.Fields` is `Dictionary<string, object?>`, so a non-string
   value (e.g. an array for multi-checkbox) is already representable. The resolver
   copies values generically. **Caveat:** `EnhancedLinkResolver` uses
   `JToken.ToObject<object?>()`, which is clean for strings; a non-primitive value
   (array/object) needs CLR normalisation there before it reaches System.Text.Json
   (see the comment in `EnhancedLinkResolver.cs`).

### 3. Use the data type on a new block / document type
1. In Umbraco, add a property to the doctype using the **Enhanced Link Picker** data type.
2. In the typed model (`Ph.Modules`), read it — see `Feature.cs` / `RichTextBlock.cs`:
   ```csharp
   // single link (data type maxNumber == 1):
   this.Link = content.Value<EnhancedLink>("link");
   // ...
   public EnhancedLink? Link { get; private set; }
   ```
   The processor + Swagger mapping handle `EnhancedLink → LinkItem` automatically —
   no further wiring needed.

### 4. Rename the editor alias
Change both in lock-step: the manifest `alias`
(`Ph.App_Plugins/.../package.manifest`) and the converter
`EnhancedLinkPickerConverter.EditorAlias` const. Then re-point the data type's
editor alias in the back office (Settings → Data Types).

---

## Single vs collection (important)

`EnhancedLinkPickerConverter` returns a **single `EnhancedLink`** when the data
type's `maxNumber == 1`, otherwise `IEnumerable<EnhancedLink>` (it reads
`maxNumber` from the data type configuration). Match the model accordingly:

- `maxNumber == 1` → model reads `content.Value<EnhancedLink>("link")`.
- otherwise → model reads `content.Value<IEnumerable<EnhancedLink>>("link")`.

If a single-link property returns `null` in the API, the usual cause is the data
type's **Maximum number of links is not 1** (so the converter returns a collection
and `Value<EnhancedLink>` can't bind). Set it to `1`.

---

## Tests

`Ph.ContentApi.Tests`: `EnhancedLinkResolverTests`, `EnhancedLinkPickerConverterTests`,
`EnhancedLinkValueProcessorTests`, `LinkItemSerializationTests`.

Run the focused suite with:
`dotnet run --project apps/umbraco/Ph.ContentApi.Tests/Ph.ContentApi.Tests.csproj -- --filter "FullyQualifiedName~EnhancedLink"`

> Note (transient, environment-specific): on a machine where `dotnet test` fails to
> launch the MSTest test host (observed with a .NET 10 SDK installed alongside the
> net8.0 target), use the `dotnet run` form above. If `dotnet test` works for you, prefer it.
