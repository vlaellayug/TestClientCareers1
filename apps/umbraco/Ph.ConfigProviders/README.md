# Ph.ConfigProviders

This project is used to create a custom [.NET Configuration Provider](https://learn.microsoft.com/en-us/dotnet/core/extensions/configuration-providers) that reads settings from the database and provides an interface within Umbraco to add, edit and delete these across multiple environments. Text settings work in the same way as `appsettings.json`.

For enhanced security the database provider encrypts all the values it stores. It supports both normal text secrets and small binary file secrets such as certificates.

## Text and File Secrets

Text secrets are stored as encrypted strings in the `Value` column and are loaded into .NET configuration when `ValueType = 'Text'`.

File secrets are uploaded through the PhConfig back-office UI, encrypted as bytes, and stored in `BinaryValue` when `ValueType = 'File'`. File secrets are deliberately not loaded into `IConfiguration`; consuming code should request them through `IDatabaseFileSettingsService` from `Ph.BasePackage.Configuration`.

File rows store display and integrity metadata alongside the encrypted bytes:

- `FileName`
- `ContentType` (may be null when the browser does not provide one, which is common for PEM files)
- `ContentLength`
- `Sha256Hash`

The SHA-256 hash is calculated from the original decrypted bytes and is validated on retrieval to prove the file has round-tripped byte-identically.

The SQL Server schema update is a manual script:

```text
Ph.ConfigProviders/Database/001_AddBinaryFileSettings.sql
```

Run this against the target database before uploading file secrets.

### Reading a File Secret

File secrets are resolved with the same global/environment precedence as text settings. Inject `IDatabaseFileSettingsService` and request the configured key (in the example the key is `SuccessFactors:OAuth:CertificatePem`):

```csharp
using Ph.BasePackage.Configuration;

public sealed class CertificateConsumer
{
    private readonly IDatabaseFileSettingsService _fileSettingsService;

    public CertificateConsumer(IDatabaseFileSettingsService fileSettingsService)
    {
        _fileSettingsService = fileSettingsService;
    }

    public async Task<byte[]> GetCertificatePemAsync(CancellationToken cancellationToken)
    {
        var file = await _fileSettingsService.GetCurrentFileAsync(
            "SuccessFactors:OAuth:CertificatePem",
            cancellationToken);

        if (file == null)
        {
            throw new InvalidOperationException("Certificate file setting was not found.");
        }

        return file.Content;
    }
}
```

The returned `Content` bytes are decrypted and SHA-256 validated before they are returned.

**Note:** The key can be any unique string, it doesn't need to be a path.

## Configuration Precedence

The DB provider is a single `IConfiguration` source that internally merges the **Global** (`A`) rows with the rows for the **current** environment (`P`, `S` or `D`), with the env-specific value winning. Only the `A` rows plus the rows matching the running `ASPNETCORE_ENVIRONMENT` are ever loaded — rows for other environments are ignored by that instance.

There is no separate UAT environment code. If UAT runs as `Staging`, it uses `S`; if it runs under any other environment name whose first letter isn't `P`, `S` or `D`, no env-specific rows will match and only `A` will load.

The DB provider is registered in `Ph.Umbraco.Web/Program.cs` *after* the default `appsettings.*.json` sources but *before* `appsettings.Local.json` and the optional personal override file. The net precedence in **Production** (lowest → highest, last one wins) is:

| # | Source | Notes |
|---|---|---|
| 1 | `appsettings.json` | Built-in default |
| 2 | `appsettings.Production.json` | Built-in env-specific |
| 3 | User secrets | Development only |
| 4 | Environment variables | Built-in |
| 5 | Command-line args | Built-in |
| 6 | **DB provider — Global (`A`)** | Loaded as part of the DB source |
| 7 | **DB provider — Production (`P`)** | Overrides `A` inside the DB source |
| 8 | `appsettings.Local.json` | Not normally deployed |
| 9 | Personal override file (`APPSETTINGS_OVERRIDE_FILE`) | Not normally deployed |

Per-environment view of what the DB layer loads:

| Running env | DB rows loaded | DB rows ignored |
|---|---|---|
| Development | `A` + `D` | `P`, `S` |
| Staging (UAT) | `A` + `S` | `P`, `D` |
| Production | `A` + `P` | `S`, `D` |

**Implications**

- A DB value (Global or env-specific) beats anything in `appsettings.Production.json` or environment variables.
- A `P` row beats an `A` row for the same key.
- Rows stored against an environment that isn't currently running have no effect.
- The current single-source design cannot express "JSON file beats Global but loses to Production" — that would require splitting the registration into two sources with the JSON file inserted between them.

## Accessing in Umbraco

The settings are available via a new section called `App Settings` in Umbraco.

Use **Add New Setting** for text secrets and **Upload File Secret** for binary files. Existing file secrets can be replaced from the edit view; the raw binary content is not shown in a textarea.

## Setting Environment Variables

Because we need to connect to the database to retrieve values then we can't store the database connection string in here. Therefore we need to store it in a different environment. We also need to create an encryption key which is used when encrypting and decrypting the values that are stored. Again, this needs to be stored outside of the database.

### Creating The Encryption Key
```
setx HappyDance_ConfigKey "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx" /M
```

* https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/setx

See the **Development** vault in *One Password* for the value to use.

### Adding the Database Connection String

The simplest way to do this locally is to add the connection string to an `appsettings.Local.json` file in `Ph.Umbraco.Web`.

This would look something like this:

```json
{
  "$schema": "./appsettings-schema.json",
  "ConnectionStrings": {
    "umbracoDbDSN": "Server=xxxxxxx.phusetechnology.dev;Database=xxxxxxxx;User Id=XXXX;Password=xxxxxxxxxx;TrustServerCertificate=True"
  }
}
```

Alternatively, when running via IIS, you can set an environment variable for an application pool:
```
C:\Windows\System32\inetsrv\appcmd.exe set config -section:system.applicationHost/applicationPools /+"[name='jobboard.phusetechnology.dev v4.0 (Integrated)'].environmentVariables.[name='ConnectionStrings:umbracoDbDSN',value='Server=xxxxx.phusetechnology.dev;Database=xxxxxxxx;User Id=xxxxxx;Password=xxxxxx;TrustServerCertificate=True']" /commit:apphost
```

Change the application pool name to the one used by the website the site is running under.

* https://learn.microsoft.com/en-us/iis/configuration/system.applicationHost/applicationPools/add/environmentVariables/

## Documentation

https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/93552666/Configuration+and+Secrets
