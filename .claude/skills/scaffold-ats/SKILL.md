---
name: scaffold-ats
description: Scaffold a new ATS integration for the Happydance Umbraco backend. Creates the Ph.Ats.{Name} project, the Ph.Import.Ats/{Name} composer folder, the IOptions config class, an appsettings.Local.json stub, and (optionally) the full Easy Apply path — provider adapter, form builder, submission mapper, form source, page model, ApplicationFormProvider enum entry, ApplyPageHelper alias, and IApplyPageProvider registration. Use when the user says things like "scaffold a new ATS", "add a new ATS integration", "create ATS X", or "/scaffold-ats Acme".
---

# Scaffold ATS Integration

This skill scaffolds a new ATS integration following the patterns established by the existing integrations (`Greenhouse`, `SuccessFactors`, `WorkdayDirect`, `Lever`, `SmartRecruiters`). Greenhouse is the canonical reference for the basic shape (or any other ATS project if Greenhouse is missing); Easy Apply follows the pattern shared by Greenhouse / WorkdayDirect / SuccessFactors.

## Authoritative references in the repo

Read these before scaffolding (they are the source of truth — do not invent shapes):

- `apps/umbraco/Ph.Import.Ats/AGENTS.md` — explains the reflection-driven composer model and lists the six interfaces a new ATS must implement. **Confirms that ATS-specific EasyApply services are registered in the `{Ats}Composer` here, not in `Ph.EasyApply`.**
- `apps/umbraco/Ph.Ats.Greenhouse/AGENTS.md` — the canonical "what goes in an ATS project" reference.
- `apps/umbraco/Ph.EasyApply/AGENTS.md` — Easy Apply boundary rules (note: ATS-specific EasyApply DI MUST live in the matching `Ph.Import.Ats/{Ats}/{Ats}Composer`).
- `apps/umbraco/Ph.Import.Ats/Greenhouse/EasyApply/GreenhouseDirectApplicationFormSource.cs` — Direct form source reference.
- `apps/umbraco/Ph.Import.Ats/WorkdayDirect/EasyApply/WorkdayAzureApplicationFormSource.cs` — Azure form source reference.
- `apps/umbraco/Ph.JobsBoard/Apply/GreenhouseApplicationPage.cs` (and `WorkdayApplicationPage.cs`, `MockApplicationPage.cs`) — page model shape.
- `apps/umbraco/Ph.JobsBoard/Apply/ApplyPageHelper.cs` — alias constants + `TryGetApplyPageAlias` switch.
- `apps/umbraco/Ph.JobsBoard/Apply/IApplyPageProvider.cs`, `ApplyPageProviderBase.cs`, and `RegisterApplicationComposers.cs` - provider-owned apply page dispatch used by `ApplyPageApiController`.
- `apps/umbraco/Ph.JobsBoard/Apply/ApplicationTreeRenderingNotification.cs` — the `ProviderPrefixes` dictionary that gates which application form nodes are shown/hidden in the Umbraco content tree based on `Features.ApplicationFormProvider`.
- `apps/umbraco/Ph.BasePackage/Configuration/ApplicationFormProvider.cs` — the enum.

## Inputs to gather (ask the user)

Before writing any file, ask in **one** consolidated AskUserQuestion call (or a brief numbered list if AskUserQuestion is unavailable):

1. **ATS name** (PascalCase, e.g. `Acme`). Used for project name `Ph.Ats.Acme`, namespace, and the `[AtsProvider("Acme")]` attribute value.
2. **Friendly service name** for `IRestConfig.ServiceName` and config section. Default: same as ATS name.
3. **Auth style for the REST client**:
   - `ApiKey` (like Greenhouse)
   - `BasicAuth`
   - `OAuth` / `OIDC`
   - `Multi` (keyed `ITokenService` registrations like SuccessFactors — only suggest if user mentions multiple auth modes)
   - `None`
4. **Index provider**: `AzureSearch` (default) or `GTS`. Almost always AzureSearch.
5. **Implement Easy Apply?** Yes/No.
6. **If Easy Apply = yes**: form-source style — `Direct` (fetches form data live from the ATS like Greenhouse/SuccessFactors) or `Azure` (reads pre-imported data from the search index, like WorkdayDirect/FakeAts).

If the user gives `/scaffold-ats Acme` with no other args, ask the rest. If they answer "use defaults", apply: AzureSearch, ApiKey auth, Direct form source, no Easy Apply.

