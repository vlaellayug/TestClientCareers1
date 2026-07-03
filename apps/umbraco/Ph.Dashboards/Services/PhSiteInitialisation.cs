using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NPoco;
using Ph.BasePackage.Core;
using Ph.BasePackage.Services;
using Ph.Cognition.Translation.Models;
using Ph.Cognition.Translation.Services;
using Ph.Modules;
using Ph.SignalR;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Examine;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.Dashboards.Services
{
    /// <summary>
    /// Used to an initialise a new site. Be very careful, as this permanently changes data!
    /// </summary>
    public sealed class PhSiteInitialisation
    {
        // Contains a list of tables that can be truncated
        private static readonly Dictionary<string, string> tablesMap = new()
        {
            { "umbracoLog", "Umbraco Log table that contains the list of actions performed" },
            { "umbracoAudit", "Umbraco Audit table that records audit information against users" },
            { "umbracoRedirectUrl", "Umbraco Redirect URL table for storing redirect URLs" },
            { "JobAlert", "Job Alert table storing all job alert subscriptions" },
            { "JobAlertRun", "Job Alert Run table recording job alert sending executions" },
            { "JobAlertPendingSend", "Job Alert pending table" },
            { "OpenAITokenLog", "OpenAI Token Log table for logging OpenAI tokens" },
            { "Recognitions", "Recognitions table storing data around the recognitions module" },
            { "hdImportLog", "Import Log table for logging historical job imports" },
            { "hdAtsApplicationLog", "ATS Application Log table for job applications" },
            { "hdAtsApplicationLogMonthlyTotals", "ATS application aggregated totals" },
            { "hdAtsApplicationLogMonthlyErrors", "ATS application aggregated errors" },
        };

        // This dictionary represents the aliases to create default variations. The boolean flag, when true, indicates only mandatory properties are updated (otherwise all are)
        private static readonly Dictionary<string, bool> variationAliasesToCreate = new()
        {
            { "siteSettings", true },
            { "home", true },
            { "pageNotFound", false },
            { "siteMap", true },
            { "cookies", false },
            { "siteSearch", false },
            { "jobBoard", false },
            { "jobSaved", false },
            { "job", false },
            { "teamListing", true },
            { "locationListing", true },
            { "cookieCategory", false }
        };

        private static readonly string[] propertyAliasesToTranslate = ["heading", "strapline", "mastStrapline", "metaTitle", "summary", "notificationText", "cookieBannerHeading", "title"];
        private static readonly string[] propertyEditorsAllowTranslation = ["Umbraco.TextBox", "Umbraco.TextArea", "Ph.IconTextString", "Umbraco.Community.Contentment.TextInput"];

        private static bool hasTruncatedTables = false;
        private static bool hasRemovedMultilingual = false;
        private static bool hasRemovedOldVersions = false;
        private static bool hasRebuiltIndexes = false;
        private static bool hasBlankedDemoContent = false;
        private static bool hasDeletedTempContent = false;

        private readonly IScopeProvider scopeProvider;
        private readonly ILogger<PhSiteInitialisation> logger;
        private readonly IContentService contentService;
        private readonly IDomainService domainService;
        private readonly IContentTypeService contentTypeService;
        private readonly ILocalizationService localizationService;
        private readonly IIndexRebuilder indexRebuilder;
        private readonly IPublishedContentQuery contentQuery;
        private readonly MicrosoftTranslationService translationService;
        private readonly IPhHubClientService hubClientService;
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly IOptionsMonitor<HostingSettings> hostingSettingsOptions;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IPublishedValueFallback publishedValueFallback;
        private readonly IUmbracoDatabaseFactory umbracoDatabaseFactory;

        public PhSiteInitialisation(IContentService contentService, IDomainService domainService, ILocalizationService localizationService, IContentTypeService contentTypeService, ILogger<PhSiteInitialisation> logger, IPublishedContentQuery contentQuery, MicrosoftTranslationService translationService, IPhHubClientService hubClientService, IHttpContextAccessor httpContextAccessor, IOptionsMonitor<HostingSettings> hostingSettingOptions, IWebHostEnvironment webHostEnvironment, IPublishedValueFallback publishedValueFallback, IUmbracoDatabaseFactory umbracoDatabaseFactory, IIndexRebuilder indexRebuilder, IScopeProvider scopeProvider)
        {
            this.contentService = contentService;
            this.scopeProvider = scopeProvider;
            this.logger = logger;
            this.domainService = domainService;
            this.contentTypeService = contentTypeService;
            this.localizationService = localizationService;
            this.contentQuery = contentQuery;
            this.translationService = translationService;
            this.hubClientService = hubClientService;
            this.httpContextAccessor = httpContextAccessor;
            this.hostingSettingsOptions = hostingSettingOptions;
            this.webHostEnvironment = webHostEnvironment;
            this.publishedValueFallback = publishedValueFallback;
            this.indexRebuilder = indexRebuilder;
            this.umbracoDatabaseFactory = umbracoDatabaseFactory;
        }

        /// <summary>
        /// Intialises a site by deleting logs, removing old versions etc. BE CAREFUL
        /// </summary>
        /// <param name="removeMultilingual">Whether to remove all multilingual features so the site is single language - BE CAREFUL!</param>
        /// <remarks>
        /// You can only run this once per thread - check trace logs for additional info on what happens...
        /// </remarks>
        public async Task<string> InitialiseSite(bool removeMultilingual = false)
        {
            var results = new StringBuilder();

            await hubClientService.SendInfoAlertAsync("Starting Site Initialisation...");

            string message;

            if (!IsValidToRun())
            {
                message = "Cannot run the initialiser - check the Umbraco log for details...";
                await hubClientService.SendErrorAlertAsync(message);
                throw new InvalidOperationException(message);
            }

            if (!hasTruncatedTables)
            {
                hasTruncatedTables = await TruncateDatabaseTables();
                await hubClientService.SendInfoAlertAsync("Truncating log database tables");
                results.AppendLine("Truncating log database tables");
            }
            else
            {
                await hubClientService.SendWarningAlertAsync("Already truncated log tables so skipping...");
                results.AppendLine("Already truncated log tables so skipping...");
            }

            if (removeMultilingual)
            {
                if (!hasRemovedMultilingual)
                {
                    hasRemovedMultilingual = await RemoveMultiLingualVariants();
                    await hubClientService.SendInfoAlertAsync("Removed multilingual variations");
                    results.AppendLine("Removing multilingual variations");
                }
                else
                {
                    results.AppendLine("Warning! Already removed multilingual features so skipping...");
                    await hubClientService.SendWarningAlertAsync("Warning! Already removed multilingual features so skipping...");
                }
            }

            if (!hasBlankedDemoContent)
            {
                hasBlankedDemoContent = await BlankOutFields();
                await hubClientService.SendInfoAlertAsync("Blanking out demo content fields");
                results.AppendLine("Blanking out demo content fields");
            }
            else
            {
                await hubClientService.SendWarningAlertAsync("Already blanked out demo content from fields so skipping...");
                results.AppendLine("Warning! Already blanked out demo content from fields so skipping...");
            }

            if (!hasRemovedOldVersions)
            {
                hasRemovedOldVersions = await RemoveOldVersionsOfPages();
                await hubClientService.SendInfoAlertAsync("Removed old versions of pages");
                results.AppendLine("Removed old versions of pages");
            }
            else
            {
                await hubClientService.SendWarningAlertAsync("Already removed old versions of pages so skipping...");
                results.AppendLine("Warning! Already removed old versions of pages so skipping...");
            }

            if (!hasDeletedTempContent)
            {
                hasDeletedTempContent = await DeleteTempContent();
                await hubClientService.SendInfoAlertAsync("Deleted TEMP content directories");
                results.AppendLine("Deleted TEMP content directories");
            }
            else
            {
                await hubClientService.SendWarningAlertAsync("Already delete TEMP content directories so skipping...");
                results.AppendLine("Warning! Already delete TEMP content directories so skipping...");
            }

            if (!hasRebuiltIndexes)
            {
                hasRebuiltIndexes = await RebuildIndexes();
                await hubClientService.SendInfoAlertAsync("Rebuilt Examine indexes");
                results.AppendLine("Rebuilt Examine indexes");
            }
            else
            {
                results.AppendLine("Warning! Already started to rebuild indexes so skipping...");
                await hubClientService.SendWarningAlertAsync("Already started to rebuild indexes so skipping...");
            }

            await hubClientService.SendSuccessAlertAsync("Finished Site Initialisation");

            return results.ToString();
        }

        private bool IsValidToRun()
        {
            if (!hostingSettingsOptions.CurrentValue.Debug)
            {
                throw new InvalidOperationException("Not running the initialisation script as your are not running in dubug mode..");
            }

            string dbName = umbracoDatabaseFactory.ConnectionString ?? String.Empty;

            if (!dbName.InvariantContains("_Dev") && !dbName.InvariantContains("_Copy"))
            {
                throw new InvalidOperationException($"Not running the initialisation script as this ({dbName}) doesn't appear to be a development database...");
            }

            if (dbName.InvariantContains("JobBoard_v10") && !dbName.InvariantContains("_Copy"))
            {
                throw new InvalidOperationException($"Not running the initialisation script as this appears to be the default dev database - {dbName}");
            }

            if (httpContextAccessor.HttpContext != null && !httpContextAccessor.HttpContext.Request.IsLocal())
            {
                throw new InvalidOperationException("Not running the initialisation script as this doesn't appear to be running locally...");
            }

            return true;
        }

        /// <summary>
        /// Removes multi-lingual variants from doctypes as well as removing languages and domains [be careful!]
        /// </summary>
        public async Task<bool> RemoveMultiLingualVariants()
        {
            await logger.LiveLogInfoAsync(hubClientService, "About to remove domains...");

            foreach (var domain in this.domainService.GetAll(true))
            {
                this.domainService.Delete(domain);
                await logger.LiveLogSuccessAsync(hubClientService, $"Deleted domain {domain.DomainName}");
            }

            await logger.LiveLogInfoAsync(hubClientService, "About to remove variations on doctypes...");

            foreach (var ct in this.contentTypeService.GetAll())
            {
                ct.SetVariesBy(ContentVariation.Culture, false);
                this.contentTypeService.Save(ct);
            }

            await logger.LiveLogSuccessAsync(hubClientService, "Finished removing variations on doctypes...");

            await logger.LiveLogInfoAsync(hubClientService, "About to remove non-default languages...");

            foreach (var lang in this.localizationService.GetAllLanguages())
            {
                if (!lang.IsDefault)
                {
                    this.localizationService.Delete(lang);
                    logger.LogInformation("Deleted language {culture}", lang.CultureName);
                }
            }

            return true;
        }

        /// <summary>
        /// Removes old versions of pages (ie. previous content)
        /// </summary>
        /// <returns></returns>
        public async Task<bool> RemoveOldVersionsOfPages(int versionsToKeep = 0)
        {
            await logger.LiveLogInfoAsync(hubClientService, $"About to delete previous versions and keep {versionsToKeep}...");

            var contentVersioningService = new ContentVersioningService(this.contentService);

            if (versionsToKeep <= 0)
            {
                contentVersioningService.DeleteAllPreviousVersions();
            }
            else
            {
                contentVersioningService.DeletePreviousVersions(versionsToKeep);
            }

            await logger.LiveLogSuccessAsync(hubClientService, "Finished deleting all previous versions...");

            return true;
        }

        /// <summary>
        /// Truncates database tables that can be safely truncated
        /// </summary>
        public async Task<bool> TruncateDatabaseTables()
        {
            await logger.LiveLogInfoAsync(hubClientService, "About to truncate database tables...");

            using (var scope = this.scopeProvider.CreateScope())
            {
                foreach (var table in tablesMap)
                {
                    if (scope.SqlContext.SqlSyntax.DoesTableExist(scope.Database, table.Key))
                    {
                        await scope.Database.ExecuteAsync(new Sql($"TRUNCATE Table {table.Key};"));
                        await logger.LiveLogSuccessAsync(hubClientService, $"Truncated database table '{table.Key}' ({table.Value})");
                    }
                }

                scope.Complete();
            }

            return true;
        }

        /// <summary>
        /// Truncates a single table
        /// </summary>
        /// <param name="name">The name of the table to truncate</param>
        /// <returns>True when done; otherwise false</returns>
        public async Task<bool> TruncateTable(string name)
        {
            if (!tablesMap.ContainsKey(name))
            {
                await logger.LiveLogErrorAsync(hubClientService, $"The table name {name} is not in the list of permitted tables to be truncated!");
                return false;
            }

            using (var scope = this.scopeProvider.CreateScope())
            {
                if (scope.SqlContext.SqlSyntax.DoesTableExist(scope.Database, name))
                {
                    await scope.Database.ExecuteAsync(new Sql($"TRUNCATE Table {name};"));
                }

                scope.Complete();
            }

            return true;
        }

        /// <summary>
        /// Rebuilds Examine indexes
        /// </summary>
        /// <returns></returns>
        public async Task<bool> RebuildIndexes()
        {
            await logger.LiveLogInfoAsync(hubClientService, "About to rebuild Examine indexes...");

            this.indexRebuilder.RebuildIndexes(true);

            return true;
        }

        /// <summary>
        /// Deletes temp directory content
        /// </summary>
        /// <returns></returns>
        public async Task<bool> DeleteTempContent()
        {
            string[] dirs = ["umbraco/Data/", "umbraco/logs/", "umbraco/models/"];

            foreach (var dir in dirs)
            {
                var path = this.webHostEnvironment.MapPathContentRoot(dir);

                if (System.IO.Directory.Exists(path))
                {
                    try
                    {
                        System.IO.Directory.Delete(path, true);
                        await logger.LiveLogSuccessAsync(hubClientService, $"Deleted directory '{dir}'");
                    }
                    catch (Exception ex)
                    {
                        await logger.LiveLogErrorAsync(hubClientService, $"Error attempting to delete temp dir {dir}", ex);
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// This method blanks out "meta" fields that might have been completed on the demo site
        /// </summary>
        public async Task<bool> BlankOutFields()
        {
            await logger.LiveLogInfoAsync(hubClientService, "About to blank out old demo content..");

            var pages = contentQuery.ContentAtRoot().FirstOrDefault(x => x.ContentType.Alias.InvariantEquals("home"))?.Descendants().Where(x => !x.IsDocumentType("job")).Select(x => new ContentModelBase(x, publishedValueFallback)).ToList(); // gets all pages that are not jobs

            if (pages == null)
            {
                await logger.LiveLogWarningAsync(hubClientService, "Couldn't find any pages to blank out fields on...");

                return false;
            }

            // Site Settings

            var settings = pages.FirstOrDefault(x => x.ContentType.Alias.InvariantEquals("siteSettings")); // gets siteSettings, as this page is oh so special

            if (settings != null)
            {
                var content = contentService.GetById(settings.Id);

                if (content != null)
                {
                    BlankField(content, "analyticsID", string.Empty);

                    BlankField(content, "tagManagerID", string.Empty);

                    BlankField(content, "tagManagerIDUAT", string.Empty);

                    BlankField(content, "googleSiteVerification", string.Empty);

                    BlankField(content, "socialShareImage", string.Empty);

                    if (content.HasProperty(PhConstants.Content.EmbeddedScripts))
                    {
                        content.SetValue(PhConstants.Content.EmbeddedScripts, string.Empty);
                    }

                    contentService.SaveAndPublish(content);
                }
            }

            // Job Data Settings

            var jobDataSettings = pages.FirstOrDefault(x => x.ContentType.Alias.InvariantEquals("jobDataSettings"));

            if (jobDataSettings != null)
            {
                var content = contentService.GetById(jobDataSettings.Id);

                if (content != null)
                {
                    BlankField(content, "teams", null);

                    BlankField(content, "countries", null);

                    BlankField(content, "locations", null);

                    contentService.SaveAndPublish(content);
                }
            }

            // Company Data Settings

            var companyDataSettings = pages.FirstOrDefault(x => x.ContentType.Alias.InvariantEquals("companyDataSettings"));

            if (companyDataSettings != null)
            {
                var content = contentService.GetById(companyDataSettings.Id);

                if (content != null)
                {
                    BlankField(content, "companySectors", null);

                    BlankField(content, "companyRegion", null);

                    BlankField(content, "toneOfVoice", null);

                    BlankField(content, "culturalValues", null);

                    BlankField(content, "valueProposition", string.Empty);

                    contentService.SaveAndPublish(content);
                }
            }

            // Meta Stuff

            var pageToBlank = pages.Where(x => x.HasMetaTitle || !string.IsNullOrEmpty(x.MetaDescription) || x.HasValue(PhConstants.Content.EmbeddedScripts));

            if (!pageToBlank.Any())
            {
                await logger.LiveLogInfoAsync(hubClientService, "No content found that needs blanking...");
                return true;
            }

            int count = 0;

            foreach (var page in pageToBlank)
            {
                var content = contentService.GetById(page.Id);

                if (content != null)
                {
                    foreach (var culture in content.PublishedCultures)
                    {
                        await BlankProperty(content, PhConstants.Content.MetaTitle, culture);

                        await BlankProperty(content, PhConstants.Content.MetaDescription, culture);
                    }

                    await BlankProperty(content, PhConstants.Content.EmbeddedScripts, null); // invariant

                    var result = contentService.SaveAndPublish(content);

                    if (result.Success)
                    {
                        count++;
                    }
                }
            }

            await logger.LiveLogSuccessAsync(hubClientService, $"Blanked out {count} pages and removed demo content");

            return true;
        }

        private static void BlankField(IContent content, string alias, object? value = null)
        {
            if (content.HasProperty(alias))
            {
                content.SetValue(alias, value);
            }
        }

        private async Task BlankProperty(IContent content, string alias, string? culture)
        {
            try
            {
                if (content.HasProperty(alias) && content.GetValue(alias, culture)?.ToString()?.Length > 0)
                {
                    content.SetValue(alias, value: string.Empty, culture);
                    if (!string.IsNullOrEmpty(culture))
                    {
                        await hubClientService.SendInfoAlertAsync($"Blanking field {alias} for {culture}");
                    }
                    else
                    {
                        await hubClientService.SendInfoAlertAsync($"Blanking invariant field {alias}");
                    }
                }
            }
            catch (Exception ex)
            {
                await logger.LiveLogErrorAsync(hubClientService, $"Couldn't initialise property {alias} on content {content.Id}: {content.Name} for culture {culture} because Umbraco is a b1tch", ex);
            }
        }

        /// <summary>
        /// Gets a dictionary of page IDs and mandatory flag from a list of document type aliases
        /// </summary>
        /// <param name="aliases">The doc type aliases dicitionary</param>
        /// <returns>A dictionary containing page ID and whether only mandatory properties should be updated</returns>
        public Dictionary<int, bool> GetVariationPages(Dictionary<string, bool> aliases)
        {
            ArgumentNullException.ThrowIfNull(aliases);

            var requests = new Dictionary<int, bool>();

            foreach (var alias in aliases)
            {
                var contentType = contentTypeService.Get(alias.Key);

                if (contentType != null)
                {
                    var content = contentService.GetPagedOfType(contentType.Id, 0, 100, out long _, null!, null);

                    foreach (var page in content)
                    {
                        requests.Add(page.Id, alias.Value);
                    }
                }
            }

            return requests;
        }

        /// <summary>
        /// Gets a list of page IDs and the mandatory flag for the default pages to create. Doesn't change anything, just reports.
        /// </summary>
        /// <returns>A dictionary</returns>
        public Dictionary<int, bool> GetDefaultVariationPages()
        {
            return GetVariationPages(variationAliasesToCreate);
        }

        /// <summary>
        /// Creates page variants for the blog and related document types (blogCategory, blogAuthor etc)
        /// </summary>
        /// <param name="includePosts">Whether to create variations of existing posts (default is true)</param>
        /// <param name="onlyMandatory">If true, only mandatory properties are copied, otherwise all properties are copied (default is false)</param>
        /// <param name="overwrite">A flag indicating whether to overwrite current content if already created (default is false)</param>
        /// <returns>A message about what has happened</returns>
        public async Task<string> CreatePageVariationsForBlog(bool includePosts = true, bool onlyMandatory = false, bool overwrite = false, bool translate = false)
        {
            await hubClientService.SendInfoAlertAsync("About to create page variations for blog posts...");

            var dict = new Dictionary<string, bool>()
            {
                { "blog", onlyMandatory },
                { "blogCategory", onlyMandatory },
                { "blogAuthorsFolder", onlyMandatory },
                { "blogAuthor", onlyMandatory },
                { "blogRSSFeed", onlyMandatory }
            };

            if (includePosts)
            {
                dict.Add("blogPost", onlyMandatory);
            }

            var requests = GetVariationPages(dict);
            return await CreatePageVariations(requests, overwrite: overwrite, translate: translate);
        }

        /// <summary>
        /// Creates page variants for the Team and Team Listing pages
        /// </summary>
        /// <param name="onlyMandatory">If true, only mandatory properties are copied, otherwise all properties are copied (default is true)</param>
        /// <param name="overwrite">A flag indicating whether to overwrite current content if already created (default is false)</param>
        /// <param name="translate">Whether to use the Microsoft translator to translate translatable property values</param>
        /// <returns>A message about what has happened</returns>
        public async Task<string> CreatePageVariationsForTeams(bool onlyMandatory = true, bool overwrite = false, bool translate = false)
        {
            await hubClientService.SendInfoAlertAsync("About to create page variations for teams...");

            var dict = new Dictionary<string, bool>()
            {
                { "teamListing", onlyMandatory },
                { "team", onlyMandatory }
            };

            var requests = GetVariationPages(dict);
            return await CreatePageVariations(requests, overwrite: overwrite, translate: translate);
        }

        /// <summary>
        /// Creates page variants for the Location and Location listing pages
        /// </summary>
        /// <param name="onlyMandatory">If true, only mandatory properties are copied, otherwise all properties are copied (default is true)</param>
        /// <param name="overwrite">A flag indicating whether to overwrite current content if already created (default is false)</param>
        /// <param name="translate">Whether to use the Microsoft translator to translate translatable property values</param>
        /// <returns>A message about what has happened</returns>
        public async Task<string> CreatePageVariationsForLocations(bool onlyMandatory = true, bool overwrite = false, bool translate = false)
        {
            await hubClientService.SendInfoAlertAsync("About to create page variations for locations...");

            var dict = new Dictionary<string, bool>()
            {
                { "locationListing", onlyMandatory },
                { "location", onlyMandatory }
            };

            var requests = GetVariationPages(dict);
            return await CreatePageVariations(requests, overwrite: overwrite, translate: translate);
        }

        /// <summary>
        /// Creates page variants for the Widgets
        /// </summary>
        /// <param name="onlyMandatory">If true, only mandatory properties are copied, otherwise all properties are copied (default is false)</param>
        /// <param name="overwrite">A flag indicating whether to overwrite current content if already created (default is false)</param>
        /// <param name="translate">Whether to use the Microsoft translator to translate translatable property values</param>
        /// <returns>A message about what has happened</returns>
        public async Task<string> CreatePageVariationsForWidgets(bool onlyMandatory = false, bool overwrite = false, bool translate = false)
        {
            await hubClientService.SendInfoAlertAsync("About to create page variations for widgets...");

            var dict = new Dictionary<string, bool>()
            {
                { "widgetCallToAction", onlyMandatory },
                { "widgetIcons", onlyMandatory }
            };

            var requests = GetVariationPages(dict);
            return await CreatePageVariations(requests, overwrite: overwrite, translate: translate);
        }

        /// <summary>
        /// Takes a content type alias and a flag and then creates variations for all pages that use that alias by copying content to it from the default language page.
        /// The flag indicates whether only mandatory fields are copied or whether all fields are copied.
        /// </summary>
        /// <param name="alias">The document type alias</param>
        /// <param name="onlyMandatory">If true, only mandatory properties are copied, otherwise all properties are copied (default is false)</param>
        /// <param name="overwrite">A flag indicating whether to overwrite current content if already created (default is false)</param>
        /// <param name="translate">Whether to use the Microsoft translator to translate translatable property values</param>
        /// <returns>A message about what has happened</returns>
        public async Task<string> CreatePageVariationsFor(string alias, bool onlyMandatory = false, bool overwrite = false, bool translate = false)
        {
            if (string.IsNullOrEmpty(alias))
            {
                return "Alias was empty";
            }

            await hubClientService.SendInfoAlertAsync($"About to create page variations for '{alias}'...");

            var dict = new Dictionary<string, bool>()
            {
                {  alias, onlyMandatory }
            };

            var requests = GetVariationPages(dict);
            return await CreatePageVariations(requests, overwrite: overwrite, translate: translate);
        }

        /// <summary>
        /// Takes a dictionary containing a content type alias and a flag and then creates variations for all pages that use that alias by copying content to it from the default language page.
        /// The flag indicates whether only mandatory fields are copied or whether all fields are copied.
        /// </summary>
        /// <param name="aliases">The list of aliases</param>
        /// <param name="overwrite">A flag indicating whether to overwrite current content if already created (default is false)</param>
        /// <param name="translate">Whether to use the Microsoft translator to translate translatable property values</param>
        /// <returns>A message about what has happened</returns>
        public async Task<string> CreatePageVariations(Dictionary<string, bool> aliases, bool overwrite = false, bool translate = false)
        {
            var requests = GetVariationPages(aliases);
            return await CreatePageVariations(requests, overwrite: overwrite, translate: translate);
        }

        /// <summary>
        /// Creates the default page variations which are the required pages for the site to work eg. Site Settings, Home, Page Not Found, Job Board etc.
        /// </summary>
        /// <param name="overwrite">A flag indicating whether to overwrite current content if already created (default is false)</param>
        /// <param name="translate">Whether to use the Microsoft translator to translate translatable property values</param>
        /// <returns>A message about what has happened</returns>
        public async Task<string> CreateDefaultPageVariations(bool overwrite = false, bool translate = false)
        {
            var requests = GetDefaultVariationPages();
            return await CreatePageVariations(requests, overwrite: overwrite, translate: translate);
        }

        /// <summary>
        /// Takes a dictionary consisting of page Ids and a boolean value to indicate whether only mandatory fields should be copied from the default language.
        /// It then iterates over ever culture variation for the page and copies the content. If the mandatory flag is set then only mandatory fields are copied.
        /// It then creates each page variant and publishes it.
        /// </summary>
        /// <param name="requests">The list of requests - each request is a page ID and whether to only populate mandatory fields from the default language</param>
        /// <param name="overwrite">A flag indicating whether to overwrite current content if already created (default is false)</param>
        /// <param name="translate">Whether to use the Microsoft translator to translate translatable property values</param>
        /// <returns>A message about what has happened</returns>
        public async Task<string> CreatePageVariations(Dictionary<int, bool> requests, bool overwrite = false, bool translate = false)
        {
            ArgumentNullException.ThrowIfNull(requests);

            var output = new StringBuilder();
            string message;

            var defaultCulture = localizationService.GetAllLanguages().First(x => x.IsDefault).IsoCode;
            var cultures = localizationService.GetAllLanguages().Select(x => x.IsoCode);

            message = string.Format("Default Culture: {0}, Cultures: {1}, Overwrite: {2}\n\n", defaultCulture, string.Join(", ", cultures), overwrite);
            output.Append(message);
            await hubClientService.SendInfoAlertAsync(message);

            foreach (var request in requests)
            {
                int id = request.Key;
                var document = contentService.GetById(id);

                if (document != null)
                {
                    message = string.Format("\nDocument: {0}: {1} ({2})\n", document.Id, document.Name, document.ContentType.Alias);
                    output.Append(message);
                    await hubClientService.SendInfoAlertAsync(message);

                    foreach (var culture in cultures)
                    {
                        try
                        {
                            if (overwrite == false && document.AvailableCultures.InvariantContains(culture))
                            {
                                message = string.Format("Culture: {0} - skipping as already exists...\n", culture);
                                output.AppendFormat(message);
                                continue;
                            }

                            string? documentName = null;

                            if (translate)
                            {
                                documentName = await TranslateValue(document.Name ?? string.Empty, defaultCulture, culture);
                            }

                            document.SetCultureName(documentName ?? document.Name, culture);

                            Func<IProperty, bool> whereClause;

                            if (request.Value)
                            {
                                whereClause = p => p.PropertyType.Mandatory && p.PropertyType.Variations.VariesByCulture() && p.GetValue(culture) == null;
                            }
                            else
                            {
                                whereClause = p => p.PropertyType.Variations.VariesByCulture() && p.GetValue(culture) == null;
                            }

                            foreach (var prop in document.Properties.Where(whereClause))
                            {
                                var defaultValue = prop.GetValue(defaultCulture);

                                if (defaultValue != null)
                                {
                                    if (translate && IsTranslatable(prop) && defaultValue != null)
                                    {
                                        string? translatedValue = await TranslateValue(defaultValue.ToString() ?? string.Empty, defaultCulture, culture);

                                        translatedValue ??= defaultValue.ToString();

                                        document.SetValue(prop.Alias, translatedValue, culture);

                                        await Task.Delay(500);
                                    }
                                    else
                                    {
                                        document.SetValue(prop.Alias, defaultValue, culture);
                                    }

                                    message = string.Format("Culture: {0}, Alias: {1} {2}\n", culture, prop.Alias, request.Value ? "(*)" : "");

                                    output.Append(message);
                                }
                            }

                            var result = contentService.SaveAndPublish(document, culture);

                            message = string.Format("Result {0}: {1}\n\n", culture, result.Result);
                            output.Append(message);

                            if (result.Success)
                            {
                                await hubClientService.SendSuccessAlertAsync(message);
                            }
                            else
                            {
                                await hubClientService.SendWarningAlertAsync(message);
                            }
                        }
                        catch (NotSupportedException ex)
                        {
                            message = string.Format("Couldn't create culture for {0} {1}. Probably not a variant - {2}\n", culture, document.ContentType.Alias, ex.Message);
                            output.Append(message);
                            await hubClientService.SendErrorAlertAsync(message);
                        }
                        catch (Exception ex)
                        {
                            message = string.Format("Couldn't create culture for {0} {1} - {2}\n", culture, document.ContentType.Alias, ex.Message);
                            output.Append(message);
                            await hubClientService.SendErrorAlertAsync(message);
                        }
                    }
                }
                else
                {
                    message = string.Format("Couldn't find content for Id {0} so skipping\n", id);
                    output.Append(message);
                    await hubClientService.SendWarningAlertAsync(message);
                }
            }

            await hubClientService.SendSuccessAlertAsync("Finished Creating Page Variations");

            return output.ToString();
        }

        /// <summary>
        /// Copies the pages from one site language to another
        /// </summary>
        /// <param name="fromCulture">The language code to copy from</param>
        /// <param name="toCulture">The language code to copy to</param>
        /// <param name="copyPages">Whether to copy pages (content). Default is true.</param>
        /// <param name="translate">Whether to use the Microsoft translator to translate translatable property values</param>
        /// <param name="reportOnly">When true it just reports and doesn't change anything</param>
        /// <param name="createDomain">Creates a matching domain on the home page, based on the <paramref name="toCulture"/></param>
        /// <returns>Some text indicating what happened</returns>
        public async Task<string> CopySite(string fromCulture, string toCulture, bool copyPages = true, bool translate = false, bool reportOnly = false, bool createDomain = true)
        {
            await hubClientService.SendInfoAlertAsync($"About to copy site from '{fromCulture}' to '{toCulture}'...");

            if (reportOnly)
            {
                await hubClientService.SendWarningAlertAsync("Report Only is True so no changes will be made...");
            }

            var output = new StringBuilder();
            string message;

            if (string.IsNullOrEmpty(fromCulture) || string.IsNullOrEmpty(toCulture))
            {
                message = "You need to supply both 'fromCulture' and a 'toCulture' values";
                output.AppendLine(message);
                await hubClientService.SendInfoAlertAsync(message);
                return output.ToString();
            }

            var home = contentService.GetRootContent().FirstOrDefault(x => x.ContentType.Alias.InvariantEquals("home"));

            if (home == null)
            {
                await hubClientService.SendErrorAlertAsync("Home page cannot be found!!!");
                return "Home was null!";
            }

            if (!home.IsCultureAvailable(fromCulture))
            {
                message = $"The culture '{fromCulture}' wasn't found on the home page ({home.Id}) of the site. Make sure the language is available and has been published.";
                output.AppendLine(message);
                await hubClientService.SendInfoAlertAsync(message);
            }

            ILanguage? fromLanguage, toLanguage;

            try
            {
                fromLanguage = localizationService.GetLanguageByIsoCode(fromCulture);
            }
            catch (Exception ex)
            {
                message = $"Could not find the 'fromCulture' of '{fromCulture}' in the site languages. Check the language has been created.\n({ex.Message})";
                output.AppendLine(message);
                await hubClientService.SendInfoAlertAsync(message);
                return output.ToString();
            }

            try
            {
                toLanguage = localizationService.GetLanguageByIsoCode(toCulture);
            }
            catch (Exception ex)
            {
                message = $"Could not find the 'toCulture' of '{toCulture}' in the site languages. Check the language has been created.\n({ex.Message})";
                output.AppendLine(message);
                await hubClientService.SendInfoAlertAsync(message);
                return output.ToString();
            }

            await hubClientService.SendInfoAlertAsync("Checking domains...");

            var domain = domainService.GetAll(true).FirstOrDefault(x => x.LanguageIsoCode == toCulture);

            if (domain == null && createDomain && toLanguage != null)
            {
                domain = new UmbracoDomain("/" + toCulture.ToLowerInvariant())
                {
                    LanguageId = toLanguage.Id,
                    RootContentId = home.Id
                };

                domainService.Save(domain);
                await hubClientService.SendInfoAlertAsync($"Created new domain {domain} for '{toCulture}'");
            }
            else if (domain == null && !createDomain)
            {
                message = $"Could not find a domain mapped to the to culture of '{toCulture}' and parameter 'createDomain' is 'false' - please check it has been bound to the home page in Culture & Hostnames in Umbraco.";
                output.AppendLine(message);
                await hubClientService.SendInfoAlertAsync(message);
                return output.ToString();
            }

            if (copyPages)
            {
                await hubClientService.SendInfoAlertAsync("About to copy pages...");

                var pages = contentService.GetPagedDescendants(home.Id, 0, int.MaxValue, out long pagesCount).ToList();
                pages.Insert(0, home);

                message = $"Copying around {pagesCount} pages from '{fromCulture}' ({fromLanguage?.CultureName}) to '{toCulture}' ({toLanguage?.CultureName}):\n";
                output.AppendLine(message);
                await hubClientService.SendInfoAlertAsync(message);

                if (reportOnly)
                {
                    message = "Set to report only - no changes will be published...\n";
                    output.AppendLine(message);
                    await hubClientService.SendInfoAlertAsync(message);
                }

                message = $"The home page {home.Id} contains {pagesCount} pages...\n";
                output.AppendLine(message);
                await hubClientService.SendInfoAlertAsync(message);

                foreach (var document in pages)
                {
                    if (document.ContentType.VariesByCulture() && document.IsCultureAvailable(fromCulture))
                    {
                        string? cultureName = document.GetCultureName(fromCulture) ?? document.Name;

                        string? documentName = null;

                        if (translate)
                        {
                            documentName = await TranslateValue(cultureName ?? string.Empty, fromCulture, toCulture);
                        }
                        else
                        {
                            documentName = cultureName;
                        }

                        document.SetCultureName(documentName ?? document.Name, toCulture);

                        int updatedPropsCount = 0;

                        foreach (var prop in document.Properties.Where(p => p.PropertyType.VariesByCulture()))
                        {
                            var value = prop.GetValue(fromCulture);

                            if (value != null)
                            {
                                if (translate && IsTranslatable(prop))
                                {
                                    string? translatedValue = await TranslateValue(value.ToString() ?? "", fromCulture, toCulture);

                                    await Task.Delay(500);

                                    translatedValue ??= value.ToString();

                                    document.SetValue(prop.Alias, translatedValue, toCulture);
                                }
                                else
                                {
                                    document.SetValue(prop.Alias, value, toCulture);
                                }

                                updatedPropsCount++;
                            }
                        }

                        bool isPublished = document.IsCulturePublished(fromCulture);
                        string publishStatus = isPublished ? "Published" : "UnPublished";

                        message = $"Page '{documentName}' ({document.Name}) [{document.Id}] - updated {updatedPropsCount} properties for '{toCulture}' - currently {publishStatus}";
                        output.AppendLine(message);
                        await hubClientService.SendInfoAlertAsync(message);

                        if (!reportOnly)
                        {
                            // if document being cloned is published
                            if (isPublished)
                            {
                                var result = contentService.SaveAndPublish(document, toCulture);
                                message = string.Format("Published Result {0}: {1}\n\n", toCulture, result.Result);
                                output.Append(message);

                                if (result.Success)
                                {
                                    await hubClientService.SendSuccessAlertAsync(message);
                                }
                                else
                                {
                                    await hubClientService.SendErrorAlertAsync(message);
                                }
                            }
                            else
                            {
                                // it's not published so just save
                                var result = contentService.Save(document);
                                message = string.Format("Saved Result {0}: {1}\n\n", toCulture, result.Result);
                                output.Append(message);

                                if (result.Success)
                                {
                                    await hubClientService.SendSuccessAlertAsync(message);
                                }
                                else
                                {
                                    await hubClientService.SendErrorAlertAsync(message);
                                }
                            }
                        }
                    }
                }
            }

            await hubClientService.SendSuccessAlertAsync($"Finished copying site from '{fromCulture}' to '{toCulture}'.");

            return output.ToString();
        }

        /// <summary>
        /// Copies the pages from the default language to another language
        /// </summary>
        /// <param name="toCulture">The language code to copy to</param>
        /// <param name="copyPages">Whether to copy pages (content). Default is true.</param>
        /// <param name="translate">Whether to use the Microsoft translator to translate translatable property values</param>
        /// <param name="reportOnly">When true it just reports and doesn't change anything</param>
        /// <param name="createDomain">Creates a matching domain on the home page, based on the <paramref name="toCulture"/></param>
        /// <returns>Some text indicating what happened</returns>
        public async Task<string> CopySiteFromDefaultLanguage(string toCulture, bool copyPages = true, bool translate = false, bool reportOnly = false, bool createDomain = true)
        {
            var defaultCulture = localizationService.GetAllLanguages().First(x => x.IsDefault).IsoCode;

            return await CopySite(defaultCulture, toCulture, copyPages: copyPages, translate: translate, reportOnly: reportOnly, createDomain: createDomain);
        }

        /// <summary>
        /// Unpublishes all the pages in a given language
        /// </summary>
        /// <param name="culture">The language culture code to unpublish</param>
        /// <param name="reportOnly">When true it just reports and doesn't change anything</param>
        /// <returns>Some text indicating what happened</returns>
        public async Task<string> UnpublishSite(string culture, bool reportOnly = false)
        {
            if (reportOnly)
            {
                await hubClientService.SendWarningAlertAsync("Report Only is True so no changes will be made...");
            }

            await hubClientService.SendInfoAlertAsync($"About to unpublish {culture}");

            var output = new StringBuilder();
            string message;

            if (string.IsNullOrEmpty(culture))
            {
                message = "You need to supply a culture...";
                output.AppendLine(message);
                await hubClientService.SendInfoAlertAsync(message);
                return output.ToString();
            }

            var home = contentService.GetRootContent().FirstOrDefault(x => x.ContentType.Alias.InvariantEquals("home"));

            if (home == null)
            {
                await hubClientService.SendErrorAlertAsync("Home page cannot be found!!!");
                return "Home was null!";
            }

            if (!home.IsCultureAvailable(culture))
            {
                message = $"The culture '{culture}' wasn't found on the home page ({home.Id}) of the site. Make sure the language is available and has been published.";
                await hubClientService.SendInfoAlertAsync(message);
                output.AppendLine(message);
            }

            if (reportOnly)
            {
                message = "Set to report only - no pages will be un-published...\n";
                await hubClientService.SendInfoAlertAsync(message);
                output.AppendLine(message);
            }

            var pages = contentService.GetPagedDescendants(home.Id, 0, int.MaxValue, out long pagesCount).ToList();
            pages.Insert(0, home);

            message = $"Unpublishing pages for culture '{culture}':\n";
            output.AppendLine(message);
            await hubClientService.SendInfoAlertAsync(message);

            foreach (var document in pages)
            {
                if (document.ContentType.VariesByCulture() && document.IsCultureAvailable(culture))
                {
                    message = $"Page '{document.Name}' ({document.Id}) - unpublished '{culture}' variant.";
                    output.AppendLine(message);
                    await hubClientService.SendInfoAlertAsync(message);

                    if (!reportOnly)
                    {
                        var result = contentService.Unpublish(document, culture);

                        message = string.Format("Result {0}: {1}\n\n", culture, result.Result);
                        output.AppendFormat(message);
                        await hubClientService.SendInfoAlertAsync(message);
                    }
                }
            }

            await hubClientService.SendSuccessAlertAsync($"Finished unpublishing {culture}");

            return output.ToString();
        }

        /// <summary>
        /// Gets a list of tables that can be truncated on demand (including the row count)
        /// </summary>
        /// <returns>A dictionary where the table name is the key and the description the value</returns>
        public async Task<Dictionary<string, string>> GetTablesThatCanBeTruncated()
        {
            Dictionary<string, string> tablesList = new(tablesMap.Count);

            using (var scope = this.scopeProvider.CreateScope(autoComplete: true))
            {
                foreach (var table in tablesMap)
                {
                    if (scope.SqlContext.SqlSyntax.DoesTableExist(scope.Database, table.Key))
                    {
                        int count = await scope.Database.ExecuteScalarAsync<int>(new Sql($"SELECT COUNT(*) FROM {table.Key};"));
                        tablesList.Add(table.Key, table.Value + $" ({count})");
                    }
                }

                scope.Complete();
            }

            return tablesList;
        }

        /// <summary>
        /// Checks if the property is able to be translated
        /// </summary>
        /// <param name="prop">The property</param>
        /// <returns>True if it is in the allowed aliases and property editor types</returns>
        private static bool IsTranslatable(IProperty prop)
        {
            return propertyAliasesToTranslate.InvariantContains(prop.Alias) && propertyEditorsAllowTranslation.InvariantContains(prop.PropertyType.PropertyEditorAlias);
        }

        private async Task<string?> TranslateValue(string value, string from, string to)
        {
            var response = await translationService.TranslateTextAsync(new TranslationRequest(value), to, from: from);

            if (response.Success)
            {
                return response.Model.FirstOrDefault()?.Translations.Select(x => x.Text).FirstOrDefault();
            }
            else
            {
                await hubClientService.SendErrorAlertAsync($"Could not translate '{value}' from {from} to {to}. {response.StatusCode} {response.StatusReason}");
            }

            return null;
        }
    }
}
