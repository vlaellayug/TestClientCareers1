using Microsoft.Extensions.Logging;
using Polly;
using Polly.Extensions.Http;
using System.Net;

namespace Ph.Rest
{
    /// <summary>
    /// Contains policies that can be applied to the <see cref="HttpClient"/>
    /// </summary>
    public static class HttpPolicies
    {
        private static readonly TimeSpan[] DefaultDelays =
        [
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(2),
            TimeSpan.FromSeconds(5),
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(20)
        ];

        private static readonly TimeSpan[] DevelopmentDelays =
        [
            TimeSpan.FromSeconds(1)
        ];

        /// <summary>
        /// This is the default retry policy for transient errors and also when it gets too many requests
        /// </summary>
        public static IAsyncPolicy<HttpResponseMessage> DefaultRetryPolicy()
        {
            return RetryPolicy(DefaultDelays);
        }

        /// <summary>
        /// This is the default retry policy for transient errors when in development - should fail quicker in this environment
        /// </summary>
        public static IAsyncPolicy<HttpResponseMessage> DevelopmentRetryPolicy()
        {
            return RetryPolicy(DevelopmentDelays);
        }

        /// <summary>
        /// This allows you to set the number of retries and their period
        /// </summary>
        /// <param name="delays">An array of timespans</param>
        public static IAsyncPolicy<HttpResponseMessage> RetryPolicy(IEnumerable<TimeSpan> delays)
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .OrResult(msg => msg.StatusCode == HttpStatusCode.TooManyRequests)
                .WaitAndRetryAsync(delays);
        }

        /// <summary>
        /// This allows you to pass in a logger to log retries
        /// </summary>
        /// <typeparam name="T">The type of the logger</typeparam>
        /// <param name="logger">The logger</param>
        public static IAsyncPolicy<HttpResponseMessage> RetryPolicyWithLogging<T>(ILogger<T> logger)
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .OrResult(msg => msg.StatusCode == HttpStatusCode.TooManyRequests)
                .WaitAndRetryAsync(DefaultDelays,
                onRetry: (outcome, timespan, retryAttempt, context) =>
                {
                    logger?.LogWarning("{message} Delaying for {delay}ms, then making retry {retry}.", outcome?.Result?.Content, timespan.TotalMilliseconds, retryAttempt);
                });
        }

        /// <summary>
        /// Adds an HTTP client handler that requests to use Deflate or Gzip
        /// </summary>
        /// <returns></returns>
        public static HttpClientHandler AddClientHandlerWithCompression()
        {
            var handler = new HttpClientHandler();

            if (handler.SupportsAutomaticDecompression)
            {
                handler.AutomaticDecompression = DecompressionMethods.Brotli | DecompressionMethods.Deflate | DecompressionMethods.GZip;
            }

            return handler;
        }

        /// <summary>
        /// Adds an HTTP client handler with Deflate/Gzip compression AND enables session cookies.
        /// Required for APIs that use sticky sessions (like SAP SuccessFactors JSESSIONID).
        /// </summary>
        /// <returns></returns>
        public static HttpClientHandler AddClientHandlerWithCompressionAndCookies()
        {
            // 1. Get the base handler with compression already configured
            var handler = AddClientHandlerWithCompression();

            // 2. Enable the Cookie Container for session reuse
            handler.UseCookies = true;
            handler.CookieContainer = new CookieContainer();

            return handler;
        }
    }
}
