# Ph.Import.Core

This contains all the common interfaces and base classes that are used to define an import service that can retrieve jobs from an external API and then "push" them to a search or storage service.

It defines all the common methods that can pull, compare, update and then store content.

Generally you don't reference these directly; rather the two main search integrations we have built - `Ph.Azure.Import` and `Ph.Gts.Import` - are built on top of these abstractions.

## Interfaces

These are the main interfaces we have defined:

### IImportRunner

This is the main interface that runs the import process. It is responsible for orchestrating the entire import flow, including fetching new content, comparing it with existing content, and updating the search or storage service. Which runner is used depends on the import config.

### ICacheManagementService

This defines the methods that are used to cache content from the search service (eg. jobs) on disk. This allows us to pull the job from disk rather than from the search API.

### IContentManagementService

This is used to perform the standard CRUD operations in the Search service, such as adding or updating content.

### IContentMapperService

This maps content from the imported content model to our own content models.

### IDashboardContentService

This is used to pull and query job content that is shown in the Vacancies dashboard.

### IDashboardMaintenanceService

This is used to run services that are used in the Maintenance dashboard.

### IDataRepositoryService

The service responsible for updating, fetching and deleting jobs from the underlying storage service (eg. Azure Index or GTS).

### IExternalDataService

Service to return content from the external data service, such as an ATS.

### IHtmlCleaner

Service to clean-up HTML that is fetched from an external system, such as an ATS.

### IImportService

Runs the import and performs all the tasks associated with the import.

### ILocationMapperService

Service that can map location data from one form to another. For instance, it can map US state codes to their full name.

### ILookupGenerationService

Service that generates the JSON lookups from the jobs we have imported. These power the search filters.

### ISiteMapXmlService

Service that generates the XML sitemap from both the Umbraco content and the local job content.

### IUrlGenerator

Service for generating URLs for custom content, such as the jobs.

## Other

### INewContent

This interface represents any new content (typically jobs) that come from an ATS. Every ATS model should implement this simple interface. It requires the job to have an **Identifier** and a **Title**.

### ContentEqualityComparer

Used to compare two pieces of new content to determine whether they are the same. This allows us to perform LINQ comparison operations on content. It implements `IEqualityComparer<INewContent>`.

### ImportConfig

Used to hold configuration values read from the `Import` section in `appSettings.json`.

| Setting | Default | Purpose |
|---|---|---|
| `AtsProvider` | `None` | Configured ATS provider name. |
| `IndexProvider` | `AzureSearch` | Search/index backend, such as Azure Search or GTS. |
| `DataSourceName` | `Default Datasource Name` | Friendly source name used in logs and dashboard messages. |
| `LogFileDirectory` | `Logs/` | Relative directory for import log files. |
| `LogFileJsonName` | `importLog.json` | Import log JSON filename. |
| `ErrorEmailAddress` | `bed@happydance.ltd` | Email address for import error notifications. |
| `LookUpDirectory` | `Lookups/` | Relative directory for generated lookup JSON files. |
| `JobCacheDirectory` | `JobCache/` | Relative directory for cached job detail files. |
| `IdUrlPosition` | `3` | 1-based URL segment position used to extract a job ID. |
| `RunKey` | empty string | Per-site import run key. |
| `ImportContentType` | `job` | Friendly content type name used in import messages. |
| `LookupCacheKeyPrefix` | `Ph.LookUps.` | Cache key prefix for lookup data. |
| `MinExpectedJobs` | `1` | Minimum external jobs expected before the import treats the response as unsafe. |
| `AllowZeroJobs` | `false` | Allows zero-job responses when no external errors are reported. |
| `MaxLogRetentionDays` | `30` | Number of days to retain import log rows. |
| `CheckForDuplicateJobs` | `false` | De-duplicates incoming jobs by identifier before diffing. |
| `EnableFastImport` | `true` | Allows summary-based fast imports for providers that support them. |
| `FullRefreshInterval` | `1 day` | Scheduled imports older than this window automatically run the full detail-fetch path. |
| `FullRefreshHourOfDay` | `null` | Optional server-local hour for a daily full refresh window. |
| `MaxDeletePercentageThreshold` | `25` | Aborts imports that would delete more than this percentage of indexed jobs. Set `null` to disable. |
| `MaxDeleteAbsoluteFloor` | `10` | Skips the percentage delete cap for very small indexes. |

For ATS providers that support the two-pass fast import path (currently Ashby), set `Import:EnableFastImport` to control whether the summary-based shortcut is allowed:

- `true` (default): eligible providers may use Fast mode, comparing summary `updatedAt` values before fetching full details.
- `false`: always fetch full job details and then hash-compare, even if the ATS implements `IExternalDataWithSignals<T>`.

This is an operational kill switch. It does not force rewrites; unchanged jobs still skip writes through the normal hash comparison.

# Documentation

https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/97746981/Job+Import+Azure+Search

