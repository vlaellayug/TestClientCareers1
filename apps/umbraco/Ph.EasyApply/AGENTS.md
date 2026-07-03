# AGENTS.md

This project coordinates the EasyApply generic application pipeline. Keep this file short and boundary-focused.

Use [readme.md](../Ph.EasyApply/readme.md) for the higher-level project summary.

## What Belongs Here

- generic application orchestration
- provider and source resolution
- generic workflow services
- DI registration for the generic application pipeline
- generic CV parsing services and extraction

## What Does Not Belong Here

- ATS-specific normalization or submission mapping
- ATS-specific form source implementations
- ATS-specific provider/service registrations
- Umbraco page-model reading logic
- provider-specific helpers that belong in ATS projects

## Agent Guidance

- Treat this as the coordinator layer between `Ph.EasyApply.Api`, `Ph.Modules`, and provider services registered by `Ph.Import.Ats`.
- If new code needs to be implemented by multiple ATS projects or `Ph.Modules`, it probably belongs in `Ph.EasyApply.Abstractions`, not here.
- If code knows about Azure-backed versus direct ATS sourcing for a specific provider, it belongs in the matching `Ph.Import.Ats/{Provider}/EasyApply` folder.
- If code knows a specific ATS payload shape, it belongs in that ATS project.
- ATS-specific EasyApply services MUST be registered in the matching `IAtsProviderComposer` in `Ph.Import.Ats`. Do not add direct `Ph.Ats.*` project references or registrations here.
- Tests in `Ph.EasyApply.Tests`
