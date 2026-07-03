using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.Modules.Events.Beamery.Datasources
{
    /// <summary>
    /// Umbraco Contentment data source that provides Beamery event types as dropdown options.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This data source integrates with the Umbraco Contentment package to populate dropdown/picker
    /// fields with event types (e.g., "Career Fair", "Webinar", "Open House") retrieved from Beamery.
    /// It enables content editors to select event type filters for event listing blocks.
    /// </para>
    /// <para>
    /// Event types are loaded from pre-generated JSON lookup files via <see cref="IBeameryEventsService.GetTypes"/>,
    /// which caches the data for 30 minutes for performance.
    /// </para>
    /// <para>
    /// Available event types include: Open House, Campus, Career Fair, Conference, Hackathon,
    /// Meet Up, Networking, Webinar, and Other.
    /// </para>
    /// </remarks>
    /// <seealso href="https://github.com/leekelleher/umbraco-contentment/blob/develop/docs/editors/data-list.md">Contentment Data List Documentation</seealso>
    public class BeameryEventTypeDataSource : IDataListSource
    {
        private readonly IServiceScopeFactory scopeFactory;

        /// <summary>
        /// Initializes a new instance of the <see cref="BeameryEventTypeDataSource"/> class.
        /// </summary>
        /// <param name="scopeFactory">Factory to create scopes for resolving scoped services.</param>
        public BeameryEventTypeDataSource(IServiceScopeFactory scopeFactory)
        {
            this.scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        }

        /// <inheritdoc />
        public string Name => "Beamery Events - Event Types";

        /// <inheritdoc />
        public string Description => "A list of event types field options from Beamery";

        /// <inheritdoc />
        public string Icon => "icon-calendar";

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

            return dataService.GetTypes().Select(x => new DataListItem
            {
                Name = x.Key,
                Value = x.Value,
                Icon = Icon
            });
        }
    }
}
