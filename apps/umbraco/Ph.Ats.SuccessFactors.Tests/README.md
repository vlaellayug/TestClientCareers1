# Ph.Ats.SuccessFactors.Tests

This is the dedicated MSTest project for `Ph.Ats.SuccessFactors`.

## Scope

Use this project for SuccessFactors-specific unit tests rather than adding those tests to `Ph.Tests`.

Typical areas covered here include:

* candidate and application mapping
* duplicate-application checks
* candidate resolution and matching behavior
* SuccessFactors service and payload behavior

## Test Stack

The project uses MSTest with Moq and references both `Ph.Ats.SuccessFactors` and `Ph.EasyApply.Api` so the SuccessFactors apply flow can be tested in isolation.
