using System.Reflection;
using Ph.BasePackage.Configuration;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Base class for providing application pages, abstracting the retrieval logic.
    /// This class is generic and requires a type parameter <typeparamref name="T"/>
    /// which must inherit from <see cref="ApplicationPageBase"/> and have a <see cref="PublishedModelAttribute"/>
    /// attribute to define its Umbraco content type alias.
    /// </summary>
    /// <typeparam name="T">The specific type of the application page, inheriting from <see cref="ApplicationPageBase"/>.</typeparam>
    public abstract class ApplyPageProviderBase<T> : IApplyPageProvider where T : ApplicationPageBase
    {
        private readonly IJobBoardSiteService siteService;

        /// <summary>
        /// Initializes a new instance of the <see cref="ApplyPageProviderBase{T}"/> class.
        /// </summary>
        /// <param name="siteService">The service used to access Umbraco site information.</param>
        protected ApplyPageProviderBase(IJobBoardSiteService siteService)
        {
            this.siteService = siteService;
        }

        /// <summary>
        /// Gets the specific form provider associated with this application page provider.
        /// </summary>
        public abstract ApplicationFormProvider Provider { get; }

        /// <summary>
        /// Gets the Umbraco content type alias for the application page.
        /// This is determined by the <see cref="PublishedModelAttribute"/> attribute applied to the generic type <typeparamref name="T"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown if the generic type <typeparamref name="T"/> does not have a <see cref="PublishedModelAttribute"/> attribute with a <see cref="PublishedModelAttribute.ContentTypeAlias"/> defined.</exception>
        public string ContentTypeAlias => typeof(T).GetCustomAttribute<PublishedModelAttribute>(inherit: false)?.ContentTypeAlias
            ?? throw new InvalidOperationException($"Application page type '{typeof(T).Name}' does not declare a published model alias.");

        /// <summary>
        /// Retrieves the application page of the specified type <typeparamref name="T"/> for a given culture.
        /// It looks for a child document of the Umbraco Jobs Board site that matches the <see cref="ContentTypeAlias"/>
        /// and is published in the specified culture.
        /// </summary>
        /// <param name="culture">The culture code for which to retrieve the application page (e.g., "en-US").</param>
        /// <returns>The application page of type <typeparamref name="T"/> if found, otherwise <c>null</c>.</returns>
        public ApplicationPageBase? GetApplyPage(string culture)
        {
            // Retrieve the root JobsBoard site.
            // Then, get its direct children for the specified culture.
            // Filter these children to find the first one that matches the ContentTypeAlias
            // defined for the generic type T.
            // Finally, cast the found IPublishedContent to type T.
            return siteService.GetJobsBoard().Children(culture)?.FirstOrDefault(x => x.IsDocumentType(ContentTypeAlias)) as T;
        }
    }
}