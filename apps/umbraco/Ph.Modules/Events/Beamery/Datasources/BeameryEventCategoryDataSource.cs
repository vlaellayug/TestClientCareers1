using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Modules.Events.Beamery.Datasources
{
    /// <summary>
    /// Umbraco Contentment data source that provides Beamery event categories as dropdown options.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Event types are loaded from pre-generated JSON lookup files via <see cref="IBeameryEventsService.GetCategories(string?)"/>,
    /// which caches the data for 30 minutes for performance.
    /// </para>
    /// <para>
    /// Available event types include: Open House, Campus, Career Fair, Conference, Hackathon,
    /// Meet Up, Networking, Webinar, and Other.
    /// </para>
    /// </remarks>
    /// <seealso href="https://github.com/leekelleher/umbraco-contentment/blob/develop/docs/editors/data-list.md">Contentment Data List Documentation</seealso>
    public class BeameryEventCategoryDataSource : IDataListSource
    {
        private readonly IServiceScopeFactory scopeFactory;

        /// <summary>
        /// Initializes a new instance of the <see cref="BeameryEventTypeDataSource"/> class.
        /// </summary>
        /// <param name="scopeFactory">Factory to create scopes for resolving scoped services.</param>
        public BeameryEventCategoryDataSource(IServiceScopeFactory scopeFactory)
        {
            this.scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        }

        /// <inheritdoc />
        public string Name => "Beamery Events - Categories";

        /// <inheritdoc />
        public string Description => "A list of event categories field options from Beamery";

        /// <inheritdoc />
        public string Icon => "icon-categories";

        /// <inheritdoc />
        public OverlaySize OverlaySize => OverlaySize.Small;

        /// <inheritdoc />
        public string Group => string.Empty;

        /// <inheritdoc />
        public Dictionary<string, object>? DefaultValues => [];

        /// <inheritdoc />
        IEnumerable<ConfigurationField> IContentmentEditorItem.Fields => [];

        /// <summary>
        /// Retrieves the list of event types as selectable items.
        /// </summary>
        /// <param name="config">Configuration dictionary (unused for this data source).</param>
        /// <returns>A collection of <see cref="DataListItem"/> objects representing available event types.</returns>
        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            using var scope = scopeFactory.CreateScope();
            var dataService = scope.ServiceProvider.GetRequiredService<IBeameryEventsService>();

            return dataService.GetCategories().Select(x => new DataListItem
            {
                Name = x.Key,
                Value = x.Value,
                Icon = Icon
            });
        }
    }
}
