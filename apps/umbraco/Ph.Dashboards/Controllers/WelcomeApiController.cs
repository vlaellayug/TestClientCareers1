using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.Dashboards.Services;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.BackOffice.Controllers;

namespace Ph.Dashboards.Controllers
{
    /// <summary>
    /// Gets data for the Welcome page
    /// </summary>
    public sealed class WelcomeApiController : UmbracoAuthorizedJsonController
    {
        private readonly IBackOfficeSecurityAccessor backOfficeSecurityAccessor;
        private readonly IOptionsMonitor<HostingSettings> hostingSettingOptions;
        private readonly IUmbracoVersion umbracoVersion;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IUmbracoDatabaseFactory databaseFactory;
        private readonly WelcomeApiContentService welcomeApiContentService;

        public WelcomeApiController(IBackOfficeSecurityAccessor backOfficeSecurityAccessor, IOptionsMonitor<HostingSettings> hostingSettingOptions, IUmbracoVersion umbracoVersion, IWebHostEnvironment webHostEnvironment, IUmbracoDatabaseFactory databaseFactory, WelcomeApiContentService welcomeApiContentService)
        {
            this.backOfficeSecurityAccessor = backOfficeSecurityAccessor ?? throw new ArgumentNullException(nameof(backOfficeSecurityAccessor));
            this.hostingSettingOptions = hostingSettingOptions ?? throw new ArgumentNullException(nameof(hostingSettingOptions));
            this.umbracoVersion = umbracoVersion ?? throw new ArgumentNullException(nameof(umbracoVersion));
            this.webHostEnvironment = webHostEnvironment ?? throw new ArgumentNullException(nameof(webHostEnvironment));
            this.databaseFactory = databaseFactory ?? throw new ArgumentNullException(nameof(databaseFactory));
            this.welcomeApiContentService = welcomeApiContentService;
        }

        /// <summary>
        /// Gets the server and database information for the welcome page
        /// </summary>
        /// <returns>Some server data</returns>
        public ActionResult<ServerMessage> GetServerInfo()
        {
            bool? authenticated = backOfficeSecurityAccessor.BackOfficeSecurity?.IsAuthenticated();

            if (authenticated == null || authenticated.Value == false)
            {
                return NotFound();
            }

            bool? isAdmin = backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser?.IsAdmin();

            if (isAdmin.HasValue && isAdmin.Value == true)
            {
                bool debugMode = hostingSettingOptions.CurrentValue.Debug;

                var builder = new System.Data.Common.DbConnectionStringBuilder
                {
                    ConnectionString = databaseFactory.ConnectionString
                };

                var returnMessage = new ServerMessage
                {
                    Display = true,
                    HostingEnvironment = webHostEnvironment.EnvironmentName,
                    UmbracoVersion = umbracoVersion.Version.ToString(),
                    DebugVersion = debugMode ? "Debug" : "Release",
                    DbName = builder["Database"].ToString() ?? "[Unknown]",
                    DbServer = builder["Server"].ToString() ?? "[Unknown]",
                    DbUser = builder["User Id"].ToString() ?? "[Unknown]"
                };

                if (!webHostEnvironment.IsDevelopment() && debugMode)
                {
                    returnMessage.AlertClass = "alert-warn";
                }

                if (webHostEnvironment.IsDevelopment() && !returnMessage.DbUser.ContainsCaseInsensitive("dev"))
                {
                    returnMessage.AlertClass = "alert-warn";
                }

                if (webHostEnvironment.IsProduction() && !returnMessage.DbUser.ContainsCaseInsensitive("prod"))
                {
                    returnMessage.AlertClass = "alert-warn";
                }

                string? frontDoorId = Request.Headers["X-Azure-FDID"];

                if (!string.IsNullOrEmpty(frontDoorId))
                {
                    frontDoorId = ", Front Door ID: " + frontDoorId;
                }

                returnMessage.Messages.Add(new AlertMessage($"Site is running on {Environment.MachineName} ({Environment.OSVersion}){frontDoorId}", "alert-info"));

                return returnMessage;
            }
            else
            {
                var message = new ServerMessage
                {
                    Display = false
                };

                if (webHostEnvironment.IsStaging())
                {
                    message.Messages.Add(new AlertMessage("Note: You are currently on the UAT (Staging) site. Changes you make here won't be published to your live production site."));
                }

                return message;
            }
        }

        /// <summary>
        /// Gets the raw Welcome API JSON
        /// </summary>
        public async Task<string> GetWelcomeApiContent(CancellationToken cancellationToken = default)
        {
            return await welcomeApiContentService.GetWelcomeApiJson(cancellationToken);
        }

        /// <summary>
        /// Represents a server message returned to the Welcome page
        /// </summary>
        public sealed class ServerMessage
        {
            /// <summary>
            /// Gets a collection of messages
            /// </summary>
            public List<AlertMessage> Messages { get; set; }

            /// <summary>
            /// Gets or sets the alert CSS class.
            /// </summary>
            public string AlertClass { get; set; } = "alert-info";

            public string UmbracoVersion { get; set; } = string.Empty;

            public string DebugVersion { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the name of the database.
            /// </summary>
            public string DbName { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the database user.
            /// </summary>
            public string DbUser { get; set; } = string.Empty;

            /// <summary>
            /// Get the DB server name
            /// </summary>
            public string DbServer { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the message.
            /// </summary>
            public string Message { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets a value indicating whether this <see cref="ServerMessage"/> is displayed
            /// </summary>
            public bool Display { get; set; }

            /// <summary>
            /// Gets the web hosting environment name
            /// </summary>
            public string HostingEnvironment { get; set; } = string.Empty;

            /// <summary>
            /// Instantiate
            /// </summary>
            public ServerMessage()
            {
                Messages = [];
            }
        }

        /// <summary>
        /// Represents an alert message that can be returned
        /// </summary>
        public sealed class AlertMessage
        {
            /// <summary>
            /// Creates an alert message
            /// </summary>
            public AlertMessage()
            {
            }

            /// <summary>
            /// Get the message
            /// </summary>
            public string Message { get; set; } = string.Empty;

            /// <summary>
            /// Get the CSS class for the message
            /// </summary>
            public string CssClass { get; set; } = string.Empty;


            /// <summary>
            /// Creates an alert message
            /// </summary>
            /// <param name="message">The message to show in the alert</param>
            /// <param name="cssClass">The css class of the alert</param>
            public AlertMessage(string message, string cssClass)
            {
                Message = message;
                CssClass = cssClass;
            }

            /// <summary>
            /// Creates an alert message
            /// </summary>
            /// <param name="message">The message to show in the alert</param>
            public AlertMessage(string message)
            {
                Message = message;
            }
        }
    }
}