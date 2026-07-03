using Microsoft.Extensions.Options;
using Ph.Auth.Providers.PhCreative;
using Ph.ConfigProviders;
using Ph.ContentApi.Auth.Providers.Microsoft;
using Ph.ContentApi.Auth.Providers.Okta;
using Ph.ContentApi.Contracts;
using Ph.EasyApply.Api;
using Ph.Modules.Composers;
using Ph.Modules.Favicon;
using Ph.Modules.HeadlessPreview.Extensions;
using Ph.Modules.Middleware;
using Ph.StorageProviders.Cloudflare.DependencyInjection;

Console.WriteLine("Starting application setup");

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Configure Kestrel for Linux App Service (replaces web.config settings)
builder.WebHost.ConfigureKestrel(options =>
{
    // Remove Server header (equivalent to web.config removeServerHeader="true")
    options.AddServerHeader = false;

    // MaxRequestLineSize covers: HTTP method + URL path + query string + HTTP version
    // web.config had: maxUrl="8192" maxQueryString="4096"
    // Kestrel default is 8KB, we set to ~12KB to match the combined IIS limits
    options.Limits.MaxRequestLineSize = 8192 + 4096;
});

Console.WriteLine("Builder created");

try
{
    ConfigureBuilder(builder);
    Console.WriteLine("Builder configured");

    WebApplication app = builder.Build();
    Console.WriteLine("WebApplication built");

    // Dont need this if headless (I think we do! - Dan)
    // app.UseRewriter(new RewriteOptions().AddIISUrlRewrite(app.Environment.ContentRootFileProvider, "IISUrlRewrite.xml"));
    // Console.WriteLine("URL rewrite applied");

    await app.BootUmbracoAsync();
    Console.WriteLine("Umbraco booted");

    Configure(app, app.Environment);
    Console.WriteLine("App configured");

    await app.RunAsync();
    Console.WriteLine("App running");
}
catch (Exception ex)
{
    Console.WriteLine($"Unhandled exception: {ex}");
    throw;
}

static void ConfigureBuilder(WebApplicationBuilder builder)
{
    const string sharedLocalFile = "appsettings.Local.json";
    var personalOverrideFile = GetOptionalPersonalConfigFile();

    Console.WriteLine("Start ConfigureBuilder");

    var contentRoot = builder.Environment.ContentRootPath;

    var tempConfigBuilder = new ConfigurationBuilder()
        .SetBasePath(contentRoot);

    TryAddOptionalJsonFile(contentRoot, tempConfigBuilder, sharedLocalFile, "local JSON config");
    TryAddOptionalJsonFile(contentRoot, tempConfigBuilder, personalOverrideFile, "personal JSON config");

    var tempLocalConfig = tempConfigBuilder.Build();

    var connStr =
        tempLocalConfig.GetConnectionString(Umbraco.Cms.Core.Constants.System.UmbracoConnectionName)
        ?? builder.Configuration.GetConnectionString(Umbraco.Cms.Core.Constants.System.UmbracoConnectionName)
        ?? throw new InvalidOperationException(
            "No database connection configured to load settings. " +
            $"The database connection needs to either be set as an environment variable or added to {sharedLocalFile}" +
            (!string.IsNullOrWhiteSpace(personalOverrideFile) ? $" or {personalOverrideFile}" : "")
        );

    // Add DB configuration provider (lower precedence than later providers)
    AddDatabaseConfigurationProvider(builder, connStr);

    builder.Configuration.SetBasePath(contentRoot);

    TryAddOptionalJsonFile(contentRoot, builder.Configuration, sharedLocalFile, "local JSON config");
    TryAddOptionalJsonFile(contentRoot, builder.Configuration, personalOverrideFile, "personal JSON config");

    var umbBuilder = builder.CreateUmbracoBuilder();
    Console.WriteLine("Created UmbracoBuilder");

    umbBuilder.AddBackOffice();
    Console.WriteLine("Added BackOffice");

    umbBuilder.AddWebsite();
    Console.WriteLine("Added Website");

    umbBuilder.AddDeliveryApi();
    Console.WriteLine("Added Delivery API");

    umbBuilder.AddComposers();
    Console.WriteLine("Added Composers");

    umbBuilder.AddS3MediaFileSystemWithImageSharpCache();
    Console.WriteLine("Added S3 Media File System");

    umbBuilder.AddPhCreativeBackOfficeSso(builder.Configuration);
    Console.WriteLine("Added Ph.Creative back-office SSO");

    //umbBuilder.AddMicrosoftBackOfficeSso(builder.Configuration);
    //Console.WriteLine("Added Microsoft back-office SSO");

    //umbBuilder.AddOktaBackOfficeSso(builder.Configuration);
    //Console.WriteLine("Added Okta back-office SSO");

    //umbBuilder.AddMicrosoftMemberAuth(builder.Configuration);
    //Console.WriteLine("Added Microsoft member auth");

    //umbBuilder.AddOktaMemberAuth(builder.Configuration);
    //Console.WriteLine("Added Okta member auth");

    umbBuilder.AddHeadlessPreview();
    Console.WriteLine("Added Headless preview");

    umbBuilder.Build();
    Console.WriteLine("UmbracoBuilder Build Complete");

    Console.WriteLine("UmbracoBuilder created");
    ConfigureServices(builder.Services, builder.Environment);
    Console.WriteLine("Services configured");
}

