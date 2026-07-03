# Ph.OpenAI

Ph.OpenAI is a library designed to connect to the OpenAI API (https://platform.openai.com/). This library is currently being used to extend Umbraco and enable features such as a blog ideas suggester, content adviser for blocks, and an SEO adviser for page SEO.

The current version is based on the official OpenAI .NET Library found at: https://github.com/openai/openai-dotnet. Earlier versions used the REST API directly.

## Features

It is currently used to extend Umbraco to allow a few different things:

* A blog ideas suggester
* A content adviser for blocks
* An SEO adviser for page SEO

These are configured in the `Ph.App_Plugins` library.

Token usage can be logged to a database table so we can keep a record of what tokens are used in every request.

*See Feature Config below for how to enable / disable features.*

## Configuration

The GPT model and API key used are set in config:

```json
"OpenAI": {
    "DefaultModel": "gpt-4o-mini",
    "NanoModel": "gpt-4.1-nano",
    "ApiKey": "<db>"
}
```

See https://platform.openai.com/docs/models for info on Models. Be very careful swapping models as this can incur costs and impact performance and features. Generally use the smaller, quicker models.


### Feature Config

In `appsettings.json` there are feature flags that indicate what OpenAI features are enabled:

```json
"Features": {
    "OpenAI": {
    "BlogSuggester": true,
    "Adviser": true,
    "SeoAdviser": true,
    "AdviserSuggestions": true,
    "LogTokenUsage": true
}
```

**Note:** Changing a feature requires an application restart.

## Usage

The `IOpenAIChatService` is the main service that is used to make text-generation "chat" requests. Though OpenAI refer to this as "chat" it doesn't have to be used as a chatbot - it simply means making text requests that elicit a response.

See https://platform.openai.com/docs/guides/text-generation

For interacting with Umbraco content we use the `IOpenAIUmbracoService` which is in `Ph.Dashboards.Services`. This allows us to send requests that include content from CMS pages.

## AngularJS

There are various Angular components in `Ph.App_Plugins`:

### Ph.OpenAI

This contains shared resources and functions for calling OpenAI. It also has the Blog Suggester controller.

### Ph.MetaEditor

This has a component for generating a suggested meta description.

### Ph.SeoApp

This has a component for providing scored advice on the page meta title and description.

### Ph.Adviser

This component is added to tabs in blocks and can analyse the block content and provide feedback and suggestions.

### Ph.Dashboard.OpenAI

This adds a Content dashboard showing token usage.
