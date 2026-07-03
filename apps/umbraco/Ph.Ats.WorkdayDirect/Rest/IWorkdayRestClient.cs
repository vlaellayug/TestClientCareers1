using System.Text.Json;

namespace Ph.Ats.WorkdayDirect.Rest
{
    public interface IWorkdayRestClient
    {
        JsonSerializerOptions JsonOptions { get; }

        Task<RestResponse<T>> GetJson<T>(Uri endpoint, IDictionary<string, string?>? queryParams = null, string? languageCode = null, CancellationToken cancellationToken = default) where T : class;

        Task<RestResponse<T>> GetXml<T>(Uri endpoint, string? languageCode = null, string? xmlNamespace = null, CancellationToken cancellationToken = default) where T : class;

        Task<RestResponse<TResponse>> PostJson<TResponse, TRequest>(Uri endpoint, TRequest body, string? languageCode = null, CancellationToken cancellationToken = default) where TResponse : class;

        Task<RestResponse<TResponse>> PostJson<TResponse>(Uri endpoint, string rawJson, string? languageCode = null, CancellationToken cancellationToken = default) where TResponse : class;
    }
}
