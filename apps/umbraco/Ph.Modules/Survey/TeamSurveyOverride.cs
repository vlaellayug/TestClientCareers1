using System.Text.Json.Serialization;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Survey
{
    public class TeamSurveyOverride : PublishedContentModel
    {
        public TeamSurveyOverride(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public IEnumerable<TeamSummary> Teams => this.Value<IEnumerable<IPublishedContent>>("teams")?.Cast<Team>().Select(x => new TeamSummary(x)) ?? [];

        public SurveySection[] Sections => new[]
        {
            new SurveySection(this.Value<BlockListItem>("section1"), 1, ParentDefaultAnswers),
            new SurveySection(this.Value<BlockListItem>("section2"), 2, ParentDefaultAnswers),
            new SurveySection(this.Value<BlockListItem>("section3"), 3, ParentDefaultAnswers),
            new SurveySection(this.Value<BlockListItem>("section4"), 4, ParentDefaultAnswers),
            new SurveySection(this.Value<BlockListItem>("section5"), 5, ParentDefaultAnswers),
            new SurveySection(this.Value<BlockListItem>("section6"), 6, ParentDefaultAnswers),
        };

        [JsonIgnore]
        public SurveyAnswerOption[] ParentDefaultAnswers
        {
            get
            {
                var parent = this.Parent;
                if (parent is null || !parent.ContentType.Alias.InvariantEquals("surveyPage"))
                {
                    return [];
                }

                return new[]
                {
                    new SurveyAnswerOption(parent.Value<BlockListItem>("stronglyAgree")),
                    new SurveyAnswerOption(parent.Value<BlockListItem>("agree")),
                    new SurveyAnswerOption(parent.Value<BlockListItem>("neutral")),
                    new SurveyAnswerOption(parent.Value<BlockListItem>("disagree")),
                    new SurveyAnswerOption(parent.Value<BlockListItem>("stronglyDisagree")),
                };
            }
        }
    }
}