The `ApplicationFormProvider` enum value is **always** auto-added when Easy Apply = yes (it must exist for the form provider, page helper, and controller branch to compile). Read the existing enum, find the highest integer value, and append `{Ats} = N+1`. No need to ask the user.

## Files to create

For ATS named `{Ats}` (PascalCase) and section `{Section}` (defaults to `{Ats}`):

### Core ATS integration (always)

#### 1. `apps/umbraco/Ph.Ats.{Ats}/Ph.Ats.{Ats}.csproj`
Use `templates/Ph.Ats.csproj.template`. Always references `Ph.BasePackage`, `Ph.Rest`, `Ph.SignalR`. Reference `Ph.EasyApply.Abstractions` only if Easy Apply = yes.

#### 2. `apps/umbraco/Ph.Ats.{Ats}/{Ats}Config.cs`
Use `templates/Config.cs.template`. Implements `IRestConfig` (and `IApiKeyConfig` if auth = ApiKey). `ConfigSectionName` const = `"{Section}"`.

#### 3. `apps/umbraco/Ph.Ats.{Ats}/HttpRest/{Ats}RestClient.cs`
Use `templates/RestClient.cs.template`. Typed HttpClient deriving from `RestClientBase`. Mirror `JobBoardRestClient` from Greenhouse.

#### 4. `apps/umbraco/Ph.Ats.{Ats}/HttpRest/{Ats}TokenService.cs` (if auth ≠ None)
Use the matching token-service template. For ApiKey, mirror `Ph.Ats.Greenhouse/HttpRest/ApiKeyTokenService.cs`.

#### 5. `apps/umbraco/Ph.Ats.{Ats}/Models/{Ats}Job.cs`
A minimal stub model implementing `INewContent`. Note `INewContent` requires non-nullable `Identifier`, non-nullable `Title`, and `IsDeleted`. Use `templates/Job.cs.template`. Tell the user: "This is a stub — you'll need to fill in the real DTO shape from the ATS's API docs."

#### 6. `apps/umbraco/Ph.Ats.{Ats}/Services/{Ats}JobBoardService.cs`
The main API service. Use `templates/JobBoardService.cs.template`. Implements `I{Ats}JobBoardService`, `IJobJsonService`, `IAtsConfigService`, `IRawAtsResponseService` (mirror the Greenhouse multi-interface pattern). Note: `DataResponse<AtsJob>` does not have `Success`/`ErrorMessage` settable via initializer — use `new DataResponse<AtsJob>()`.

#### 7. `apps/umbraco/Ph.Ats.{Ats}/Services/I{Ats}JobBoardService.cs`
The public interface. Use `templates/IJobBoardService.cs.template`.

#### 8. `apps/umbraco/Ph.Import.Ats/{Ats}/{Ats}Composer.cs`
**This is the critical wiring file.** Use `templates/Composer.cs.template`. Decorated with `[AtsProvider("{Ats}")]` and `[IndexProvider(IndexProviderType.AzureSearch)]` (or GTS). Registers all six pipeline services + HttpClient + config. When Easy Apply is enabled, it ALSO registers the EasyApply services (see step 17). Mirror Greenhouse exactly.

#### 9. `apps/umbraco/Ph.Import.Ats/{Ats}/{Ats}VacancyService.cs`
Implements `IExternalDataService<{Ats}Job>`. Use `templates/VacancyService.cs.template`.

#### 10. `apps/umbraco/Ph.Import.Ats/{Ats}/{Ats}ContentMapperService.cs`
Implements `IContentMapperService<AzureJob, {Ats}Job>`. Use `templates/ContentMapperService.cs.template`. Required usings include `Ph.Import.Core.Services` (for `IUrlGenerator<>`). Map only the bare-minimum fields (Id, Title) and TODO the rest.

#### 11. `apps/umbraco/Ph.Import.Ats/{Ats}/{Ats}ManagementService.cs`
Implements `IContentManagementService<AzureJob, {Ats}Job>`. Use `templates/ManagementService.cs.template`. Most behaviour inherited from `AzureManagementServiceBase<>`.

#### 12. `apps/umbraco/Ph.Import.Ats/{Ats}/{Ats}ImportService.cs`
Sealed generic class deriving from `AzureImportService<N>` (when AzureSearch). Use `templates/ImportService.cs.template`.

