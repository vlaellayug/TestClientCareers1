using System.Net.Http.Headers;

namespace Ph.BasePackage.Extensions
{
    public static class HttpClientExtensions
    {
        private const string UserAgentValue = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36 (Compatible; Happydance/1.0)";

        /// <summary>
        /// Adds a browser-like User-Agent header to the provided HttpRequestHeaders
        /// </summary>
        /// <param name="client">The HTTP Client to add the user-agent header to</param>
        public static void AddHappydanceUserAgent(this HttpClient client)
        {
            client.DefaultRequestHeaders.UserAgent.Clear();
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgentValue);
        }

        /// <summary>
        /// Adds a browser-like User-Agent header to the provided HttpRequestHeaders (and replaces any existing User-Agent header), and also adds a "Happydance" header with a unique value to identify requests from this library
        /// </summary>
        /// <param name="headers">The headers to add to</param>
        /// <returns>The headers</returns>
        public static HttpRequestHeaders AddHappydanceUserAgent(this HttpRequestHeaders headers)
        {
            headers.UserAgent.Clear();
            headers.UserAgent.ParseAdd(UserAgentValue);

            // Custom tracking header is fine as a string key
            headers.Add("Happydance", Core.PhConstants.Happydance.HeaderKey);
            return headers;
        }
    }
}