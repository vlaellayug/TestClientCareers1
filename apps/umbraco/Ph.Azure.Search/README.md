# Ph.Azure.Search

This exposes the services used to perform searches against the Azure Search Index.

It uses the `Azure.Search.Documents` SDK.

It provides asynchronous search methods.

There is also a more specific `AzureJobSearchService` in `Ph.JobsBoard.Azure` for building complex job search queries against the job index.

## Services

### AzureSearchService

This is the main search service which uses the SDK. It has methods for searching jobs and retrieving jobs by ID.

### AzureSearchRestService

This is used to fire off REST requests to Azure Search. It is used when the SDK cannot be called - for instance, when methods are in preview.

### FilterBuilder

The `ISearchFilterBuilder` interface can be used to build up filter queries.

See the `AzureJobSearchService` for examples e.g.

```csharp
    filter
        .AppendNestedList(nameof(AzureJobResult.Teams), nameof(JobTeam.Name), criteria.Team)
    .And()
        .AppendNestedList(nameof(AzureJobResult.Teams), nameof(JobTeam.SubTeam), criteria.SubTeam)
    .And()
        .AppendList(nameof(AzureJobResult.ContractType), criteria.ContractType)
    .And()
        .AppendList(nameof(AzureJobResult.EmploymentType), criteria.EmploymentType)
    .And()
        .AppendList(nameof(AzureJobResult.WorkPattern), criteria.WorkPattern)
    .And()
        .AppendList(nameof(AzureJobResult.Company), criteria.Company)
    .And()
        .AppendList(nameof(AzureJobResult.ExperienceLevel), criteria.ExperienceLevel)
    .And()
        .AppendList(nameof(AzureJobResult.Division), criteria.Division)
    .And()
        .AppendBoolean(nameof(AzureJobResult.Remote), criteria.Remote);
```

### IndexManagementService       

This contains methods for retrieving information about creating, updating and retrieving information on the Azure index. This is used to create new indexes; batch update jobs, delete jobs etc.

## Models

See [Ph.Jobs.Contracts](../Ph.Jobs.Contracts/README.md) for models / DTOs.

## Tests

There are tests in `Ph.AzureSearch.Tests`.

## Config

Configure connections in `appSettings.json` under the `AzureSearch` section.

### Our Documentation

https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/94404632/Azure+Search

### Additional Documentation

Docs: https://learn.microsoft.com/en-us/azure/search/

Filters: https://learn.microsoft.com/en-us/azure/search/search-filters

SDK: https://docs.microsoft.com/en-us/azure/search/search-howto-dotnet-sdk

.NET: https://docs.microsoft.com/en-us/dotnet/api/overview/azure/search.documents-readme

### Preview Features

Currently we are using the Beta library as it has features we use such as `moreLikeThis` (for related documents) and `speller` (for correcting spelling mistakes).

https://learn.microsoft.com/en-us/azure/search/search-api-preview

