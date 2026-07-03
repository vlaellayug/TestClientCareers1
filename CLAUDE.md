# CLAUDE.md

## What This Repository Is

Headless **Umbraco 13 / .NET 8** backend for the **Happydance** careers site. It exposes a custom Content API consumed by a separate front-end repo ([HappydanceDev/Base](https://github.com/HappydanceDev/Base)), handles job imports from multiple ATS platforms into Azure AI Search or Google Talent Solutions, and provides Umbraco back-office extensions.

## Solution Location

All code lives under `apps/umbraco/`. Solution file: `apps/umbraco/Base-Backend.sln`.

## Commands

```bash
# Build
dotnet build apps/umbraco/Base-Backend.sln /nr:false

# Run (from apps/umbraco/)
dotnet run --project Ph.Umbraco.Web --no-build /nr:false

# Build + run via npm (from repo root)
npm run predev   # builds
npm run dev      # runs

# Test (all)
dotnet test apps/umbraco/Base-Backend.sln

# Test (single project)
dotnet test apps/umbraco/Ph.Ats.Greenhouse.Tests/Ph.Ats.Greenhouse.Tests.csproj

# Test (single test method)
dotnet test --filter "FullyQualifiedName~MyTestMethodName"
```

Local settings go in `appsettings.Local.json` (not committed).

## Architecture

Read [AGENTS.md](apps/umbraco/AGENTS.md) for full developer guide.
