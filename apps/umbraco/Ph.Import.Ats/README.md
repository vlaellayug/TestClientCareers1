# Ph.Import.Ats

This project is used to "wire-up" and run the import for a particular ATS with a particular search service (currently this is either Azure Search or Google Talent Solutions). Once an ATS integration has been created, this is where it is put into effect. It also owns provider-specific EasyApply registrations so generic application orchestration can stay decoupled from concrete ATS projects.

Generally this is achieved by overriding the base classes in `Ph.Import.Core` and either `Ph.Azure.Import` or `Ph.Gts.Import`.

## Scaffold an ATS Integration

You can use Claude Code to scaffold an ATS integration by invoking the `/scaffold-ats` skill. 

For instance, to scaffold an integration with, say, Greenhouse you'd say:

```
/scaffold-ats Greenhouse
```

Then follow the prompts in Claude.

## Import Runner

It will reference an ATS project eg. `Ph.Ats.Workday` that interfaces with the ATS API to retrieve jobs from the ATS. It will then "push" those jobs to a search service (Azure or GTS) where they will be stored.

## EasyApply Wiring

When an ATS supports generic application forms, register its EasyApply adapter, form builder, submission mapper, and `IApplicationFormSource` from the same `IAtsProviderComposer` that wires the provider import services.

Provider-specific form sources belong in the matching provider folder, typically under `EasyApply/`. `Ph.EasyApply` should only coordinate generic provider/source resolution and must not reference `Ph.Ats.*` projects directly.

## Configuration

The import is configured in app settings like this:

```json
"Import": {
    "AtsProvider": "FakeAts",
    "IndexProvider": "AzureSearch"
    "ErrorEmailAddress": "bed@happydance.love",
    "RunKey": "<db>",
    "IdUrlPosition": 3,
    "MinExpectedJobs": 1,
    "AllowZeroJobs": false
}
```

The combination of `AtsProvider` and `IndexProvider` will determine which ATS integration is used and how the jobs are stored. This is used to automatically "wire up" the correct services in our dependency injection (DI) container.

### AtsProvider

We now configure the ATS provider in config, referencing the name it uses in the in `AtsProvider` attribute attached to the `IAtsProviderComposer`. This then needs to be set in appSettings in the `Import:Provider` section:

In the above example we are adding the `FakeAts` provider. There will be a corresponding folder in the project for the provider.

Check the **readme.md** in the ATS folder for additional details on configuring a particular ATS integration.

### IndexProvider

The index provider is the search service that will be used to store the jobs. Currently this can be either `AzureSearch` or `GTS`.

**Each ATS provider and index provider combination should be unique**.

### IdUrlPosition

This is used to reference the index of the job Id within the generated job URL so we know where to extract it from when viewing a job. Generally for multilingual sites this will be 3 but for mono-lingual sites it will be 2 (as there is no `/en/` etc. in the URL).

### RunKey

This is the unique key that is passed to the import to run it.

### MinExpectedJobs

The minimum number of jobs we expect. If the actual result is below this threshold the import is halted.

### AllowZeroJobs

In rare cases we may want to allow zero jobs without triggering an error, so this needs to be set to `true` for those cases.

## Fake ATS

This a mock implementation of an ATS that can be used to generate "fake" vacancies that then can be imported into the system. It is useful for testing without requiring an actual integration.

## Composite ATS

This is a demo set-up of how you can integrate with multiple different ATS systems, allowing you to fetch and merge together jobs from different sources. It is meant as a conceptual illustration, not a complete solution.

## Additional Info

Check the ATS project **readme** or `appSettings.json` for additional configuration details.

Check the [Import Document](https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/97746981/Job+Import+Azure+Search) in Confluence for more info on the import process and configuration in Visual Studio.

### Controllers

In the `Controllers` folder in `Ph.Import.Ats` the main `JobImportController` is placed. This now delegates the import to an implementation of `IImportRunner` which is configured in the DI container based on the `AtsProvider` and `IndexProvider` settings in the app settings.

## GTS Setup

Set the IndexProvider to be GTS in the Import settings:

```json
"Import": {
    "IndexProvider": "GTS"
}
```

You will need to have an ATS implementation that supports GTS or create an implementation that does.

By default, GTS sanitizes HTML in specific fields like job descriptions. To disable this additional sanitization, modify the content mapping service in the integrated ATS as follows:

```csharp
job.ProcessingOptions = new Job.Types.ProcessingOptions { HtmlSanitization = HtmlSanitization.Disabled };
```

## Composing ATS Providers

Instead of inheriting directly from Umbraco's `IComposer` you now should use the `IAtsProviderComposer` interface to compose your ATS provider. This allows the services to be registred automatically when they match the configured ATS and index provider in the app settings.

For example:

```csharp
[AtsProvider("Workday")]
[IndexProvider(IndexProviderType.GTS)]
public sealed class WorkdayComposer : IAtsProviderComposer
{
    var services = builder.Services;
    services.Configure<ImportConfig>(x => x.DataSourceName = "Workday GTS");
    services.AddScoped<IWorkdayJobService, WorkdayJobService>();
    // etc...
}
```

These services will only be registered if the `AtsProvider` and `IndexProvider` match the configuration in the app settings. This allows you to have multiple ATS providers in the same project without conflicts.
