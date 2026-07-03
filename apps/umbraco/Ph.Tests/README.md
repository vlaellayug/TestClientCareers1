# Ph.Tests

This is the main "catch-all" MSTest project for server-side tests across the solution when a project does not already have its own dedicated test project.

## Scope

The project currently contains tests for shared areas.

If a feature already has a dedicated test project, such as `Ph.Ats.SuccessFactors.Tests`, prefer using that instead of adding tests here.

## Test Stack

The project uses:

* MSTest
* FluentAssertions
* Moq

## Conventions

Group tests by feature folder and keep lightweight test doubles local to the feature area unless they are genuinely shared.
