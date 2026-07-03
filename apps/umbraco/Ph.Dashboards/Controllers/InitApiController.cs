using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Ph.Dashboards.Sections;
using Ph.Dashboards.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    [PluginController(InitialisationTreeSettings.PluginAreaName)]
    public sealed class InitApiController : UmbracoAuthorizedJsonController
    {
        private readonly PhSiteInitialisation initialisationService;
        private readonly IPhHubClientService hubClientService;
        private readonly ILocalizationService localizationService;
        private readonly IWebHostEnvironment environment;

        public InitApiController(PhSiteInitialisation initialisationService, IPhHubClientService hubClientService, ILocalizationService localizationService, IWebHostEnvironment environment)
        {
            this.initialisationService = initialisationService ?? throw new ArgumentNullException(nameof(initialisationService));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
            this.environment = environment;
        }

        /// <summary>
        /// Creates the default page variations for a site
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhInit/InitApi/CreateDefaultVariations?overwrite=false&translate=true
        /// </remarks>
        [HttpPost]
        public async Task<string> CreateDefaultVariations(bool overwrite = false, bool translate = false)
        {
            var result = await this.initialisationService.CreateDefaultPageVariations(overwrite: overwrite, translate: translate);
            await hubClientService.SendSuccessAlertAsync("Creation of default page variations complete");
            return result;
        }

        /// <summary>
        /// Creates page variations for the given page type
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhInit/InitApi/CreateTeamVariations?pageType=team&onlyMandatory=true&overwrite=false&translate=true
        /// </remarks>
        [HttpPost]
        public async Task<string> CreateVariationsFor(string pageType, bool onlyMandatory = true, bool overwrite = false, bool translate = false)
        {
            await hubClientService.SendInfoAlertAsync($"About to create page variations for {pageType} content. Only Mandatory: {onlyMandatory}, Overwrite: {overwrite}, Translate: {translate}");

            switch (pageType)
            {
                case "team":
                    return await this.initialisationService.CreatePageVariationsForTeams(onlyMandatory: onlyMandatory, overwrite: overwrite, translate: translate);

                case "location":
                    return await this.initialisationService.CreatePageVariationsForLocations(onlyMandatory: onlyMandatory, overwrite: overwrite, translate: translate);

                case "blog":
                    return await this.initialisationService.CreatePageVariationsForBlog(onlyMandatory: onlyMandatory, overwrite: overwrite, translate: translate);

                case "widgets":
                    return await this.initialisationService.CreatePageVariationsForWidgets(onlyMandatory: onlyMandatory, overwrite: overwrite, translate: translate);

                default:
                    await hubClientService.SendErrorAlertAsync($"Error! Unsupported Page Type ({pageType})");
                    return $"Error! Unsupported Page Type ({pageType})";
            }
        }

        /// <summary>
        /// Creates page variations for the given document type alias
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhInit/InitApi/CreateVariationsByAlias?aliascontentPage&onlyMandatory=true&overwrite=false&translate=true
        /// </remarks>
        [HttpPost]
        public async Task<string> CreateVariationsByAlias(string alias, bool onlyMandatory = true, bool overwrite = false, bool translate = false)
        {
            await hubClientService.SendInfoAlertAsync($"Creating Page Variations for '{alias}'...");

            return await this.initialisationService.CreatePageVariationsFor(alias, onlyMandatory: onlyMandatory, overwrite: overwrite, translate: translate);
        }

        /// <summary>
        /// Intialises a new site
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhInit/InitApi/InitialiseSite
        /// </remarks>
        [HttpPost]
        public async Task<string> InitialiseSite()
        {
            if (environment.IsProduction())
            {
                await hubClientService.SendErrorAlertAsync("For safety, this feature cannoy be run in Production");
                return "For safety, this feature can only be run locally or on UAT";
            }

            try
            {
                return await this.initialisationService.InitialiseSite(removeMultilingual: false);
            }
            catch (Exception ex)
            {
                await hubClientService.SendErrorAlertAsync(ex.Message, ex);
                return "An error occurred: " + ex.Message;
            }
        }

        /// <summary>
        /// Intialises a new site
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhInit/InitApi/RemovePreviousVersions
        /// </remarks>
        [HttpPost]
        public async Task<string> RemovePreviousVersions(int versionsToKeep)
        {
            try
            {
                return (await this.initialisationService.RemoveOldVersionsOfPages(versionsToKeep)) ? $"Old versions removed. Kept {versionsToKeep}." : "An issue occured removing old versions - check logs." ;
            }
            catch (Exception ex)
            {
                await hubClientService.SendErrorAlertAsync(ex.Message, ex);
                return "An error occurred: " + ex.Message;
            }
        }

        /// <summary>
        /// Gets all site languages
        /// </summary>
        /// <returns>See /Umbraco/backoffice/PhInit/InitApi/GetAllLanguages</returns>
        public IEnumerable<ILanguage> GetAllLanguages()
        {
            return this.localizationService.GetAllLanguages();
        }

        /// <summary>
        /// Gets the list of tables that can be truncated (key is table, value is description)
        /// </summary>
        /// <returns>See /Umbraco/backoffice/PhInit/InitApi/GetTablesToTruncate</returns>
        public async Task<Dictionary<string, string>> GetTablesToTruncate()
        {
            return await this.initialisationService.GetTablesThatCanBeTruncated();
        }

        /// <summary>
        /// Truncates the passed table
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhInit/InitApi/TruncateTable?table=xxxx
        /// </remarks>
        [HttpPost]
        public async Task<string> TruncateTable(string table)
        {
            try
            {
                return (await this.initialisationService.TruncateTable(table)) ? $"Truncated the table '{table}' successfully. All data removed." : $"An issue occured truncating the table '{table}' - check logs.";
            }
            catch (Exception ex)
            {
                await hubClientService.SendErrorAlertAsync(ex.Message, ex);
                return $"An error occurred when attempting to truncate the table '{table}': {ex.Message}";
            }
        }

        /// <summary>
        /// Creates a new site by copying the pages from one culture to another
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhInit/InitApi/CopySite?from=en&to=fr&copyPages=true&translate=true&reportOnly=false&createDomain=false
        /// </remarks>
        [HttpPost]
        public async Task<string> CopySite(string from, string to, bool copyPages = true, bool translate = false, bool reportOnly = false, bool createDomain = true)
        {
            return await this.initialisationService.CopySite(fromCulture: from, toCulture: to, copyPages: copyPages, translate: translate, reportOnly: reportOnly, createDomain: createDomain);
        }
    }
}
