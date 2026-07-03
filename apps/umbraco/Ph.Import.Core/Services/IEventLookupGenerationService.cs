namespace Ph.Import.Core.Services
{
    public interface IEventLookupGenerationService
    {
        Task GenerateEventLookups(CancellationToken cancellationToken);
    }
}