#### 13. `apps/umbraco/Ph.Import.Ats/{Ats}/{Ats}LookupGenerationService.cs`
Implements `ILookupGenerationService<AzureJob>`. Use `templates/LookupGenerationService.cs.template`.

#### 14. Solution file
`dotnet sln apps/umbraco/Base-Backend.sln add apps/umbraco/Ph.Ats.{Ats}/Ph.Ats.{Ats}.csproj` from Bash.

#### 15. `apps/umbraco/Ph.Umbraco.Web/appsettings.Local.json`
Add a stub block under `PhCreative` next to the other ATS sections. Use Edit to insert — never overwrite.
```json
"{Section}": {
    "ApiBaseUri": "https://api.example.com/",
    "ApiKey": ""
}
```

#### 16. Reference the new project from `Ph.Import.Ats.csproj`
`dotnet add apps/umbraco/Ph.Import.Ats/Ph.Import.Ats.csproj reference apps/umbraco/Ph.Ats.{Ats}/Ph.Ats.{Ats}.csproj`.

### Easy Apply additional steps (only if Easy Apply = yes)

The Easy Apply path now spans **three projects**:
- ATS-specific provider/builder/mapper live in `Ph.Ats.{Ats}/EasyApply/`.
- The form source lives in `Ph.Import.Ats/{Ats}/EasyApply/`.
- DI registration lives in the existing `{Ats}Composer` from step 8 — NOT in `Ph.EasyApply/Composer.cs` (that boundary rule is enforced by `Ph.EasyApply/AGENTS.md`).
- Page model, helper alias, controller branch, and enum entry are spread across `Ph.JobsBoard`, `Ph.ContentApi`, and `Ph.BasePackage`.

#### 17. Update `{Ats}Composer.Compose(...)` (the file from step 8) with EasyApply DI
Edit the composer to add the four EasyApply registrations and the matching usings. See `templates/EasyApplyComposerBlock.cs.template`. The block is:
```csharp
builder.Services.AddTransient<{Ats}ApplicationFormBuilder>();
builder.Services.AddTransient<{Ats}ApplicationSubmissionMapper>();
builder.Services.AddTransient<IApplicationProviderAdapter, {Ats}ApplicationProviderAdapter>();
builder.Services.AddTransient<IApplicationFormSource, {Ats}{DirectOrAzure}ApplicationFormSource>();
```
With usings:
```csharp
using Ph.Ats.{Ats}.EasyApply;
using Ph.EasyApply.Abstractions.Services;
using Ph.Import.Ats.{Ats}.EasyApply;
```
Do NOT touch `Ph.EasyApply/Composer.cs`. Do NOT add a `Ph.EasyApply.csproj → Ph.Ats.{Ats}` reference.

#### 18. `apps/umbraco/Ph.Ats.{Ats}/EasyApply/{Ats}ApplicationFormBuilder.cs`
Use `templates/ApplicationFormBuilder.cs.template`. Mirrors `GreenhouseApplicationFormBuilder`. Owns assembly of `ApplicationFormResponse` from `ApplicationFormSourceData` + CMS `ApplicationFormContentDto`.

#### 19. `apps/umbraco/Ph.Ats.{Ats}/EasyApply/{Ats}ApplicationSubmissionMapper.cs`
Use `templates/ApplicationSubmissionMapper.cs.template`. Maps generic `ApplicationSubmitRequest` → ATS-specific payload.

#### 20. `apps/umbraco/Ph.Ats.{Ats}/EasyApply/{Ats}ApplicationProviderAdapter.cs`
Use `templates/ApplicationProviderAdapter.cs.template`. Implements `IApplicationProviderAdapter`. Mirror `GreenhouseApplicationProviderAdapter` exactly — coordinator that delegates to FormBuilder + SubmissionMapper + JobBoardService.

#### 21. `apps/umbraco/Ph.Import.Ats/{Ats}/EasyApply/{Ats}{DirectOrAzure}ApplicationFormSource.cs`
**Lives in `Ph.Import.Ats`, not `Ph.EasyApply`.** Use `templates/ApplicationFormSource.cs.template` — the template contains both Direct and Azure variants; pick the matching one. References:
- Direct: mirror `Ph.Import.Ats.Greenhouse.EasyApply.GreenhouseDirectApplicationFormSource` (implements `IApplicationFormSource` directly).
- Azure: mirror `Ph.Import.Ats.WorkdayDirect.EasyApply.WorkdayAzureApplicationFormSource` (derives from `AzureJobApplicationFormSourceBase`).

