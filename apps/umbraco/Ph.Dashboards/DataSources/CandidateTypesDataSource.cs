using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Dashboards.DataSources
{
    public sealed class CandidateTypesDataSource : IDataListSource
    {
        public string Name => "Candidate Types";

        public string Description => "The types of candidate you wish to appeal to";

        public string Icon => "icon-user";

        public OverlaySize OverlaySize => OverlaySize.Medium;

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => [];

        public string Group => "GPT";

        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            return OpenAI.Data.DataSources.CandidateTypes.Select(data => new DataListItem()
            {
                Name = data.Key,
                Value = data.Key,
                Description = data.Value,
            }).OrderBy(x => x.Name);
        }
    }
}
