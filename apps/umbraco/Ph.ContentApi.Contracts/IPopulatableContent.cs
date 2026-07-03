namespace Ph.ContentApi.Contracts
{
    /// <summary>
    /// Interface for content models that support async population with dependency injection.
    /// Implemented by content models that need to load additional data using services.
    /// </summary>
    public interface IPopulatableContent
    {
        /// <summary>
        /// Populates the content model with additional data using the provided service provider.
        /// This method is automatically called during content serialization.
        /// </summary>
        /// <param name="serviceProvider">The service provider to resolve dependencies from.</param>
        /// <returns>A task representing the async population operation.</returns>
        Task PopulateAsync(IServiceProvider serviceProvider);
    }
}