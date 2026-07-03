using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.Dashboards.Http;
using Umbraco.Cms.Core.Composing;

namespace Ph.Dashboards
{
    public class DashComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Register the internal HttpClient with custom headers and handler

            builder.Services
                .AddHttpClient<InternalHttpClient>(client =>
                {
                    // This calls sets the UA string correctly
                    client.AddHappydanceUserAgent();

                    client.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
                    client.DefaultRequestHeaders.Add("Accept-Encoding", "gzip, deflate, br");
                    client.DefaultRequestHeaders.Add("Accept-Language", "en-US,en;q=0.9");

                    // These are excellent additions for bypassing modern WAFs
                    client.DefaultRequestHeaders.Add("Upgrade-Insecure-Requests", "1");
                    client.DefaultRequestHeaders.Add("Sec-Fetch-Dest", "document");
                    client.DefaultRequestHeaders.Add("Sec-Fetch-Mode", "navigate");
                    client.DefaultRequestHeaders.Add("Sec-Fetch-Site", "same-origin");
                    client.DefaultRequestHeaders.Add("Sec-Fetch-User", "?1");
                })
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
                    AutomaticDecompression = DecompressionMethods.Brotli | DecompressionMethods.Deflate | DecompressionMethods.GZip,
                    AllowAutoRedirect = true,
                    CheckCertificateRevocationList = false,
                    UseCookies = false
                });
        }
    }
}
