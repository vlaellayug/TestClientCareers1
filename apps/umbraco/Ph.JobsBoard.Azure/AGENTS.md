# AGENTS.md - Ph.JobsBoard.Azure

## Purpose

Azure AI Search provider implementation for JobBoard.

## Rules

- Put Azure-specific job search, facets, mapper, cache, content finder, URL provider, related jobs, tracking, and XML feed code here.
- Implement provider-neutral interfaces from `Ph.JobsBoard`.
- Do not add provider-neutral JobBoard contracts here if `Ph.ContentApi`, `Ph.JobAlerts`, or another provider needs them.
- Do not make `Ph.ContentApi` depend on this project for general JobBoard behavior.
- Preserve existing routes, URL behavior, cache behavior, and job DTO mappings.
