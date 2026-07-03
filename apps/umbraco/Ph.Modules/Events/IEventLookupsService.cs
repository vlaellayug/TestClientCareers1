namespace Ph.Modules.Events
{
    /// <summary>
    /// Interface for a service that gets lookup data for events. 
    /// This is used to create pre-computed lookup tables for event categories, locations, and other relevant data to optimize event searching and filtering.
    /// </summary>
    public interface IEventLookupsService
    {
        Task<EventLookupsResponse> GetEventLookupsAsync(string? culture = null);
    }
}
