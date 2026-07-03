![Happydance Base](Cover.png)

# Happydance Base Backend

> Headless Umbraco 13 backend for the Happydance Careers Site

[![.NET](https://img.shields.io/badge/.NET_8-512BD4?style=flat&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-512BD4?style=flat&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/apps/aspnet)
[![Umbraco](https://img.shields.io/badge/Umbraco_13-3544B1?style=flat&logo=umbraco&logoColor=white)](https://umbraco.com)
[![C#](https://img.shields.io/badge/C%23-239120?style=flat&logo=csharp&logoColor=white)](https://docs.microsoft.com/en-us/dotnet/csharp/)

---

## Site Details

> ⚠️ Update this section for every new site

| Name | Value |
|---|---|
| **UAT** | https://headless-base.happydance.dev |
| **Front End** | https://github.com/HappydanceDev/Base |
| **Live** | |
| **ATS** | |
| **Hosting** | |
| **Multilingual** | Yes |
| **Teams** | |

### Project Team

| Team | Name |
|---|---|
| **BED** | |
| **FED** | |
| **PM** | |
| **Design** | |

---

## Set Up

See the [Base Build in Confluence](https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/93585422/Base+Build) for full documentation.

Use an `appsettings.Local.json` for personal/local settings — do not commit this file.

### Feature Flags

Feature flags can be enabled or disabled in the `Features` section of `appsettings.json`. Changes require an app restart.

### Vacancies Index & Import

The **Vacancies** custom section in the Umbraco back office lets you view imported vacancies, trigger a manual import, view logs, and create or drop indexes.

### Multilingual Job Import / Search

See [Multilingual Job Search docs](apps/umbraco/Ph.JobsBoard.Azure/MULTILINGUAL.md) for details of how to set-up localised jobs with associated filters/facets.

### Secrets & Configuration

See the [Configuration & Secrets guide](https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/93552666/Configuration+and+Secrets) in Confluence and [README.md](apps/umbraco/Ph.ConfigProviders/README.md) for implementation.

### SSO

This has moved to a dedicated `Ph.Auth` project - check the [README.md](apps/umbraco/Ph.Auth/README.md) for details.

Also see the [SSO documentation](https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/100302849/SSO+Single+Sign-On) in Confluence.

### Scaffold ATS Integration

In Claude you can use the `/scaffold-ats ATSNAME` command to scaffold a new ATS integration with optional Easy Apply. Just follow the prompts.

### Nuget Packages

These are now managed centrally in `Directory.Packages.props`.