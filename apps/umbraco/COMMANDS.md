# .NET Commands

## Refresh `packages.lock.json`

```powershell
dotnet restore --force-evaluate
```

### Explanation

`--force-evaluate` forces NuGet to ignore existing lock files and recompute dependencies from scratch, regenerating `packages.lock.json` for every project that has <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile> in its .csproj.

If you want to delete all the lock files you can also do this:

```powershell
# Optional: delete first
Get-ChildItem -Recurse -Filter "packages.lock.json" | Remove-Item -Force

# Regenerate
dotnet restore --force-evaluate
```

## Building & Running

- `dotnet build` — compiles the solution/project
- `dotnet run` — build and run a project
- `dotnet watch run` — run with hot reload on file changes
- `dotnet publish` — produce deployment output (add -c Release for release builds)

## Testing

- `dotnet test` — run all tests in the solution
- `dotnet test --filter "FullyQualifiedName~MyTest"` — run specific tests by name
- `dotnet test --collect:"XPlat Code Coverage"` — run with coverage collection

## NuGet & Dependencies

- `dotnet restore` — restore NuGet packages
- `dotnet add package <name>` — add a NuGet package to a project
- `dotnet remove package <name>` — remove a package
- `dotnet list package` — list all packages in the project
- `dotnet list package --outdated` — show packages with newer versions available
- `dotnet list package --vulnerable` — flag packages with known vulnerabilities

## Solution & Project Management

- `dotnet new <template>` — scaffold a new project (e.g. dotnet new webapi, dotnet new classlib)
- `dotnet new list` — show all available templates
- `dotnet sln add <project>` — add a project to a solution
- `dotnet sln remove <project>` — remove a project from a solution
- `dotnet sln list` — list all projects in the solution

## Tools

- `dotnet tool install -g <name>` — install a global CLI tool
- `dotnet tool list -g` — list installed global tools
- `dotnet tool update -g <name>` — update a global tool

## Info & Diagnostics

- `dotnet --info` — show SDK, runtime, and environment details
- `dotnet --list-sdks` — list all installed SDKs
- `dotnet --list-runtimes` — list all installed runtimes
- `dotnet format` — apply code style and formatting rules from `.editorconfig`

A couple of particularly underused ones worth calling out: 

- `dotnet list package --vulnerable` is great to run in CI, and 
- `dotnet watch run` is a big quality-of-life improvement during development.