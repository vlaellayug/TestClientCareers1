using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.EasyApply.Api.Configuration;
using Ph.EasyApply.Api.Filters;
using Ph.EasyApply.Api.Logging;
using Ph.EasyApply.Api.Logging.Models;
using Ph.EasyApply.Api.Services;
using Umbraco.Cms.Core.Composing;

namespace Ph.EasyApply.Api
{
    /// <summary>
    /// Registers services with DI
    /// </summary>
    internal class Composer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            /* Swagger */

            builder.Services.AddHdApplicationApiSwagger();

            /* Services */

            builder.Services.AddScoped<IApplicationSubmissionAuditWriter, ApplicationSubmissionAuditWriter>();
            builder.Services.AddScoped<IApplicationSubmissionService, ApplicationSubmissionService>();
            builder.Services.AddScoped<ISubmissionGroupProvider, SubmissionGroupProvider>();

            /* Diagnostic: inbound payload logging (non-production, opt-in) */

            builder.Services.Configure<InboundPayloadLoggingOptions>(
                builder.Config.GetPhSection(InboundPayloadLoggingOptions.ConfigSectionName));
            builder.Services.AddScoped<IInboundPayloadLogger, InboundPayloadLogger>();

            /* Filters */

            builder.Services.AddScoped<ConditionalAntiforgeryFilter>();
            builder.Services.AddScoped<ApplicationApiExceptionFilter>();
            builder.Services.AddScoped<ApplicationApiModelStateValidationFilter>();
        }
    }
}