static void ConfigureServices(IServiceCollection services, IWebHostEnvironment env)
{
    Console.WriteLine($"{env.EnvironmentName} environment");

    if (!env.IsDevelopment())
    {
        services.AddTransient<IConfigureOptions<StaticFileOptions>, StaticFileCacheMiddleware>();
    }

    // Swagger configuration is now handled by the ContentApiComposer

    services.ConfigureOptions<CustomMvcConfigureOptions>();
}

static void Configure(WebApplication app, IWebHostEnvironment env)
{
    // The order is important!

    AddSecurityHeaders(app, env);

    app.UseHttpsRedirection();

    if (env.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();

        // Enable swagger UI in development
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/hd/swagger.json", $"HD Delivery API {ApiConstants.Version.V1}");
            c.SwaggerEndpoint(ApplicationApiConstants.Swagger.JsonPath, $"{ApplicationApiConstants.Swagger.UiLabel} {ApplicationApiConstants.Version.V1}");
            c.RoutePrefix = "swagger";
            c.DocumentTitle = "HD API Documentation";
            c.DefaultModelsExpandDepth(-1);
        });
    }
    else
    {
        app.UseExceptionHandler("/ServerError/500");
        app.UseStatusCodePagesWithReExecute("/ServerError/{0}");
    }

    app.Use(async (context, next) =>
    {
        if (context.Request.Path == "/")
        {
            context.Response.Redirect("/umbraco");
            return;
        }

        await next();
    });

    // Intercept favicon requests before Umbraco's static file handling
    app.UseMiddleware<LoginFaviconMiddleware>();

    app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        // u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseInstallerEndpoints();
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });
}

static bool TryAddOptionalJsonFile(string contentRoot, IConfigurationBuilder configBuilder, string? fileName, string logLabel)
{
    if (string.IsNullOrWhiteSpace(fileName))
    {
        return false;
    }

    var fullPath = Path.Combine(contentRoot, fileName);

    if (!File.Exists(fullPath))
    {
        return false;
    }

    configBuilder.AddJsonFile(fileName, optional: true, reloadOnChange: false);
    Console.WriteLine($"Loaded {logLabel}: {fileName}");
    return true;
}

// You can set a local env to add your own settings that override or enhance local
static string? GetOptionalPersonalConfigFile() => Environment.GetEnvironmentVariable("APPSETTINGS_OVERRIDE_FILE");

/// <summary>
/// Adds common security headers
/// </summary>
/// <remarks> See https://docs.nwebsec.com/en/latest/ and https://securityheaders.com/ for testing</remarks>
static void AddSecurityHeaders(IApplicationBuilder app, IWebHostEnvironment env)
{
    app.UseXContentTypeOptions();
    app.UseReferrerPolicy(opts => opts.NoReferrerWhenDowngrade());
    app.UseMiddleware<SecurityHeadersMiddleware>();

    app.UseMiddleware<BackOfficeContentSecurityPolicyMiddleware>();
    app.UseMiddleware<ContentSecurityPolicyMiddleware>();

    app.UseCookiePolicy(new CookiePolicyOptions
    {
        Secure = CookieSecurePolicy.Always
    });

    if (!env.IsDevelopment())
    {
        app.UseHsts(options => options.MaxAge(days: 365).IncludeSubdomains().Preload());
    }

    if (!env.IsProduction())
    {
        app.UseXRobotsTag(options => options.NoIndex().NoFollow());
    }

    Console.WriteLine("Added security headers");
}

// Adds a custom database configuration provider
static void AddDatabaseConfigurationProvider(WebApplicationBuilder builder, string connectionString)
{
    var encryptionKey = Environment.GetEnvironmentVariable(DatabaseSettingsConfig.EncryptionKeyName)
        ?? throw new InvalidOperationException($"The encryption key environment variable was not set in {DatabaseSettingsConfig.EncryptionKeyName}. Please consult internal documentation on how to set this.");

    builder.Configuration.Sources.Add(new DatabaseConfigurationSource(connectionString, builder.Environment.EnvironmentName, encryptionKey: encryptionKey));

    Console.WriteLine("Added DB config provider");
}
