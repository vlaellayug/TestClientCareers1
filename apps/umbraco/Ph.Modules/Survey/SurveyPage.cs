using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Survey
{
    public class SurveyPage : StandardContentModelBase
    {
        public SurveyPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public IHtmlEncodedString? IntroHeading => this.Value<IHtmlEncodedString>("heading");

        public string? IntroText => this.Value<string>("text");

        public Link? Link => this.Value<Link>("link");

        public string? Title => this.Value<string>("title");

        public string? Description => this.Value<string>("description");

        public SurveySection[]? Sections => new[]
        {
            new SurveySection(this.Value<BlockListItem>("section1"), 1, DefaultAnswers),
            new SurveySection(this.Value<BlockListItem>("section2"), 2, DefaultAnswers),
            new SurveySection(this.Value<BlockListItem>("section3"), 3, DefaultAnswers),
            new SurveySection(this.Value<BlockListItem>("section4"), 4, DefaultAnswers),
            new SurveySection(this.Value<BlockListItem>("section5"), 5, DefaultAnswers),
            new SurveySection(this.Value<BlockListItem>("section6"), 6, DefaultAnswers),
        };

        public SurveyScoring SurveyScoring => new SurveyScoring(Sections ?? [], Results);

        public SurveyResultsModel? Results => new SurveyResultsModel
        {
            Excellent = new SurveyResult(this.Value<BlockListItem>("excellent")),
            Good = new SurveyResult(this.Value<BlockListItem>("good")),
            Fair = new SurveyResult(this.Value<BlockListItem>("fair")),
            Poor = new SurveyResult(this.Value<BlockListItem>("poor"))
        };

        public TeamSurveyOverrideSummary[] TeamOverrides => this.Children<TeamSurveyOverride>()?.Select(x => new TeamSurveyOverrideSummary(x)).ToArray() ?? [];

        [JsonIgnore]
        public SurveyAnswerOption[] DefaultAnswers => new[]
        {
            new SurveyAnswerOption(this.Value<BlockListItem>("stronglyAgree")),
            new SurveyAnswerOption(this.Value<BlockListItem>("agree")),
            new SurveyAnswerOption(this.Value<BlockListItem>("neutral")),
            new SurveyAnswerOption(this.Value<BlockListItem>("disagree")),
            new SurveyAnswerOption(this.Value<BlockListItem>("stronglyDisagree")),
        };
    }
}
