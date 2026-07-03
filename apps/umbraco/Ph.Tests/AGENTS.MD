# AGENTS.md

Main MSTest project for server-side C# tests where a feature area does not have a dedicated test project.

## Key Conventions

- Check for dedicated test project first
- Group tests by feature area folder
- Place new tests alongside closest existing feature area
- Follow existing naming and structure patterns

## Mocking

[Moq](https://github.com/devlooped/moq) is the project's mocking library. Use for all mocked dependencies — supports both interfaces and classes.

## Output

Test results are written to `TestResults/` in solution root.