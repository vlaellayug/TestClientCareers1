using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Survey
{
    public class SurveyResult
    {
        private readonly BlockListItem? block;

        public SurveyResult(BlockListItem? block)
        {
            this.block = block;
        }

        [JsonIgnore]
        public int ScoreThreshold => this.block?.Content.Value<int>("scoreThreshold") ?? 0;

        [Required]
        public string Title => this.block?.Content.Value<string>("title") ?? string.Empty;

        public IHtmlEncodedString? Message => this.block?.Content.Value<IHtmlEncodedString>("message");

        [JsonIgnore]
        public Link? CultureLinkObject => this.block?.Content.Value<Link>("link");
        public string? CultureLink => this.CultureLinkObject?.Url;
        public string? CultureButtonText => this.CultureLinkObject?.Name;

        [JsonIgnore]
        public Link? SearchJobsLinkObject => this.block?.Content.Value<Link>("searchJobsLink");
        public string? SearchJobsLink => this.SearchJobsLinkObject?.Url;
        public string? SearchJobsText => this.SearchJobsLinkObject?.Name;
    }
}
