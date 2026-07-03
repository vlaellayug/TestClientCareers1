# AGENTS.md – App_Plugins (Razor Class Library)

Razor Class Library for custom Umbraco back-office plugins: property editors, dashboards, and sections.

## Key Conventions

- Each plugin lives in its own folder under `wwwroot/` with a `package.manifest`
- Register the manifest as an `<EmbeddedResource>` in the `.csproj`
- Back-office UI is **AngularJS** — follow existing controller/view patterns in the repo
- Plugins sharing network calls extend `angular.module('umbraco.resources')` for APIs
- **Do not use** the old `ManifestFilter` pattern — manifests are auto-discovered in Umbraco 13

## Adding a Plugin

1. Create `wwwroot/<PluginName>/` with a `package.manifest`
2. Add to `.csproj`: `<EmbeddedResource Include="wwwroot\<PluginName>\package.manifest" />`
3. Add an AngularJS controller and HTML view following existing patterns

## Umbraco Docs

| Topic | Link |
|---|---|
| Umbraco UI API | https://apidocs.umbraco.com/v13/ui#/api |
| Package manifests | https://docs.umbraco.com/umbraco-cms/extending/property-editors/package-manifest |
| Custom property editor tutorial | https://docs.umbraco.com/umbraco-cms/tutorials/creating-a-property-editor |
| AngularJS API | https://apidocs.umbraco.com/v9/ui#/api |
| Custom sections | https://docs.umbraco.com/umbraco-cms/extending/section-trees/sections |