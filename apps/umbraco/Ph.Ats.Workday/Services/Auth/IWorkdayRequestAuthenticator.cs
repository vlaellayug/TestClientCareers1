using System.Net.Http.Headers;
using Ph.Rest;

namespace Ph.Ats.Workday.Services.Auth
{
    /// <summary>
    /// Applies the configured Workday authentication to an outgoing HTTP request.
    /// </summary>
    public interface IWorkdayRequestAuthenticator
    {
        /// <summary>
        /// Asynchronously applies authentication to the specified HTTP request headers using the provided HTTP client.
        /// </summary>
        /// <param name="headers">The HTTP request headers to which authentication information will be applied. Cannot be null.</param>
        /// <param name="client">The HTTP client used to perform any necessary authentication operations. Cannot be null.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the authentication operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an access token if
        /// authentication is successful; otherwise, null.</returns>
        Task<IAccessToken?> ApplyAsync(HttpRequestHeaders headers, HttpClient client, CancellationToken cancellationToken = default);
    }
}
