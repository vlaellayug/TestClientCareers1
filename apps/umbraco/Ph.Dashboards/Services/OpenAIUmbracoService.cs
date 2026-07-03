using System.Net;
using System.Text.RegularExpressions;
using System.Web;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Dashboards.Http;
using Ph.Dashboards.Models;
using Ph.Modules;
using Ph.Modules.Services;
using Ph.OpenAI;
using Ph.OpenAI.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

namespace Ph.Dashboards.Services
{
    /// <summary>
    /// Service for generating content from Umbraco source using OpenAI 
    /// </summary>
    public partial class OpenAIUmbracoService : IOpenAIUmbracoService
    {
        private readonly InternalHttpClient internalHttpClient;
        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly ISiteService siteService;
        private readonly IOptions<OpenAIConfig> config;
        private readonly IOpenAIChatService openAIService;
        private readonly ILogger<OpenAIUmbracoService> logger;

        private readonly Regex numberPrefixRegex = NumberRegex();
        private const string ErrorResponseText = "Sorry, we are unable to complete your request at the current time. Please try again later.";

        public OpenAIUmbracoService(InternalHttpClient internalHttpClient, IUmbracoContextFactory umbracoContextFactory, ISiteService siteService, IOptions<OpenAIConfig> config, IOpenAIChatService openAIService, ILogger<OpenAIUmbracoService> logger)
        {
            this.internalHttpClient = internalHttpClient;
            this.umbracoContextFactory = umbracoContextFactory;
            this.siteService = siteService;
            this.config = config;
            this.openAIService = openAIService;
            this.logger = logger;
        }

        /// <summary>
        /// Lazy loads the company name from site settings
        /// </summary>
        private Lazy<string> CompanyName => new(this.siteService.GetSiteSettings().OrganisationName);

        /// <summary>
        /// Lazy loads the company data settings if present
        /// </summary>
        private Lazy<CompanyDataSettings?> CompanyDataSettings => new(this.siteService.GetCompanyDataSettings());

        /// <summary>
        /// Generates a meta description from an umbraco page
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>A response containing the description</returns>
        /// <remarks>
        /// This makes a request to the published Umbraco page and then pulls out content from the sections defined by the CSS classes in <see cref="OpenAIConfig.MetaCssClasses"/>
        /// </remarks>
        public async Task<AdviserResponse> GetMetaDescriptionForPageAsync(AdviserMetaRequest request, CancellationToken cancellationToken = default)
        {
            var response = new AdviserResponse();

            string? url = null;

            using (var umbContext = umbracoContextFactory.EnsureUmbracoContext())
            {
                var page = umbContext.UmbracoContext.Content?.GetById(request.PageId);

                if (page != null)
                {
                    if (string.IsNullOrEmpty(request.Culture))
                    {
                        url = page.Url(mode: UrlMode.Absolute);
                    }
                    else
                    {
                        url = page.Url(culture: request.Culture, mode: UrlMode.Absolute);
                    }
                }
            }

            if (string.IsNullOrEmpty(url))
            {
                response.Text = "No URL could be found for this page. Has it been published?";
                return response;
            }

            try
            {
                var content = await internalHttpClient.GetContentAsync(url, cancellationToken);

                var doc = new HtmlDocument();
                doc.LoadHtml(content);

                var nodes = doc.DocumentNode.Descendants().Where(x => x.GetAttributeValue("class", "").ContainsAny(config.Value.MetaCssClasses));

                var text = HttpUtility.HtmlDecode(string.Join(" ", nodes.Select(x => x.InnerText)).CompactWhitespace());

                text = SummaryHelper.GetSummaryFromPlainText(text, 4000, false).ToString();

                if (request.SimulateResponse)
                {
                    return new AdviserResponse()
                    {
                        Text = SummaryHelper.GetSummaryFromPlainText(text ?? string.Empty, config.Value.TokenLimits.MediumTokenLimit).ToString() ?? "Simulated Response"
                    };
                }

                string toneOfVoice = GetToneOfVoice();

                var prompt = $"The text to generate the meta description from is: \"{text}\"";

                List<ChatMessage> messages =
                [
                    new SystemChatMessage($"You are to generate the text for a meta description for a careers website for a company called {this.CompanyName.Value}. It should be specific to the page and not generic.")
                ];


                var pageInfo = GetPageInfo(request, company: this.CompanyName.Value);

                if (!string.IsNullOrEmpty(pageInfo))
                {
                    messages.Add(new SystemChatMessage($"The specific page is {pageInfo}"));
                }

                AddCompanySectors(messages);
                AddCulturalValues(messages);
                AddRegions(messages);

                messages.Add(new SystemChatMessage($"I will give you some text and you will generate a short summary (about {config.Value.TokenLimits.MediumTokenLimit} characters) suitable for use as a meta description tag on this specific page. You will only output this as plain text (NO HTML). You will output your response in language-code \"{request.Culture}\":"));

                messages.Add(new UserChatMessage(prompt));

                var result = await openAIService.ChatCompletionAsync(messages, maxTokens: config.Value.TokenLimits.MediumTokenLimit, userId: request.UserId, cancellationToken: cancellationToken);

                if (result.Success)
                {
                    response.Text = result.ChatCompletion.Content[0].Text.Trim("\"").Trim() ?? string.Empty;
                }
                else
                {
                    response.Text = ErrorResponseText;
                }
            }
            catch (WebException ex)
            {
                response.Text = $"Sorry, we were unable to request your page content. The error was: {ex.Message}";
                logger.LogError(ex, "Error generating meta description from OpenAI: {message}", ex.Message);
            }
            catch (Exception ex)
            {
                response.Text = $"Sorry, we encountered a problem making the request. The error was: {ex.Message}";
                logger.LogError(ex, "Error generating meta description from OpenAI: {message}", ex.Message);
            }

            return response;
        }

