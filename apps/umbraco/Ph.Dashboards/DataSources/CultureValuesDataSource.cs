using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Dashboards.DataSources
{
    public sealed class CultureValuesDataSource : IDataListSource
    {
        public string Name => "Company Culture";

        public string Description => "The cultural values of your organisation";

        public string Icon => "icon-hearts";

        public OverlaySize OverlaySize => OverlaySize.Medium;

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => [];

        public string Group => "GPT";

        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            return OpenAI.Data.DataSources.CulturalValues.Select(data => new DataListItem()
            {
                Name = data.Key,
                Value = data.Key,
                Description = data.Value,
            }).OrderBy(x => x.Name);
        }
    }
}