#### 22. `apps/umbraco/Ph.BasePackage/Configuration/ApplicationFormProvider.cs`
**Always** add the new enum value when Easy Apply is enabled. Read the file, find the highest existing integer, append `{Ats} = N+1` with an XML doc comment matching the existing entries' style. Use Edit.

#### 23. `apps/umbraco/Ph.JobsBoard/Apply/{Ats}ApplicationPage.cs`
Empty marker page model inheriting `ApplicationPageBase`. Use `templates/ApplicationPage.cs.template`. Mirrors `MockApplicationPage` (the simplest existing example). Needs:
- `[PublishedModel(ApplyPageHelper.{Ats}ApplyAlias)]`
- `public override string FormProvider => ApplicationFormProvider.{Ats}.ToString();`

(No new project reference is needed — `Ph.JobsBoard` already references `Ph.BasePackage`, and the page model is independent of the ATS project.)

#### 24. `apps/umbraco/Ph.JobsBoard/Apply/ApplyPageHelper.cs`
Edit the file to:
- Add a new `public const string {Ats}ApplyAlias = "{ats-camel}ApplicationPage";` constant alongside the existing aliases (e.g. `WorkdayApplyAlias`). The alias string follows camelCase + `"ApplicationPage"` suffix — match `greenhouseApplicationPage`, `workdayApplicationPage`, etc.
- Add a new `case ApplicationFormProvider.{Ats}: alias = {Ats}ApplyAlias; return true;` branch in `TryGetApplyPageAlias`.

#### 25. `apps/umbraco/Ph.JobsBoard/Apply/{Ats}ApplyPageProvider.cs`
Add a provider-owned resolver for the new application page. Do **not** edit ApplyPageApiController; it discovers IApplyPageProvider implementations from DI.
```csharp
public sealed class {Ats}ApplyPageProvider : ApplyPageProviderBase<{Ats}ApplicationPage>
{
    public {Ats}ApplyPageProvider(IJobBoardSiteService siteService) : base(siteService)
    {
    }

    public override ApplicationFormProvider Provider => ApplicationFormProvider.{Ats};
}
`
Add required usings for Ph.BasePackage.Configuration and Ph.JobsBoard.Services.Abstractions.

#### 26. `apps/umbraco/Ph.JobsBoard/Apply/RegisterApplicationComposers.cs`
Register the new resolver with the existing apply page providers:
```csharp
builder.Services.AddTransient<IApplyPageProvider, {Ats}ApplyPageProvider>();
```

#### 27. `apps/umbraco/Ph.JobsBoard/Apply/ApplicationTreeRenderingNotification.cs`
Add the new provider to the `ProviderPrefixes` dictionary so the content tree correctly shows/hides this ATS's application form nodes based on `Features.ApplicationFormProvider`. Edit the dictionary initializer to append:
```csharp
[ApplicationFormProvider.{Ats}] = "{ats-camel}",
```
The value is the **camelCase prefix** of the application page doc type alias — it must match the prefix of `{ats-camel}ApplicationPage` registered in step 24's `ApplyPageHelper.{Ats}ApplyAlias` (e.g. `Workday` → `"workday"`, `SuccessFactors` → `"successFactors"`, `FakeAts` → `"mock"`). The handler uses `StartsWith` against `node.AdditionalData["contentType"]`, so the prefix should match every doc type alias related to this ATS's apply flow.

## Workflow

1. Ask the questions in one batch.
2. Verify the chosen name doesn't collide: `Glob "Ph.Ats.{Ats}/**"` (relative to `apps/umbraco`) — abort if a project already exists.
3. Spot-check the live patterns by reading at least:
   - `Ph.Ats.Greenhouse/GreenhouseConfig.cs`
   - `Ph.Import.Ats/Greenhouse/GreenhouseComposer.cs`
   - If Easy Apply: `Ph.Import.Ats/Greenhouse/EasyApply/GreenhouseDirectApplicationFormSource.cs` (Direct) **or** `Ph.Import.Ats/WorkdayDirect/EasyApply/WorkdayAzureApplicationFormSource.cs` (Azure)
   - If Easy Apply: `Ph.JobsBoard/Apply/MockApplicationPage.cs`, `ApplyPageHelper.cs`, `IApplyPageProvider.cs`, `RegisterApplicationComposers.cs`, `ApplicationTreeRenderingNotification.cs`, `ApplicationFormProvider.cs`
