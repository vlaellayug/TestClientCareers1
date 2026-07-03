using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Dashboards.DataSources
{
    public sealed class RegionsDataSource : IDataListSource
    {
        public string Name => "Regions";

        public string Description => "Geographical regions";

        public string Icon => "icon-globe-alt";

        public OverlaySize OverlaySize => OverlaySize.Medium;

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => Enumerable.Empty<ConfigurationField>();

        public string Group => "GPT";

        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            return OpenAI.Data.DataSources.Region.Select(data => new DataListItem()
            {
                Name = data.Key,
                Value = data.Key,
                Description = data.Value,
            }).OrderBy(x => x.Name);
        }
    }
}
