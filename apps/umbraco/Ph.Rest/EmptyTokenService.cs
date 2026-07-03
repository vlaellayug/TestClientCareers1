using System.Net.Http.Headers;

namespace Ph.Rest
{
    /// <summary>
    /// Token service that returns an empty token that is always valid. Can be swapped when you don't need authentication.
    /// </summary>
    public sealed class EmptyTokenService : ITokenService
    {
        private static readonly IAccessToken validToken = new AlwaysValidToken();

        public Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(validToken);
        }

        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            // Do nothing
        }
    }

    /// <summary>
    /// A dummy token that is always valid and never expires
    /// </summary>
    public sealed class AlwaysValidToken : IAccessToken
    {
        public string Token => string.Empty;

        public bool IsValid => true;

        public DateTimeOffset Expires => DateTimeOffset.MaxValue;

        public override string ToString() => "AlwaysValidToken: This token is always valid :)";
    }
}
