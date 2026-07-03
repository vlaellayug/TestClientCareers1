using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Survey
{
    public class SurveyAnswers : PublishedContentModel
    {
        public SurveyAnswers(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public IEnumerable<SurveyAnswerOption>? SurveyAnswerOptions => this.Value<BlockListModel>("answerOptions")?.Select(x => new SurveyAnswerOption(x));
    }
}
