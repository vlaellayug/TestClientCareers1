using Ph.ContentApi.Contracts.Models;

namespace Ph.ContentApi.Contracts.Services
{
    /// <summary>
    /// Service for building navigation data
    /// </summary>
    public interface INavigationService
    {
        /// <summary>
        /// Gets the navigation response containing all locales and their navigation items
        /// </summary>
        /// <returns>A navigation API response with locale data</returns>
        NavigationApiResponse GetNavigation();
    }
}
