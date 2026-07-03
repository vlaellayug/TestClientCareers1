# AGENTS.md - Happydance Base

## Purpose
ASP.NET Core solution for **Happydance** careers site. Headless **Umbraco 13**.

## What
Headless, content-driven careers site back end:
- Custom Content API delivering typed JSON models
- Job import from ATS platforms → **Azure AI Search** or **Google Talent Solutions**
- Job search, detail, and application support
- Umbraco back-office extensions (dashboards, sections, property editors)
- Shared libraries and services

## Glossary
| Term | Meaning |
|------|---------|
| Base | Shared core used by all implementations |
| ATS | Applicant Tracking System |
| Azure Search | Azure AI Search |
| GTS | Google Talent Solutions |
| Examine | Umbraco/Lucene site search (not jobs) |
| Content Block | Editor-created modular content via typed models |
| Easy Apply | Custom job application form module |

## Tech Stack
.NET 8 / C# 12, ASP.NET Core, Umbraco 13 (headless), AngularJS (back-office plugins), SignalR, SQL Server, Azure AI Search / GTS, MSTest, Git/GitHub

## Core Rules
- Smallest change that solves task
- Preserve architecture, naming, conventions
- Prefer composition over new abstractions unless justified
- Call out risks but do not fix unless asked
- Do not change deployment, generated, environment-specific, or schema files unless required
- Avoid excessive token consumption - only consult README.md when needed.

## Solution Structure
Use repo as source of truth.

### Key Projects
| Project | Purpose |
|---------|---------|
| `Ph.Umbraco.Web` | Main entry point; `Program.cs` |
| `Ph.Modules` | Shared typed Umbraco content models, content blocks, generic page models, and cross-site content helpers |
| `Ph.ContentApi.Contracts` | Shared Content API contracts, route attributes, base controller, and lightweight serialization models used by multiple projects |
| `Ph.ContentApi` | Content API controllers, Swagger setup, serialization pipeline, preview tooling, and API implementation services |
| `Ph.JobsBoard` | JobBoard feature: Umbraco page models, blocks, render controllers, search contracts, facets, and provider-neutral job services |
| `Ph.JobsBoard.Azure` / `Ph.JobsBoard.Gts` | JobBoard provider implementations for Azure AI Search and Google Talent Solutions |
| `Ph.BasePackage` | Shared helpers, models, extensions, services, config |
| `Ph.App.Plugins` | Umbraco plugins RCL — AngularJS dashboards, sections, property editors |
| `Ph.Import.Core` | Common ATS import logic |
| `Ph.Azure.Search` / `Ph.Azure.Import` | Azure AI Search |
| `Ph.Gts.Api` / `Ph.Gts.Import` | Google Talent Solutions |
| `Ph.ConfigProviders` | Custom config provider backed by encrypted DB values |
| `Ph.JobAlerts` | Job alert storage, recurring scheduler, and durable send queue (see project README for the cycle/lock/retry/parallel-drain design) |
| `Ph.OpenAI` | OpenAI integration |
| `Ph.Cognition` | Azure AI Translation and OpenAI Vision |
| `Ph.SignalR` | SignalR support for plugins/dashboards |
| `Ph.Rest` | Custom REST client |
| `Ph.Tests` | Shared MSTest project |

### ATS Projects (`Ph.Ats.*`)
Import jobs into the common pipeline; may support applications.

### Easy Apply Projects
`Ph.EasyApply`, `Ph.EasyApply.Abstractions`, `Ph.EasyApply.Api`

## Umbraco Guidance
- Use existing typed models in **Ph.Modules** — not model-builder generated
- Use existing **composer/composition** DI pattern only
- Content API implementation lives in `Ph.ContentApi`; shared API contracts live in `Ph.ContentApi.Contracts`
- JobBoard feature code lives in `Ph.JobsBoard`; Azure and GTS provider implementations live in `Ph.JobsBoard.Azure` and `Ph.JobsBoard.Gts`
- `Ph.Modules` should not depend on JobBoard or Content API implementation projects
- Background work in **Ph.JobAlerts** runs through `IJobAlertCycleService` — orchestration shared by both the HTTP trigger (`JobAlertSendingController`) and the recurring scheduler (`JobAlertSendingBackgroundService : IRecurringBackgroundJob`). Sends go via the durable `JobAlertPendingSend` queue with `sp_getapplock` for cross-instance coordination, idempotency via `(SubscriptionId, BucketDate)` unique index, exponential backoff (`FailureClassifier` → `SendOutcome`), and bounded parallel drain (`Parallel.ForEachAsync` capped at `MaxDegreeOfParallelism`). Do not re-introduce a synchronous in-memory loop or per-row read-modify-write on subscription stats — use `IStorageService.RecordSendOutcomeAsync`.

## Coding Conventions
**General:** constructor injection, async/await for I/O, explicit names, focused methods, no unnecessary abstractions, no unrelated formatting

**C#:** nullable ref types, `var` when type obvious, no primary constructors, .NET 8 only, seal classes unless for inheritance, focused XML comments on public methods

**Line endings:** preserve `.editorconfig` settings; C# files must be written with Windows CRLF line endings.

**ASP.NET Core:** existing startup/middleware patterns, strongly typed config, no hardcoded config

**Logging:** existing style, useful context, never log secrets

## Configuration
- `develop` main working branch
- Reuse existing config and `appsettings` patterns
- Local overrides: `appsettings.Local.json`
- Secrets may come from `Ph.ConfigProviders`
- [uSync](https://docs.jumoo.co.uk/usync/13.x/intro) used to sync content between installations

## Database and Schema
Do not modify schema, migrations, or Umbraco content structure unless asked.

## Testing
- Add/update tests when relevant
- Check for dedicated test project before falling back to `Ph.Tests`

## Logs
Serilog trace files in `Ph.Umbraco.Web/umbraco/Logs`

## Generated / Sensitive Files — Do Not Modify
`PhData/`, `appsettings*.json`, generated models, migration files, deployment/CI files, package lock files, static asset build outputs. Change the source or generator input, not the output.

## Safe Change Rules
**Do:** treat code as source of truth, ask if unsure

**Do NOT:** upgrade Umbraco/.NET/packages, rename files/namespaces/classes/routes/aliases without strong reason, rewrite code for style, touch deployment/CI/infrastructure/generated files

## NuGet Packages

Managed centrally in `Directory.Packages.props` and `Directory.Build.props`
