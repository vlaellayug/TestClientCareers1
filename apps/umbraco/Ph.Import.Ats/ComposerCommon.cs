using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.Import.Ats.DefaultServices;
using Ph.Import.Core;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.JobsBoard.Services;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Events.Beamery;
using Ph.Rest;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Composing;

namespace Ph.Import.Ats
{
    /// <summary>
    /// This registers the core, common services that are used across ALL imports and index providers.
    /// These are registered directly in the Umbraco DI container, so they are available to all ATS providers.
    /// Don't duplicate these in the ATS specific composers.
    /// </summary>
    [ComposeBefore(typeof(IndexProviderComposer))]
    [ComposeBefore(typeof(AtsProviderComposer))]
    public sealed class ComposerCommon : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<ImportConfig>(builder.Config.GetPhSection(ImportConfig.ConfigSectionName)); // configure the import config

            builder.Services.Configure<HtmlCleanerOptions>(builder.Config.GetPhSection(HtmlCleanerOptions.ConfigSectionName)); // configure the HTML cleaner options

            builder.Services.AddSingleton<IHashCodeGenerator, SystemHashCodeGenerator>(); // you can also use NewtonsoftHashCodeGenerator

            builder.Services.AddSingleton<EmptyTokenService>(); // used for auth services that don't require any token

            builder.Services.AddSingleton<IHtmlCleaner, DefaultHtmlCleaner>(); // the default service for cleaning HTML from ATS

            builder.Services.AddSingleton<IImportHubClientService, ImportHubClientService>(); // the signalR hub used by the import

            builder.Services.TryAddTransient<IJobJsonService, DefaultJobJsonService>(); // this can be overriden for a particular ATS

            builder.Services.TryAddTransient<IAtsConfigService, DefaultAtsConfigService>(); // this can also be overriden for a particular ATS

            builder.Services.TryAddTransient<IRawAtsResponseService, DefaultRawAtsResponseService>(); // this can also be overriden for a particular ATS

            builder.Services.TryAddSingleton<IImportLogService, DatabaseImportLogService>(); // used for logging import responses to the DB

            builder.Services.TryAddTransient<IIntegrationInfoService, DefaultIntegrationService>(); // this can be overriden by a particular ATS

            builder.Services.TryAddTransient<IApplicationsService, DefaultApplicationDataService>(); // this can be overriden by a particular ATS

            builder.Services.TryAddTransient<ICandidateDataService, DefaultCandidateDataService>(); // this can be overriden by a particular ATS

            builder.Services.TryAddSingleton<IApplicationUrlService, DefaultApplicationUrlService>(); // this can be overriden for a particular ATS

            builder.Services.TryAddSingleton<IImportCapabilitiesService, DefaultImportCapabilitiesService>(); // default: no signal support — overridden by ATS composers that implement IExternalDataWithSignals
        }
    }
}