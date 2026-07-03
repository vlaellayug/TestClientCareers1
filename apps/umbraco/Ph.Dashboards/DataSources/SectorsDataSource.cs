using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Dashboards.DataSources
{
    public sealed class SectorsDataSource : IDataListSource
    {
        public string Name => "Sectors";

        public string Description => "Different sectors and industries a company operates in";

        public string Icon => "icon-factory";

        public OverlaySize OverlaySize => OverlaySize.Medium;

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => [];

        public string Group => "GPT";

        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            return OpenAI.Data.DataSources.Sectors.Select(data => new DataListItem()
            {
                Name = data.Key,
                Value = data.Key,
                Description = data.Value,
            }).OrderBy(x => x.Name);
        }
    }
}
