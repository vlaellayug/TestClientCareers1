using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Modules.Events.Beamery.Datasources
{
    /// <summary>
    /// Umbraco Contentment data source that provides Beamery event locations as dropdown options.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This data source integrates with the Umbraco Contentment package to populate dropdown/picker
    /// fields with event locations (counties/regions) retrieved from Beamery. It enables content
    /// editors to select location filters for event listing blocks.
    /// </para>
    /// <para>
    /// Locations are loaded from pre-generated JSON lookup files via <see cref="IBeameryEventsService.GetLocations"/>,
    /// which caches the data for 30 minutes for performance.
    /// </para>
    /// </remarks>
    /// <seealso href="https://github.com/leekelleher/umbraco-contentment/blob/develop/docs/editors/data-list.md">Contentment Data List Documentation</seealso>
    public class BeameryEventLocationDataSource : IDataListSource
    {
        private readonly IServiceScopeFactory scopeFactory;

        /// <summary>
        /// Initializes a new instance of the <see cref="BeameryEventLocationDataSource"/> class.
        /// </summary>
        /// <param name="scopeFactory">Factory to create scopes for resolving scoped services.</param>
        public BeameryEventLocationDataSource(IServiceScopeFactory scopeFactory)
        {
            this.scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        }

        /// <inheritdoc />
        public string Name => "Beamery Events - Event Locations";

        /// <inheritdoc />
        public string Description => "A list of event locations field options from Beamery";

        /// <inheritdoc />
        public string Icon => "icon-map-marker";

        /// <inheritdoc />
        public OverlaySize OverlaySize => OverlaySize.Small;

        /// <inheritdoc />
        public string Group => string.Empty;

        /// <inheritdoc />
        public Dictionary<string, object>? DefaultValues => [];

        /// <inheritdoc />
        IEnumerable<ConfigurationField> IContentmentEditorItem.Fields => [];

        /// <summary>
        /// Retrieves the list of event locations as selectable items.
        /// </summary>
        /// <param name="config">Configuration dictionary (unused for this data source).</param>
        /// <returns>A collection of <see cref="DataListItem"/> objects representing available locations.</returns>
        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            using var scope = scopeFactory.CreateScope();
            var dataService = scope.ServiceProvider.GetRequiredService<IBeameryEventsService>();

            return dataService.GetLocations().Select(x => new DataListItem
            {
                Name = x.Key,
                Value = x.Value,
                Icon = Icon
            });
        }
    }
}
