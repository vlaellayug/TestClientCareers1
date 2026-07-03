using Microsoft.AspNetCore.Http;
using Ph.JobsBoard.Content;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Used to map Azure vacancy objects to the Umbraco job detail model
    /// </summary>
    public interface IJobMapperService<T> where T : class
    {
        /// <summary>
        /// Maps the Azure vacancy fields to the equivalent Umbraco job fields
        /// </summary>
        /// <param name="azureJob">The vacancy with related jobs model</param>
        /// <param name="umbracoJob">The Umbraco job model</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="culture">The optional culture</param>
        void MapToUmbracoJob(T azureJob, JobDetail umbracoJob, HttpRequest request, string culture);
    }
}