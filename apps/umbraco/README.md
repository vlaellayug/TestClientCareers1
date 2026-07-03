# Happydance Umbraco Backend

ASP.NET Core / Umbraco 13 backend for the Happydance careers site.

The solution provides a headless Content API, typed Umbraco content models, job search and application support, ATS import, provider-specific job search integrations, and Umbraco back-office extensions.

## Project Boundaries

| Project | Purpose |
|---|---|
| `Ph.Umbraco.Web` | Host application and composition entry point |
| `Ph.Modules` | Shared Umbraco content models, blocks, generic page models, and cross-site content helpers |
| `Ph.ContentApi.Contracts` | Shared Content API attributes, DTOs, base types, route constants, and lightweight helpers |
| `Ph.Jobs.Contracts` | Shared job search models and constants consumed by provider-neutral and provider-specific job projects |
| `Ph.ContentApi` | Content API implementation: controllers, Swagger, preview, serialization pipeline, value processors, and API services |
| `Ph.JobsBoard` | Provider-neutral JobBoard feature: content models, blocks, render controllers, search contracts, facets, API models, and common services |
| `Ph.JobsBoard.Azure` | Azure AI Search implementation for JobBoard |
| `Ph.JobsBoard.Gts` | Google Talent Solutions implementation for JobBoard |
| `Ph.Import.Core` / `Ph.Import.Ats` / `Ph.Ats.*` | ATS import pipeline and provider adapters |
| `Ph.JobAlerts` | Job alert storage and scheduled sending |
| `Ph.App_Plugins` / `Ph.Dashboards` | Umbraco back-office extensions |

## Dependency Direction

Prefer dependencies that flow from host/composition to features, then to shared contracts:

```text
Ph.Umbraco.Web -> feature projects -> shared/core projects
Ph.ContentApi -> Ph.JobsBoard
Ph.Azure.Search -> Ph.Jobs.Contracts
Ph.JobsBoard.Azure -> Ph.JobsBoard
Ph.JobsBoard.Gts -> Ph.JobsBoard
```

Avoid feature projects depending back on `Ph.Umbraco.Web` or on provider implementations. `Ph.Modules` should stay mostly provider-neutral and should not regain Content API or JobBoard implementation code.

## Build

```powershell
dotnet restore Base-Backend.sln --locked-mode
dotnet build Base-Backend.sln --no-restore
```

For local inner-loop work, prefer building the smallest project or test project that covers the change before rebuilding the full solution:

```powershell
dotnet build Ph.Umbraco.Web\Ph.Umbraco.Web.csproj --no-restore /p:UseAppHost=false
dotnet build Ph.ContentApi.Tests\Ph.ContentApi.Tests.csproj --no-restore /p:UseAppHost=false
dotnet build Ph.JobsBoard.Tests\Ph.JobsBoard.Tests.csproj --no-restore /p:UseAppHost=false
dotnet build Ph.EasyApply.Tests\Ph.EasyApply.Tests.csproj --no-restore /p:UseAppHost=false
dotnet build Ph.Import.Tests\Ph.Import.Tests.csproj --no-restore /p:UseAppHost=false
```

Use the full solution build as the final local verification step when changing shared projects such as `Ph.BasePackage`, `Ph.Modules`, `Ph.Rest`, `Ph.SignalR`, provider composition, or host startup.

Run targeted tests from the relevant test project when changing behavior.

## Build Efficiency Notes

`RuntimeIdentifier` is scoped to `Ph.Umbraco.Web` so library projects do not perform runtime-specific restore/build work during ordinary local builds. Set `MyRuntimeIdentifier` when the web host needs a RID-specific build or publish.

Keep host project references explicit for assemblies that provide Umbraco composers, provider selection, startup services, or direct `Program.cs` APIs. Avoid adding direct `Ph.Umbraco.Web` references to shared implementation projects when they are already pulled in transitively and do not participate in host composition.
