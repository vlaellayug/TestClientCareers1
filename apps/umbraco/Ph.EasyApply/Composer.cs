using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.EasyApply.Abstractions.Services;
using Ph.EasyApply.Configuration;
using Ph.EasyApply.CvParsing;
using Ph.EasyApply.CvParsing.OpenAI;
using Ph.EasyApply.CvParsing.Text;
using Ph.EasyApply.GenericApi.Services;
using Umbraco.Cms.Core.Composing;

namespace Ph.EasyApply
{
    /// <summary>
    /// Registers generic application orchestration and source services, such as CV parsing and text extraction
    /// </summary>
    internal sealed class Composer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<MockApplicationGeneratorConfig>(builder.Config.GetPhSection(MockApplicationGeneratorConfig.ConfigSectionName));
            builder.Services.AddTransient<IApplicationApiOrchestrator, ApplicationApiOrchestrator>();
            builder.Services.AddTransient<IApplicationFormDiskCacheService, ApplicationFormDiskCacheService>();
            builder.Services.AddTransient<IApplicationCompletionDataService, ApplicationCompletionDataService>();
            builder.Services.AddTransient<IApplicationMockSubmissionGenerator, ApplicationMockSubmissionGenerator>();
            builder.Services.AddTransient<IApplicationCvParsingService, ApplicationCvParsingService>();
            builder.Services.AddTransient<IApplicationCvParser, OpenAiCvParser>();
            builder.Services.AddSingleton<OpenAICvClientFactory>();
            builder.Services.AddSingleton<ITextExtractionServiceFactory, TextExtractionServiceFactory>();
            builder.Services.AddSingleton<ITextExtractionService, PdfTextExtractionService>();
            builder.Services.AddSingleton<ITextExtractionService, WordTextExtractionService>();
            builder.Services.AddSingleton<ITextExtractionService, RichTextExtractionService>();
        }
    }
}
