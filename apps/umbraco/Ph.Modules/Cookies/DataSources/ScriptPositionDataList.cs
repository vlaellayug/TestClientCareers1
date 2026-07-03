using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Modules.Cookies.DataSources
{
    /// <summary>
    /// Custom Contentment DataList used to classify where to embed a script in the HTML document
    /// </summary>
    /// <remarks>
    /// See https://github.com/leekelleher/umbraco-contentment/blob/develop/docs/editors/data-list.md
    /// </remarks>
    public sealed class ScriptPositionDataList : IDataListSource
    {
        private static readonly List<DataListItem> cookieCategories = new()
        {
            new DataListItem()
            {
                Name = "Header (top of document)",
                Value = "Head"
            },
            new DataListItem()
            {
                Name = "Body (after opening body tag)",
                Value = "Body"
            },
            new DataListItem()
            {
                Name = "Footer (before closing body tag)",
                Value = "Footer"
            }
        };

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => [];

        public string Group => string.Empty;

        public OverlaySize OverlaySize => OverlaySize.Small;

        public string Name => "Script Position";

        public string Description => "Where in the document to embed a script / code";

        public string Icon => "icon-code";

        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config) => cookieCategories;
    }
}
