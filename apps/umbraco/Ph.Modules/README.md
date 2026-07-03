# Ph.Modules

This project contains shared Umbraco content modules for the careers site.

It should mostly contain typed content models, content blocks, generic page models, and cross-site content helpers. Feature services and provider implementations should live in their owning feature projects, for example `Ph.JobsBoard`, `Ph.ContentApi`, or provider-specific projects.

Each module performs a discrete content function, often linked to a generic area of the site.

## Models

These model the Umbraco data and usually inherit from `StandardContentModelBase` that defines the common properties for a web model.

### Blocks

These are models for the Block List Editor and related element types. Also contains `Elements` and `Widgets`.

## Blog

Custom code for the blog, including controllers, services and related models.

## Controllers

Controllers in this project should be generic Umbraco controllers only. Feature-specific controllers should live with their feature, for example JobBoard render controllers in `Ph.JobsBoard` and API controllers in `Ph.ContentApi`.

## Error Handling

Controller and models related to handling custom errors.

## Extensions

Extension methods for BlockList, Content, Elements, Smidge etc.

## Composers

Used to wire up DI and register various notification handlers. Within here you will find `Notifications` that are a bit like event handlers for certain events that are raised. This includes custom startup, registering DI classes, registering Content Apps, Minification/Bundling.

## Services

Services here should be shared content services. Job search, saved jobs, XML feeds, related jobs, provider search, and JobBoard data sources live in `Ph.JobsBoard` and its provider projects.

## JobBoard

JobBoard code has moved out of this project. Use:

* `Ph.JobsBoard` for provider-neutral JobBoard page models, blocks, render controllers, contracts, facets, and common services.
* `Ph.JobsBoard.Azure` for Azure AI Search job implementation.
* `Ph.JobsBoard.Gts` for Google Talent Solutions job implementation.

## Content API

Content API code has moved out of this project. Use:

* `Ph.ContentApi.Contracts` for shared API attributes, base classes, DTOs, and lightweight contracts.
* `Ph.ContentApi` for controllers, Swagger, serialization, preview, and API implementation services.

## Data Sources

Generic custom `Contentment` data sources can live here. JobBoard-specific data sources live in `Ph.JobsBoard`.
