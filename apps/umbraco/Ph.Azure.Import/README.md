# Ph.Azure.Import

These are all the default and base classes that run the import into **Azure Search**. For most cases you should never have to modify this. Instead, inherit from them and override them where needed in the `Ph.Import.Ats` project.

Note: All the common interfaces and base classes are defined in `Ph.Import.Core` - most of the classes here inherit from these or implement them.

## Services

`AzureDataRepositoryService`

This service deals with low-level retrieving, inserting, updating and deleting content in the Azure Search Index.

`AzureImportService`

This kicks off the import into Azure. It is the base service for importing jobs into Azure Index from an external data source.

It also calls any other import related tasks, such as generating XML sitemap, clearing caches etc.

`AzureJobUrlGenerator`

Generates the "friendly" URLs for the jobs - one for each culture. It requires the job board for each required culture to be published and have the hostname for the language mapped to it's home page.

`AzureLookupGenerationServiceBase`

This is used to generate the look-ups (used in search filters) - such as teams, locations etc. - on disk as JSON files. This is a default implementation. However, you can override this in the `Ph.Import` implementation. In most cases you shouldn't modify this - override instead.

`AzureMaintenanceDashboardService`

Used to provide functions for the Azure Search maintenance dashboard within the Vacancies section.

`AzureJobCacheManagementService`

This is used to manage the cache folders where individual jobs are cached after being retrieved from the Azure Index. It works in conjunction with the JobBoard disk cache service in `Ph.JobsBoard` / `Ph.JobsBoard.Azure`. This service is used to create the cache folders and clear out the cache.

`AzureManagementServiceBase`

This service deals with synchronising content between the ATS and the Azure Search Index. 

It helps create the mapping that lists all the jobs that need creating, updating and indexing.

It can also create and update Azure content from this mapping by passing the data into the `AzureDataService`.

`AzureSiteMapXmlService`

This service builds the `Sitemap.xml` file for search engines, by combining the Umbraco pages and the Azure jobs.

`AzureVacanciesDashboardService`

This retrieves vacancies for the Vacancies dashboard.

## ImportConfig

This is the "base" configuration class that is read from the `PhCreative:Import` section of `appSettings.json`. It contains the default values, but you can override these by adding new values in the `appSettings.json` file. 

**Don't change the defaults, override.**

## Further Information

For more info on the Import and Azure Search see the documentation in Confluence:

https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/97746981/Job+Import+Azure+Search


