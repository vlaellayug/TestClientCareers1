# README Index

A guided index of every `README.md` in the [Base-Backend](https://github.com/HappydanceDev/Base-Backend) repo. Links point at the `develop` branch.

> Headless **Umbraco 13 / .NET 8** backend for the **Happydance** careers site — Content API, ATS imports, Easy Apply, and back-office extensions.

## Top level

- [Repository overview](https://github.com/HappydanceDev/Base-Backend/blob/develop/README.md) — Headless Umbraco 13 backend powering the Happydance careers site front-end.

## Web host

- [Ph.Umbraco.Web](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Umbraco.Web/README.md) — Main ASP.NET Core / Umbraco web app hosting startup, views, App_Plugins assets and runtime config.
- [Ph.Umbraco.Web/_Templates](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Umbraco.Web/_Templates/README.md) — Bootstrap 5 base package built with Sass and Gulp using a `rem()` sizing helper.

## Back-office plugins & dashboards

- [Ph.App_Plugins](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.App_Plugins/README.md) — Razor Class Library hosting custom Umbraco App_Plugins (property editors, dashboards, sections).
- [Ph.Dashboards](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Dashboards/README.md) — Custom Umbraco back-office sections, trees, dashboards and content apps with supporting APIs.
- [Ph.Recognitions](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Recognitions/README.md) — Optional Recognitions feature with public POST and API-key-protected GET endpoints plus a backoffice dashboard.

## Shared infrastructure

- [Ph.BasePackage](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.BasePackage/README.md) — Shared library of common helpers, tag helpers, healthchecks, extensions, converters and services.
- [Ph.SignalR](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.SignalR/README.md) — SignalR integration for server-to-client messaging via `ImportHub` and `PhHub`.
- [Ph.StorageProviders.Cloudflare](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.StorageProviders.Cloudflare/README.md) — Optional Cloudflare R2 media storage provider with image URL transformation support.
- [Ph.ImageCrops](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.ImageCrops/README.md) — Automatic image crop and WebP generation for Umbraco 13 with Cloudflare R2 storage.
- [Ph.Examine.Searcher](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Examine.Searcher/README.md) — Examine/Lucene-based search engine for querying Umbraco external indexes including multilingual content.

## Content modules (Ph.Modules)

- [Cookies](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Modules/Cookies/README.md) — Provider-agnostic CMS storage of cookie category definitions and embedded scripts served via the Content API.
- [Events](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Modules/Events/README.md) — Event listing and management supporting Umbraco-managed events or external Beamery Attract.
- [Events / Beamery](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Modules/Events/Beamery/README.md) — Integration layer for Beamery Attract Events (retrieval, filtering, lookup management).
- [Favicon](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Modules/Favicon/README.md) — Replaces the Umbraco backoffice favicon with the site's configured favicon from Site Settings.
- [HeadlessPreview](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Modules/HeadlessPreview/README.md) — Customised in-project headless preview implementation derived from `Our.Umbraco.HeadlessPreview`.
- [Middleware](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Modules/Middleware/README.md) — Convenience location for ASP.NET middleware registered on application start in `Program.cs`.
- [SSO](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Modules/SSO/README.md) — External-provider SSO authentication for Umbraco Users and Members (Entra ID, Okta, etc.).
- [Migrations](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Modules/Services/Migrations/README.md) — Run-once startup code blocks tracked via `umbracoKeyValue` for schema or one-time data updates.
- [Webhooks](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Modules/Webhooks/README.md) — Custom Umbraco webhook implementations with detailed payloads for content and media events.
- [RoleBasedHidingNotification](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Modules/Composers/RoleBasedHidingNotification/README.md) — Hides specific fields and content tree nodes from non-admin users in the Umbraco backoffice.

## Content API

- [Ph.ContentApi](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.ContentApi/README.md) — Modular Content API providing delivery, navigation, translations, search and JobBoard endpoints.
- [Ph.ContentApi.Contracts](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.ContentApi.Contracts/README.md) — Shared lightweight Content API contracts, route constants, attributes and DTOs.
- [JobBoard Controllers](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.ContentApi/Controllers/JobBoard/README.md) — REST endpoints for JobBoard search, filters, lookups, details, recommendations and feeds.
- [Processor Diagnostics](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.ContentApi/Processing/Diagnostics/README.md) — Development-only tooling tracking which `IValueProcessor` handles each property during serialization.

## JobBoard

- [Ph.JobsBoard](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.JobsBoard/README.md) — Provider-neutral JobBoard feature with content models, blocks, search criteria, facets and DI.
- [Ph.JobsBoard.Azure](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.JobsBoard.Azure/README.md) — Azure AI Search implementation adapter for the JobBoard feature, with optional multilingual support.
- [Ph.JobsBoard.Gts](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.JobsBoard.Gts/README.md) — Google Talent Solutions implementation adapter for the JobBoard feature.
- [Ph.JobsBoard / Apply](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.JobsBoard/Apply/README.md) — Application page content and forms used when Happydance handles ATS job applications directly.
- [Ph.Jobs.Contracts](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Jobs.Contracts/README.md) — Job model contracts defining Azure index fields and query result shapes via inheritance.

## Job import pipeline

- [Ph.Import.Core](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Import.Core/README.md) — Common interfaces and base classes for ATS-to-search-service import pipelines.
- [Ph.Import.Ats](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Import.Ats/README.md) — Wires up ATS integrations with search providers and exposes the import trigger endpoint.
- [Ph.Import.Ats / SmartRecruiters](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Import.Ats/SmartRecruiters/README.md) — Configuration guide for choosing between SmartRecruiters Postings or Jobs API.
- [Ph.Gts.Api](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Gts.Api/README.md) — Wrapper around the Google Talent Solutions .NET library for CRUD and search operations.
- [Ph.Gts.Import](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Gts.Import/README.md) — Runs job imports into Google Talent Solutions using `Ph.Gts.Api`, configured via appSettings.

## ATS integrations

- [Greenhouse](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Ats.Greenhouse/README.md) — Starter project integrating with Greenhouse's Job Board and Harvest APIs.
- [Lever](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Ats.Lever/README.md) — Lever ATS integration using the public Postings API for retrieving job postings.
- [SmartRecruiters](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Ats.SmartRecruiters/README.md) — SmartRecruiters integration covering both the Posting API and the Jobs API.
- [Workday](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Ats.Workday/README.md) — Workday RaaS-based integration supporting Basic Auth and OAuth 2 against XML reports.
- [WorkdayDirect / SOAP Models](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Ats.WorkdayDirect/Soap/Models/README.md) — Notes on generating C# XML model classes from Workday SOAP responses.
- [SuccessFactors Tests](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Ats.SuccessFactors.Tests/README.md) — Dedicated MSTest project covering SuccessFactors mapping, candidate resolution and apply-flow tests.

## Easy Apply

- [Ph.EasyApply](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.EasyApply/README.md) — Generic provider-agnostic application orchestration and CV parsing layer between API, abstractions and ATS adapters.
- [Ph.EasyApply.Abstractions](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.EasyApply.Abstractions/README.md) — Shared dependency-light contracts forming the boundary for the generic application pipeline.
- [Ph.EasyApply.Api](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.EasyApply.Api/README.md) — HTTP-facing application API host with controllers, filters, Swagger, antiforgery, logging and CRM integration.
- [EasyApply API Controllers](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.EasyApply.Api/Controllers/README.md) — Versioned HTTP controllers for forms, lookups, submissions and CRM.
- [EasyApply / Gem CRM](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.EasyApply.Api/Gem/README.md) — Sends candidate details to Gem CRM during multi-step application form steps with consent.
- [EasyApply / Logging](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.EasyApply.Api/Logging/README.md) — PI-safe operational logging for ATS applications with monthly aggregation and retention purge.

## External APIs & AI

- [Ph.Beamery.Api](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Beamery.Api/README.md) — Low-level HTTP client library for the Beamery Attract Events API with token caching.
- [Ph.OpenAI](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.OpenAI/README.md) — OpenAI API integration powering Umbraco features like blog suggester, content adviser and SEO adviser.
- [Ph.Cognition](https://github.com/HappydanceDev/Base-Backend/blob/develop/apps/umbraco/Ph.Cognition/README.md) — Cognition services for Azure AI Translator and OpenAI-driven media alt-text generation.
