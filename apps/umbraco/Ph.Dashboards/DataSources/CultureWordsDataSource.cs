using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Dashboards.DataSources
{
    public sealed class CultureWordsDataSource : IDataListSource
    {
        public string Name => "Culture Words";

        public string Description => "Words that best describe the culture of your organisation";

        public string Icon => "icon-notepad";

        public OverlaySize OverlaySize => OverlaySize.Medium;

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => [];

        public string Group => "GPT";

        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            return OpenAI.Data.DataSources.CompanyCultureWords.Select(data => new DataListItem()
            {
                Name = data,
                Value = data,
            }).OrderBy(x => x.Name);
        }
    }
}
