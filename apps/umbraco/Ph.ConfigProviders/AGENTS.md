# AGENTS.md – Ph.ConfigProviders

Custom .NET configuration provider that reads encrypted settings from SQL and exposes a back-office UI to manage them across environments.

Supplements (does not replace) `appsettings.json` — intended for secrets only.

Docs: [.NET Configuration Providers](https://learn.microsoft.com/en-us/dotnet/core/extensions/configuration-providers) | [Umbraco sections](https://docs.umbraco.com/umbraco-cms/13.latest/fundamentals/backoffice/sections)

## Key Conventions

- Keys use colon-separated paths matching `appsettings.json` structure (e.g. `Umbraco:CMS:Global:Smtp:Password`)
- Encryption key is read from the `HappyDance_ConfigKey` environment variable — never hardcoded
- `<db>` in `appsettings.json` is a human-readable placeholder only; it has no functional effect
- Startup order in `Program.cs` matters: DB connection string → DB config source → `appsettings.Local.json` (local values override DB)
- Configuration precedence (lowest → highest in Production): `appsettings.json` → `appsettings.Production.json` → env vars → DB Global (`A`) → DB Production (`P`) → `appsettings.Local.json` → personal override file. DB values beat `appsettings.*.json` and env vars; env-specific DB rows (`P`/`S`/`D`) beat Global (`A`); rows for environments other than the running one are ignored. There is no UAT env code — UAT must run as `Staging` (`S`) to pick up env-specific rows. See README for the full table.
- Primary path for applying changed settings is **stopping the app** (triggers restart and config reload), not the reload endpoint
- Encryption is via `SimpleEncryption` in `Ph.BasePackage.Helpers`
- Text secrets use `ValueType = 'Text'` and are loaded into `IConfiguration`
- File secrets use `ValueType = 'File'`, are stored in encrypted `BinaryValue`, and are not loaded into `IConfiguration`
- File consumers should use `IDatabaseFileSettingsService` from `Ph.BasePackage.Configuration`

## Key Components

| Component | Purpose |
|---|---|
| `DatabaseConfigurationSource/Provider.cs` | Wires provider into `IConfiguration` |
| `DatabaseSettingsService.cs` | ADO.NET CRUD; merges global (`A`) with env-specific settings; decrypts text and binary values |
| `EditConfigApiController.cs` | Admin-only back-office API (list, create, edit, delete, file upload/download, reload, import, stop app, env vars) |
| `ConfigSection.cs` / `ConfigTreeController.cs` | Registers custom Umbraco section and tree |
| `Ph.App_Plugins/wwwroot/PhConfig/` | AngularJS UI — list, create, upload file secret, edit, import, environment views |

## Database Table: `hdAppSettings`

| Column | Type | Notes |
|---|---|---|
| `Id` | `nvarchar(255)` | Config key (colon-separated path) — PK |
| `Env` | `char(1)` | `A` = all, `P` = Production, `S` = Staging, `D` = Development — PK |
| `Value` | `nvarchar(2048)` | Encrypted text value for `ValueType = 'Text'` |
| `Updated` | `datetime` | Auto-set |
| `UserId` | `int` | |
| `Deletable` | `bit` | |
| `ValueType` | `nvarchar(16)` | `Text` or `File` |
| `BinaryValue` | `varbinary(max)` | Encrypted file bytes for `ValueType = 'File'` |
| `FileName` | `nvarchar(255)` | Original uploaded file name |
| `ContentType` | `nvarchar(255)` | Optional browser-provided MIME type; can be null for files such as PEM certificates |
| `ContentLength` | `bigint` | Original byte length |
| `Sha256Hash` | `char(64)` | SHA-256 of the decrypted/original bytes for byte-identity validation |

Manual SQL Server schema changes live in `Database/`. For file-secret support, run `Database/001_AddBinaryFileSettings.sql` against the target database.

## UI Behaviour

- Three root nodes: global settings, environment variables, help
- Encryption key stored in `sessionStorage`; required to reveal a secret value
- **Add New Setting** creates encrypted text settings
- **Upload File Secret** creates encrypted file settings; file content is transported to the API as Base64 JSON and stored as encrypted bytes
- File edit views show metadata and allow replacing the file, but do not reveal raw content
- Bulk import accepts an `appsettings.json`-style JSON fragment and maps it to individual text rows only

## Registration

Provider is registered in `Program.cs` in `Ph.Umbraco.Web`.
