using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Ats.Workday.Services.Auth
{
    /// <summary>
    /// Adds Basic Authentication using username and password from the configuration to the HTTP request headers for Workday report retrieval. 
    /// This is used when the WorkdayAtsConfig is set to use Basic authentication for accessing the RaaS report. 
    /// The authenticator encodes the username and password in Base64 and adds it to the Authorization header of the HTTP request in the format required for Basic Authentication. 
    /// This allows the application to authenticate with Workday when retrieving job data from the RaaS report using Basic Authentication.
    /// </summary>
    public sealed class BasicWorkdayRequestAuthenticator : IWorkdayRequestAuthenticator
    {
        private readonly IOptions<WorkdayAtsConfig> config;

        public BasicWorkdayRequestAuthenticator(IOptions<WorkdayAtsConfig> config)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public Task<IAccessToken?> ApplyAsync(HttpRequestHeaders headers, HttpClient client, CancellationToken cancellationToken = default)
        {
            var authBase64 = Encoding.UTF8.GetBytes(string.Format("{0}:{1}", config.Value.Username, config.Value.Password));
            headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBase64));
            return Task.FromResult<IAccessToken?>(null);
        }
    }
}
