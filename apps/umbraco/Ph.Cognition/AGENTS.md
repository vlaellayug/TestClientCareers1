# AGENTS.md – Ph.Cognition

Orchestration for AI-assisted content enrichment: alt text generation and translation.

## Responsibilities

1. Translate Umbraco dictionary items via Azure AI Translator
2. Generate alt text for uploaded media via OpenAI (image captioning)
3. Translate generated alt text into all configured Umbraco languages

> **Note:** Azure AI Vision has been removed. Image captioning now uses `Ph.OpenAI` (`gpt-4o-mini`). Do not reintroduce Azure Vision dependencies.

## Key Components

| Component | Location | Purpose |
|---|---|---|
| `MediaClassifierService` | `Ph.Cognition.Services` | Orchestrates caption generation, translation, and save |
| `MediaCaptioningConfig` | `Ph.Cognition` | Configuration for captioning feature |
| `OnMediaSaving` | `Ph.Modules/Composers/Notifications` | Umbraco notification handler that triggers alt text generation |
| `TranslationApiController` | `Ph.Dashboards.Controllers` | Exposes translation via dashboard API |
| `Test.cshtml` | `Ph.Umbraco.Web/Views/` | Local test harness — submit a public image URL to caption service |

## Flow

`MediaSavingNotification` → `OnMediaSaving` → `MediaClassifierService` → OpenAI caption (`gpt-4o-mini`) → Azure Translator → save alt text per language

## Docs

| Topic | Link |
|---|---|
| Azure AI Translator | https://learn.microsoft.com/en-us/azure/ai-services/translator/ |
| Translator REST API v3 | https://learn.microsoft.com/en-us/azure/ai-services/translator/text-translation/reference/v3/reference |
| OpenAI image/vision | https://platform.openai.com/docs/guides/images-vision |
| Umbraco notifications | https://docs.umbraco.com/umbraco-cms/13.latest/reference/notifications |