# AGENTS.md – Content Blocks (Umbraco 13 Headless)

See also: [How Umbraco Works](https://docs.umbraco.com/umbraco-cms/13.latest/implementation/learn-how-umbraco-works)

## Architecture

**Models** map 1:1 to Umbraco `DocumentType` or `ElementType`. Hand-built (not model-builder generated). Most inherit from `StandardContentModelBase`. Field name constants live in `Ph.BasePackage.Core.PhConstants.cs` → `Content` class.

**Blocks** are self-contained content units based on `ElementType`s. All inherit from `BlockBase`. Common interfaces: `IStandardContent`, `IIntroContent`. Sub-blocks are supported (e.g. `Elements` folder, Carousel slides).

## Key Conventions

- Follow existing inheritance chains — don't bypass `BlockBase` or `StandardContentModelBase`
- Field names should use constants in `PhConstants.cs` when repeated
- Blocks can be nested; check for sub-block patterns before modifying a block's structure
- Models are hand-built — do not run or rely on Umbraco's model builder

## Module Structure

| Folder | Purpose |
|---|---|
| `HeadlessPreview` | Headless preview (based on Our.Umbraco.HeadlessPreview) |
| `Middleware` | Pipeline extensions; wired up in `Program.cs` |
| `Composers` | DI registration ([docs](https://docs.umbraco.com/umbraco-cms/13.latest/implementation/composing)) |
| `ErrorHandling` | Global error handling and logging |
| `Services` | Shared services |
| `SSO` | Back-office single sign-on |

## Boundaries

- Keep `Ph.Modules` focused on shared Umbraco content models, blocks, and generic content helpers.
- Do not add Content API implementation code here; use `Ph.ContentApi` or `Ph.ContentApi.Contracts`.
- Do not add JobBoard feature logic here; use `Ph.JobsBoard`, `Ph.JobsBoard.Azure`, or `Ph.JobsBoard.Gts`.
- Avoid references from this project to feature implementation projects. Prefer neutral contracts or alias-based content lookup when shared content needs to cooperate with a feature.
