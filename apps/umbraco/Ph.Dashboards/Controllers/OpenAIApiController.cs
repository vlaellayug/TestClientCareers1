using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Models.Blocks;
using Ph.Dashboards.Models;
using Ph.Dashboards.Services;
using Ph.OpenAI.Models;
using Ph.OpenAI.Services;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    [PluginController("phopenai")]
    public sealed class OpenAIApiController : UmbracoAuthorizedJsonController
    {
        private readonly IOpenAIUmbracoService openAIUmbracoService;
        private readonly IContentService contentService;
        private readonly IContentTypeService contentTypeService;
        private readonly IOptions<FeaturesConfig> featureConfig;
        private readonly ITokenLogService tokenLogService;

        private const string NotEnabledText = "Sorry, this premium feature is not currently enabled. Please contact your account manager if you wish to use this service.";

        public OpenAIApiController(IOpenAIUmbracoService openAIUmbracoService, IContentService contentService, IContentTypeService contentTypeService, IOptions<FeaturesConfig> featureConfigOptions, ITokenLogService tokenLogService)
        {
            this.openAIUmbracoService = openAIUmbracoService;
            this.contentService = contentService;
            this.contentTypeService = contentTypeService;
            this.featureConfig = featureConfigOptions;
            this.tokenLogService = tokenLogService;
        }

        /// <summary>
        /// Generates blog post title suggestions using OpenAI
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>An array of suggestions</returns>
        [HttpPost]
        public async Task<IEnumerable<string>> GenerateBlogSuggestions([FromBody] OpenAIBlogRequest request, CancellationToken cancellationToken = default)
        {
            if (!featureConfig.Value.OpenAI.BlogSuggester)
            {
                return [NotEnabledText];
            }

            return await openAIUmbracoService.GenerateBlogSuggestionsAsync(request, cancellationToken);
        }

        /// <summary>
        /// Creates a blog post in Umbraco using the suggested title and then generates an opening paragraph
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>The ID of the new content</returns>
        [HttpPost]
        public async Task<int> CreateBlogSuggestion([FromBody] ContentRequest request, CancellationToken cancellationToken = default)
        {
            var content = contentService.Create(request.Name, request.ParentId, request.Alias, request.UserId);

            if (!string.IsNullOrEmpty(request.Culture))
            {
                content.SetCultureName(request.Name, request.Culture);
            }

            string paragraph = await openAIUmbracoService.GetSuggestedOpeningParagraphAsync(request, cancellationToken);

            if (!string.IsNullOrEmpty(paragraph))
            {
                CreateBlockList(content, paragraph, request.Culture);
            }

            contentService.Save(content, request.UserId);

            return content.Id;
        }

        /// <summary>
        /// Generates advice on the passed content
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>A response object</returns>
        [HttpPost]
        public async Task<AdviserResponse?> Advise([FromBody] AdviserRequest request, CancellationToken cancellationToken = default)
        {
            if (!featureConfig.Value.OpenAI.Adviser)
            {
                return new AdviserResponse(NotEnabledText);
            }

            var response = await openAIUmbracoService.AdviseAsync(request, cancellationToken);
            return response;
        }

        /// <summary>
        /// Gets advise that is broken down into score and advice
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>A response</returns>
        [HttpPost]
        public async Task<AdviserScoreResponse?> ScoredAdvise([FromBody] AdviserRequest request, CancellationToken cancellationToken = default)
        {
            if (!featureConfig.Value.OpenAI.SeoAdviser)
            {
                return new AdviserScoreResponse(NotEnabledText);
            }

            var response = await openAIUmbracoService.ScoredAdviseAsync(request, cancellationToken);
            return response;
        }


        /// <summary>
        /// Generates a meta description based on the content passed
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>A response object</returns>
        [HttpPost]
        public async Task<AdviserResponse?> GenerateMetaDescription([FromBody] AdviserMetaRequest request, CancellationToken cancellationToken = default)
        {
            if (!featureConfig.Value.OpenAI.SeoAdviser)
            {
                return new AdviserResponse(NotEnabledText);
            }

            var response = await openAIUmbracoService.GetMetaDescriptionForPageAsync(request, cancellationToken);
            return response;
        }

        [HttpGet]
        public async Task<List<TokenLogGroup>> GetMonthlyTokenSums()
        {
            return await tokenLogService.GetMonthlyTokenSums();
        }

        /// <summary>
        /// Helps create BlockList programatically
        /// </summary>
        /// <param name="content">The content to add it to</param>
        /// <param name="text">The text to add to the block</param>
        /// <param name="culture">The culture of the block</param>
        private void CreateBlockList(IContent content, string text, string? culture)
        {
            var contentUdi = new GuidUdi("element", Guid.NewGuid());
            var contentBlocks = new List<Dictionary<string, string>>();
            var dictionaryUdi = new List<Dictionary<string, string>>();
            var blocklistNew = new BlockList();

            var blogTextType = contentTypeService.Get(1454); // blog text block content type ID

            if (blogTextType != null)
            {
                contentBlocks.Add(new Dictionary<string, string>
                {
                    {"contentTypeKey", blogTextType.Key.ToString()},
                    {"udi", contentUdi.ToString()},  //each item should also have a unique udi. We are passing the one we generated before
                    {"introText", $"<p>{text}</p>"}
                });

                dictionaryUdi.Add(new Dictionary<string, string> { { "contentUdi", contentUdi.ToString() } });

                blocklistNew.Layout = new BlockListUdi(dictionaryUdi);
                blocklistNew.ContentData = contentBlocks;
                blocklistNew.SettingsData = new List<Dictionary<string, string>>();

                content.SetValue(BasePackage.Core.PhConstants.Content.ContentBlocks, JsonConvert.SerializeObject(blocklistNew), culture: culture);
            }
        }
    }
}
