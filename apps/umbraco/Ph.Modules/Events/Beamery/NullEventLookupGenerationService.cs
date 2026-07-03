using Ph.Import.Core.Services;

namespace Ph.Modules.Events.Beamery
{
    /// <summary>
    /// A null object implementation of <see cref="IEventLookupGenerationService"/> that performs no operations.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This implementation is registered when the Events provider is set to "Umbraco"
    /// (i.e., <c>PhCreative:Events:Provider = "Umbraco"</c>). It allows import services to call
    /// lookup generation without conditional checks, following the Null Object pattern.
    /// </para>
    /// <para>
    /// When the Events provider is set to "Beamery", <see cref="EventLookupGenerationService"/> is
    /// registered instead, which generates the actual lookup JSON files from Beamery API data.
    /// </para>
    /// </remarks>
    /// <seealso cref="EventLookupGenerationService"/>
    /// <seealso cref="Configuration.EventsConfig"/>
    public class NullEventLookupGenerationService : IEventLookupGenerationService
    {
        /// <inheritdoc />
        public Task GenerateEventLookups(CancellationToken cancellationToken)
            => Task.CompletedTask;
    }
}
