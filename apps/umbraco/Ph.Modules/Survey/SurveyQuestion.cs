using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models.Blocks;

namespace Ph.Modules.Survey
{
    public class SurveyQuestion
    {
        private readonly BlockListItem block;
        private readonly SurveyAnswerOption[] defaultAnswerOptions;

        public SurveyQuestion(BlockListItem block, SurveyAnswerOption[] defaultAnswerOptions)
        {
            this.block = block;
            this.defaultAnswerOptions = defaultAnswerOptions;
        }

        public Guid? Id => this.block.Content.Key;

        [Required]
        public string Statement => this.block.Content.Value<string>("statement") ?? string.Empty;
        public IEnumerable<SurveyAnswerOption>? Options => this.defaultAnswerOptions;
    }
}
