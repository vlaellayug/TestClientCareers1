# AGENTS.md

This project is the contract boundary for the EasyApply application pipeline.

Use [README.md](../Ph.EasyApply.Abstractions/README.md) for detailed boundary rules.

## What Belongs Here

- shared DTOs and normalized models
- shared interfaces for adapters, sources, content providers, and parsing services
- small shared constants and result types

## What Does Not Belong Here

- orchestration logic
- DI registration
- Azure, Umbraco, or ATS service implementations
- provider-specific mapping helpers

## Agent Guidance

- Keep this project dependency-light.
- Be careful with public shape changes here because they can affect multiple projects and the generic API contract.
- If the code could be implemented by an ATS project or `Ph.Modules` without referencing orchestration, it is a candidate for this project.

## Form Section Ordering Convention

All ATS form builders (`Ph.Ats.*/EasyApply/*ApplicationFormBuilder.cs`) MUST emit the CV section before the Candidate section via `ApplicationStepDto.Order`:

- `cv` → `Step.Order = 10`
- `candidate` → `Step.Order = 20`
- subsequent sections increment in tens (30, 40, ...)

Also add sections to the `Sections` list in the same order as their `Step.Order` so list order and step order stay aligned. The CV step must come first so CV parsing can populate candidate fields. When scaffolding or reviewing a new ATS integration, enforce this ordering.
