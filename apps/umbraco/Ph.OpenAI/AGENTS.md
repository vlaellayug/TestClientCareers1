# AGENTS.md – Ph.OpenAI

Library integrating the OpenAI API into Umbraco for AI-powered back-office features.

SDK: [openai-dotnet](https://github.com/openai/openai-dotnet) | [API surface](https://github.com/openai/openai-dotnet/blob/main/api/OpenAI.netstandard2.0.cs) | [OpenAI models](https://platform.openai.com/docs/models)

## Key Conventions

- **Do not change model config unless explicitly directed**
- Use `gpt-4o-mini` (default) for most tasks; `gpt-4.1-nano` for lightweight tasks — choose the most cost-effective model
- Feature flag changes require an application restart
- For Umbraco content requests use `IOpenAIUmbracoService` (`Ph.Dashboards.Services`), not `IOpenAIChatService` directly

## Configuration

```json
"OpenAI": {
    "DefaultModel": "gpt-4o-mini",
    "NanoModel": "gpt-4.1-nano",
    "ApiKey": "<db>"
}
```

```json
"Features": {
    "OpenAI": {
        "BlogSuggester": true,
        "Adviser": true,
        "SeoAdviser": true,
        "AdviserSuggestions": true,
        "LogTokenUsage": true
    }
}
```

## Services

| Service | Location | Purpose |
|---|---|---|
| `IOpenAIChatService` | `Ph.OpenAI` | General text-generation requests to OpenAI |
| `IOpenAIUmbracoService` | `Ph.Dashboards.Services` | Requests that include CMS page content |

Docs: [Text generation guide](https://platform.openai.com/docs/guides/text-generation)

## AngularJS Components (`Ph.App_Plugins`)

| Plugin | Purpose |
|---|---|
| `Ph.OpenAI` | Shared OpenAI resources/functions; Blog Suggester controller |
| `Ph.MetaEditor` | Suggested meta description generator |
| `Ph.SeoApp` | Scored advice on page meta title and description |
| `Ph.Adviser` | Block-level content analyser — added to block tabs |
| `Ph.Dashboard.OpenAI` | Content dashboard displaying token usage |