# Ph.App_Plugins

This is a [Razor Class Library](https://learn.microsoft.com/en-us/aspnet/core/razor-pages/ui-class) for the custom `App_Plugins` that we use in the site. This includes things like custom property editors as well as custom dashboards and sections.

## Usage

* Add your folder for your plugin to the `wwwroot` folder. Ensure there is a `package.manifest` file in the folder.
* Edit the `.csproj` file and ensure the manifest is included, eg. `<EmbeddedResource Include="wwwroot\Ph.SeoApp\package.manifest" />`

**Note**: In Umbraco 13 the manifests are discovered automatically. You do not need the older `ManifestFilter` pattern that was common in pre-v11 codebases.

**When upgrading older plugins remove legacy manifest filters unless the plugin has a specific custom requirement.**

## Further Reading on Razor Class Libraries

https://dev.to/kevinjump/umbraco-10-razor-class-library-packages-pt1-3nfa 

https://www.youtube.com/watch?v=66W8nlLHWpQ

## Umbraco Documentation

Manifests: https://docs.umbraco.com/umbraco-cms/extending/property-editors/package-manifest

Creating a custom property editor: https://docs.umbraco.com/umbraco-cms/tutorials/creating-a-property-editor

Angular API: https://apidocs.umbraco.com/v9/ui#/api

Custom sections: https://docs.umbraco.com/umbraco-cms/extending/section-trees/sections