4. Create files from templates, substituting `{Ats}`, `{Section}`, `{ServiceName}`, namespaces, `{ApplicationFormProviderEnum}` (= `{Ats}` after the enum entry is added), `{DirectOrAzure}`, etc.
5. Run `dotnet sln add` and `dotnet add reference` commands.
6. Edit `appsettings.Local.json`, and (if Easy Apply) `ApplicationFormProvider.cs`, `ApplyPageHelper.cs`, `{Ats}ApplyPageProvider.cs`, `RegisterApplicationComposers.cs`, `ApplicationTreeRenderingNotification.cs`, plus the EasyApply DI block in `{Ats}Composer.cs`.
7. Run `dotnet build apps/umbraco/Base-Backend.sln /nr:false` and report whether it compiles. Stub services may have `NotImplementedException`s — that's fine; the build is what matters.
8. Print a short summary listing every file created/modified, plus a TODO checklist for the developer.

## Constraints — read these before generating

- **Do not modify** generated files, migration files, or `appsettings.json` (only `appsettings.Local.json`).
- **Do not invent** Umbraco/EasyApply interface shapes. If a template seems wrong vs. the live code, the live code wins — read it and adjust.
- **Do not register ATS-specific EasyApply services in `Ph.EasyApply/Composer.cs`.** They MUST live in the matching `{Ats}Composer` in `Ph.Import.Ats`.
- **Do not add a project reference from `Ph.EasyApply.csproj` to `Ph.Ats.{Ats}.csproj`.** That boundary is intentional.
- **Do not create the Umbraco doc type or uSync XML file.** The page model marker class is enough; the developer must create the matching doc type in the Umbraco back-office and uSync-export it. Call this out in the final TODO list.
- All new code uses **nullable reference types**, **sealed classes** (where the existing pattern allows — note that `ApplicationPageBase` derivatives are non-sealed because Umbraco's published-content pipeline subclasses them, so page models match that), **constructor injection**, no primary constructors.
- Add focused XML doc comments on public types/methods in the same style as existing files.
- Don't add tests as part of scaffolding (separate task), but mention in the summary that a `Ph.Ats.{Ats}.Tests` project should be created if/when meaningful logic is added.
- **Don't run the import or change `Import:AtsProvider` / `Features:ApplicationFormProvider`** in any committed config — those are deliberate developer choices.

## TODO checklist to print at the end

When the build is green, print this list (only include the Easy Apply rows when applicable):

- [ ] Replace stub fields on `{Ats}Job` with the real ATS DTO shape.
- [ ] Implement `{Ats}JobBoardService.GetAllJobs` / `GetJob`.
- [ ] Implement `{Ats}VacancyService.GetAllNewContentAsync`.
- [ ] Flesh out `{Ats}ContentMapperService.UpdateContentWithAsync`.
- [ ] Verify `{Ats}TokenService` auth scheme matches the ATS (default is HTTP Basic).
- [ ] Fill in real `ApiBaseUri` / `ApiKey` (etc.) in `appsettings.Local.json` under `PhCreative.{Section}`.
- [ ] To activate the import, set `PhCreative.Import.AtsProvider = "{Ats}"` (deliberate developer action).
- [ ] Easy Apply: implement `{Ats}ApplicationFormBuilder.BuildAsync`, `{Ats}ApplicationSubmissionMapper.Map`, and `{Ats}ApplicationProviderAdapter.SubmitAsync` / `GenerateRawPayloadAsync`.
- [ ] Easy Apply: flesh out `{Ats}{DirectOrAzure}ApplicationFormSource` (locations, raw questionnaire payload, etc.).
- [ ] Easy Apply: **create the `{ats-camel}ApplicationPage` doc type in the Umbraco back-office** with the alias `{ats-camel}ApplicationPage` (matching `ApplyPageHelper.{Ats}ApplyAlias`), inheriting from the same composition as the other application pages. Then uSync-export it. The C# page model only takes effect once the doc type exists.
- [ ] Easy Apply: to enable, set `PhCreative.Features.ApplicationFormProvider = "{Ats}"`.
- [ ] Create `Ph.Ats.{Ats}.Tests` project once meaningful logic is added.

## Templates

Templates live in `templates/` next to this file. They use `{TOKEN}` placeholders. Substitute then write. If a template is missing for a chosen option, fall back to copying the closest existing file from the Greenhouse / WorkdayDirect integration verbatim and adjusting names — that's an acceptable degradation, not an error.