        /// <summary>
        /// Generates advice on the passed content
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>A response object</returns>
        public async Task<AdviserResponse?> AdviseAsync(AdviserRequest request, CancellationToken cancellationToken = default)
        {
            if (request.Text.Length > request.MaxTextLength)
            {
                request.Text = request.Text[..request.MaxTextLength];
            }

            List<ChatMessage> messages =
            [
                new SystemChatMessage($"You provide content advise for editor creating careers website content for company called {this.CompanyName.Value} on a web page titled '{request.PageTitle}'.")
            ];

            EnhanceWithCompanyData(messages);

            var pageInfo = GetPageInfo(request, company: this.CompanyName.Value);

            if (!string.IsNullOrEmpty(pageInfo))
            {
                messages.Add(new SystemChatMessage($"For context, the page that contains this content is {pageInfo}"));
            }

            messages.Add(new UserChatMessage(request.Text));

            if (request.SimulateResponse)
            {
                await Task.Delay(Random.Shared.Next(500, 2000), cancellationToken);
                return new AdviserResponse("\"This is the simulated advice you are getting. It is really great advice so listen up and act on it! Pay attention to everything the adviser says and do it now!\"");
            }

            var response = await openAIService.ChatCompletionAsync(messages, maxTokens: config.Value.TokenLimits.MediumTokenLimit, userId: request.UserId, cancellationToken: cancellationToken);

            if (response.Success)
            {
                return new AdviserResponse()
                {
                    Text = response.ChatCompletion.Content[0].Text.ToString()?.Trim().ReplaceNewlinesWithBreaks().ToString() ?? string.Empty,
                };
            }
            else
            {
                return new AdviserResponse(ErrorResponseText);
            }
        }

        /// <summary>
        /// Gets advise that is broken down into score and advice
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>A response</returns>
        public async Task<AdviserScoreResponse?> ScoredAdviseAsync(AdviserRequest request, CancellationToken cancellationToken = default)
        {
            if (request.Text.Length > request.MaxTextLength)
            {
                request.Text = request.Text[..request.MaxTextLength];
            }

            List<ChatMessage> messages =
            [
                new SystemChatMessage($"You provide SEO advice for a specific page on a careers website for a company called {this.CompanyName.Value}.")
            ];

            if (request.Alias == "teamListing")
            {
                AddCompanySectors(messages);
            }
            else if (request.Alias == "locationListing")
            {
                AddRegions(messages);
            }

            AddCulturalValues(messages);

            var pageInfo = GetPageInfo(request, company: this.CompanyName.Value);

            if (!string.IsNullOrEmpty(pageInfo))
            {
                messages.Add(new SystemChatMessage($"Important! The specific page you are providing advice about is {pageInfo}"));
            }

            messages.Add(new SystemChatMessage("Your response is in this format:\n\nScore: out of 5\nFeedback: text\nAdvice: text\n\n"));
            messages.Add(new UserChatMessage(request.Text));

            if (request.SimulateResponse)
            {
                await Task.Delay(Random.Shared.Next(500, 2000), cancellationToken);
                return new AdviserScoreResponse("\"This is the simulated advice you are getting. It is really great advice so listen up and act on it! Pay attention to everything the adviser says and do it now!\"");
            }

            var response = await openAIService.ChatCompletionAsync(messages, maxTokens: config.Value.TokenLimits.MediumTokenLimit, userId: request.UserId, cancellationToken: cancellationToken);

            if (response.Success)
            {
                return AdviserScoreResponse.ParseResponse(response.ChatCompletion.Content[0].Text.ToString()?.Trim());
            }
            else
            {
                return new AdviserScoreResponse(ErrorResponseText);
            }
        }

