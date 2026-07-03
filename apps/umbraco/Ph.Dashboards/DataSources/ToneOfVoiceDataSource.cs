using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Dashboards.DataSources
{
    public sealed class ToneOfVoiceDataSource : IDataListSource
    {
        public string Name => "Tone of Voice";

        public string Description => "Different tones of voice for your company employer brand";

        public string Icon => "icon-voice";

        public OverlaySize OverlaySize => OverlaySize.Medium;

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => [];

        public string Group => "GPT";

        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            return OpenAI.Data.DataSources.TonesOfVoice.Select(data => new DataListItem()
            {
                Name = data.Key,
                Value = data.Key,
                Description = data.Value,
            }).OrderBy(x => x.Name);
        }
    }
}
