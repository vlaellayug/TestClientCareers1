# Ph.Umbraco.Web

This is the main ASP.NET Core and Umbraco web application for the solution.

## Overview

It is the main entry point that boots Umbraco, registers the backoffice and delivery API, wires in the solution's composers, and hosts the views, static assets, and configuration used at runtime.

Although the product is primarily headless, this project still contains:

* Umbraco startup and middleware configuration in `Program.cs`
* Legacy razor views and partials in `Views`
* runtime `App_Plugins` assets that need to be copied with the web app
* static web assets in `wwwroot`
* environment-specific application configuration

## Key References

* `Program.cs` is the startup entry point and the source of truth for configuration ordering.
* `App_Plugins` contains package-installed or web-project-specific backoffice assets.
* `Views/Test.cshtml` is used as a local harness for some development scenarios.

## Notes

Most custom backoffice plugins should live in the `Ph.App_Plugins` Razor Class Library unless they specifically need to exist in the web project at runtime.
