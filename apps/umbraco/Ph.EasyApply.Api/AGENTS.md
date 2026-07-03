# AGENTS.md

This project owns the HTTP-facing EasyApply generic application API, logging, CRM/GEM integration, antiforgery plumbing, Swagger configuration, and completion-data retrieval support.

Use [README.md](../Ph.EasyApply.Api/README.md) for the detailed project summary.

## Project Breakdown

### Controllers

Versioned API controllers for generic application form, lookup, validation, status, submission, CV parsing, mock submissions, CRM, and completion-data endpoints.

### Filters

Model-state handling, exception mapping, request-header Swagger helpers, multipart request-body Swagger helpers, and antiforgery helpers.

### Gem

Creating candidates in GEM CRM.

### Logging

Operational application logging, retention maintenance, local admin/test endpoints.

### Models

HTTP-facing DTOs and small request/response helpers for application API.

### Services

Submission orchestration, submission-group cookie handling, and completion-data storage.