        /// <summary>
        /// Generates blog post title suggestions using OpenAI
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>An array of suggestions</returns>
        public async Task<IEnumerable<string>> GenerateBlogSuggestionsAsync(OpenAIBlogRequest request, CancellationToken cancellationToken = default)
        {
            List<ChatMessage> messages =
            [
                new SystemChatMessage($"You suggest blog titles as list for a company called {this.CompanyName.Value} within the category of '{request.PageTitle}' that are suited to a careers website.")
            ];

            EnhanceWithCompanyData(messages);

            messages.Add(new SystemChatMessage("You must NOT wrap the titles in quotes or prefix with numbers or dashes."));

            messages.Add(new UserChatMessage($"Suggest 5 blog titles (without quotation marks) for topic '{request.Topic}'"));

            var response = await openAIService.ChatCompletionAsync(messages, maxTokens: config.Value.TokenLimits.MediumTokenLimit, userId: request.UserId, cancellationToken: cancellationToken);

            if (response.Success)
            {
                var message = response.ChatCompletion.Content[0].Text;

                char[] trimChars = ['"', '-', '\'', '*'];

                if (message != null)
                {
                    var results = message.Split("\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => numberPrefixRegex.Replace(x, "").Trim().Trim(trimChars).Trim());
                    return results;
                }
            }

            return [];
        }

        public async Task<string> GetSuggestedOpeningParagraphAsync(ContentRequest request, CancellationToken cancellationToken = default)
        {
            List<ChatMessage> messages =
            [
                new SystemChatMessage($"You write blogs for a careers website for a company called {this.CompanyName.Value}")
            ];

            EnhanceWithCompanyData(messages);

            messages.Add(new UserChatMessage($"Write a blog post titled '{request.PageTitle}' (within the category '{request.ParentTitle}'). Format the post as an HTML body using paragraphs, headings and lists (but no links). Keep it concise - under 600 words."));

            var response = await openAIService.ChatCompletionAsync(messages, maxTokens: config.Value.TokenLimits.ArticleTokenLimit, userId: request.UserId, cancellationToken: cancellationToken);

            if (response.Success)
            {
                var htmlPost = response.ChatCompletion.Content[0].Text?.Trim() ?? string.Empty;

                var document = new HtmlDocument();
                document.LoadHtml(htmlPost);
                document.RemoveUnwantedTags("h1", "a");
                return document.DocumentNode.SelectSingleNode("//body").InnerHtml;
            }
            else
            {
                return ErrorResponseText;
            }
        }

        /// <summary>
        /// This enhances the system roles with details about the company values if configured under Site Settings > Company Settings
        /// </summary>
        /// <param name=messages">The messages to add to</param>
        private void EnhanceWithCompanyData(List<ChatMessage> messages)
        {
            AddToneOfVoice(messages);
            AddValueProposition(messages);
            AddCompanySectors(messages);
            AddCulturalValues(messages);
        }

        private string GetToneOfVoice()
        {
            string toneOfVoice = string.Empty;

            if (this.CompanyDataSettings.Value != null)
            {
                if (this.CompanyDataSettings.Value.ToneOfVoice.Any())
                {
                    toneOfVoice = $"The tone of voice you will use is {string.Join(",", this.CompanyDataSettings.Value.ToneOfVoice)}.";
                }
            }

            return toneOfVoice;
        }

        private void AddToneOfVoice(List<ChatMessage> messages)
        {
            string toneOfVoice = GetToneOfVoice();

            if (!string.IsNullOrEmpty(toneOfVoice))
            {
                messages.Add(new SystemChatMessage(toneOfVoice));
            }
        }

        private string GetCompanySectors(string company)
        {
            string sectors = string.Empty;

            if (this.CompanyDataSettings.Value != null)
            {
                if (this.CompanyDataSettings.Value.Sectors.Any())
                {
                    sectors = $"The sectors that {company} operates in are: {string.Join(",", this.CompanyDataSettings.Value.Sectors)} (but this shouldn't be emphasised too much).";
                }
            }

            return sectors;
        }

        private void AddCompanySectors(List<ChatMessage> messages)
        {
            string sectors = GetCompanySectors(this.CompanyName.Value);

            if (!string.IsNullOrEmpty(sectors))
            {
                messages.Add(new SystemChatMessage(sectors));
            }
        }

        private string GetRegions(string company)
        {
            string regions = string.Empty;

            if (this.CompanyDataSettings.Value != null)
            {
                if (this.CompanyDataSettings.Value.Regions.Any())
                {
                    regions = $"The geographic reagions that {company} operates in are: {string.Join(",", this.CompanyDataSettings.Value.Regions)} (but this shouldn't be emphasised too much).";
                }
            }

            return regions;
        }

        private void AddRegions(List<ChatMessage> messages)
        {
            string regions = GetRegions(this.CompanyName.Value);

            if (!string.IsNullOrEmpty(regions))
            {
                messages.Add(new SystemChatMessage(regions));
            }
        }

        private string GetCulturalValues(string company)
        {
            string values = string.Empty;

            if (this.CompanyDataSettings.Value != null)
            {
                if (this.CompanyDataSettings.Value.CulturalValues.Any())
                {
                    values = $"The cultural values that {company} embodies are: {string.Join(",", this.CompanyDataSettings.Value.CulturalValues)}.";
                }
            }

            return values;
        }

        private void AddCulturalValues(List<ChatMessage> messages)
        {
            string values = GetCulturalValues(this.CompanyName.Value);

            if (!string.IsNullOrEmpty(values))
            {
                messages.Add(new SystemChatMessage(values));
            }
        }

        private string GetValueProposition(string company)
        {
            string proposition = string.Empty;

            if (this.CompanyDataSettings.Value != null)
            {
                proposition = this.CompanyDataSettings.Value.ValueProposition;

                if (!string.IsNullOrEmpty(proposition))
                {
                    proposition = $"The value proposition for {company} is \"{proposition}\".";
                }
            }

            return proposition;
        }

        private void AddValueProposition(List<ChatMessage> messages)
        {
            string proposition = GetValueProposition(this.CompanyName.Value);

            if (!string.IsNullOrEmpty(proposition))
            {
                messages.Add(new SystemChatMessage(proposition));
            }
        }

        private static string GetPageInfo(OpenAIRequestBase request, string company)
        {
            var pageTitle = request.PageTitle;
            var parentTitle = request.ParentTitle;

            switch (request.Alias)
            {
                case "jobBoard":
                    return $"a job search page that lists the vacancies that {company} are recruiting for. Candidates landing on this page will be looking for a job.";

                case "blog":
                    return $" a blog called '{pageTitle}' which contains articles aimed at candidates wanting a career with {company}.";

                case "blogPost":
                    return $" called '{pageTitle}' which is the title of a blog post within a blog category called '{parentTitle}' that is in the careers site.";

                case "blogCategory":
                    return $" called '{pageTitle}' which is the name of a category within a blog called '{parentTitle}' that is in the careers site.";

                case "blogAuthor":
                    return $"'{pageTitle}' is the author of blog posts within a blog called '{parentTitle}' that is in the careers site.";

                case "blogAuthorsFolder":
                    return $"a page that lists all the authors within a careers blog titled '{parentTitle}'.";

                case "home":
                    return $"the home page of the careers site for the company called '{company}' that advertises their job vacancies.";

                case "location":
                    return $"a page about the geographic location called '{pageTitle}' that '{company}' has offices in and where they have jobs. This is to appeal to candidates who want a job in '{pageTitle}'.";

                case "team":
                    return $"a page about a team or department called '{pageTitle}' within the '{company}'. This is to appeal to candidates who want a job in '{pageTitle}'.";

                case "teamListing":
                    return $"a page that lists all the teams or departments within the '{company}'.";

                case "locationListing":
                    return $"a page that lists all the locations that '{company}' has offices in.";

                case "siteSearch":
                    return $"a page that is used to search content within the website.";

                case "sitemap":
                    return $"a page that lists a hierarchical list of all pages within the website.";

                case "cookies":
                    return $"a page that describes the cookie policy of the website and allows cookie options to be set.";

                case "article":
                    return $"an information page about '{pageTitle}'";

                default:
                    return $"a content page about '{pageTitle}'";

            }
        }

        [GeneratedRegex("^\\d\\.")]
        private static partial Regex NumberRegex();
    }
}
