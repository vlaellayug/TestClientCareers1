using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.Gts.Api.Services;
using Umbraco.Cms.Core.Composing;

namespace Ph.Gts.Api.Composers
{
    /// <summary>
    /// Registers the GTS services to DI
    /// </summary>
    public sealed class GtsComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<GtsConfig>(builder.Config.GetPhSection(GtsConfig.ConfigSectionName));

            builder.Services.AddSingleton<GtsClientBuilderService>();

            builder.Services.AddSingleton<GtsJobService>();

            builder.Services.AddSingleton<GtsCompanyService>();

            builder.Services.AddSingleton<GtsTenantService>();

            builder.Services.AddSingleton<GtsEventService>();

            builder.Services.AddSingleton<GtsIdMapperService>();

            builder.Services.AddScoped<GtsSearchBuilder>();

            builder.Services.AddScoped<GtsSearchService>();
        }
    }
}
