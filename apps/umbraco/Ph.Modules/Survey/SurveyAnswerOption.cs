using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models.Blocks;

namespace Ph.Modules.Survey
{
    public class SurveyAnswerOption
    {
        private readonly BlockListItem? block;

        public SurveyAnswerOption(BlockListItem? block)
        {
            this.block = block;
        }

        public Guid? Id => this.block?.Content.Key;

        [Required]
        public string Text => this.block?.Content.Value<string>("text") ?? string.Empty;

        [Required]
        public int Value => this.block?.Content.Value<int>("value") ?? 0;
    }
}
