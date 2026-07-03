# Ph.EasyApply.Abstractions

Shared contracts for the generic application pipeline.

## Purpose

This project is the dependency boundary between ATS adapter projects such as `Ph.Ats.WorkdayDirect`, Umbraco-facing projects such as `Ph.Modules`, and the orchestration layer in `Ph.EasyApply`.

It should stay small and dependency-light.

## What Lives Here Today

- generic form and render contracts
- generic form source contracts
- generic Umbraco content contracts
- generic CV parsing contracts
- shared constants, enums, validation attributes, and small result types

## Allowed Here

- wire DTOs and normalized models
- extension interfaces such as provider adapters, form sources, and form content providers
- small shared enums, constants, and result types

## Do Not Put Here

- orchestration logic
- DI registration or composers
- Azure, Umbraco, or ATS service implementations
- provider-specific mapping helpers
- ASP.NET or Umbraco runtime logic unless unavoidable in a shared contract

## Litmus Test

- Could an ATS adapter implement this without referencing orchestration?
  - If yes, it likely belongs here.
- Does this type need to be shared with `Ph.Modules` or multiple ATS projects?
  - If yes, it likely belongs here.

## Compatibility Note

Types in this project are part of the application API contract. Changes here should be treated as wire-contract changes and reviewed carefully.

## See

- `form-render.json` - JSON example of schema
- `form-render.md` - explanation of the schema

These files are documentation artifacts and examples only. The runtime source of truth is the C# contract model in this project.
