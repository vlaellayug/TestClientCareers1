using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models.Blocks;

namespace Ph.Modules.Survey
{
    public class SurveySection
    {
        private readonly BlockListItem? block;
        private readonly int number;
        private readonly SurveyAnswerOption[] surveyAnswerOptions;

        public SurveySection(BlockListItem? block, int number, SurveyAnswerOption[] surveyAnswerOptions)
        {
            this.block = block;
            this.number = number;
            this.surveyAnswerOptions = surveyAnswerOptions;
        }

        public Guid? Id => this.block?.Content.Key;

        public int Number => this.number;

        [Required]
        public string Title => this.block?.Content.Value<string>("title") ?? string.Empty;

        [Required]
        public string Instruction => this.block?.Content.Value<string>("instruction") ?? string.Empty;

        public IEnumerable<SurveyQuestion>? Questions => this.block?.Content.Value<BlockListModel>("questions")?.Select(x => new SurveyQuestion(x, this.surveyAnswerOptions));
    }
}
