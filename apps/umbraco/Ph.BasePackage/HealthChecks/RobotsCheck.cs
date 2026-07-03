using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Extensions;
using System.Text.RegularExpressions;
using Umbraco.Cms.Core.HealthChecks;

namespace Ph.BasePackage.HealthChecks
{
    /// <summary>
    /// Robots.txt health check
    /// </summary>
    [HealthCheck("9b0957ba-513a-46ba-83a5-68eccddbdbf2", "Robots.txt",
    Description = "Checks for and creates a robots.txt file.",
    Group = "SEO")]
    public sealed partial class RobotsCheck : HealthCheck
    {
        private readonly string robotsPath;
        private static readonly Regex DisallowRegex = RobotsRegex();
        private readonly ILogger<RobotsCheck> logger;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IHttpContextAccessor httpContextAccessor;

        public RobotsCheck(ILogger<RobotsCheck> logger, IWebHostEnvironment webHostEnvironment, IHttpContextAccessor httpContextAccessor)
        {
            this.robotsPath = webHostEnvironment.MapPathWebRoot("~/robots.txt");
            this.logger = logger;
            this.webHostEnvironment = webHostEnvironment;
            this.httpContextAccessor = httpContextAccessor;
        }

        public override Task<IEnumerable<HealthCheckStatus>> GetStatus()
        {
            return Task.FromResult<IEnumerable<HealthCheckStatus>>(CheckForRobotsTxtFile());
        }

        /// <summary>
        /// Executes any health check action
        /// </summary>
        /// <param name="action">The action name</param>
        public override HealthCheckStatus ExecuteAction(HealthCheckAction action)
        {
            switch (action.Alias)
            {
                case "addBlockingRobotsTxtFile":
                    return AddBlockingRobotsTxtFile();

                case "addStandardLiveRobotsTxtFile":
                    return AddStandardLiveRobotsTxtFile();

                default:
                    throw new ArgumentOutOfRangeException(nameof(action));
            }
        }

        private List<HealthCheckStatus> CheckForRobotsTxtFile()
        {
            List<HealthCheckStatus> statuses = new(2);

            var success = File.Exists(this.robotsPath);

            var message = success
                ? "Success"
                : "Failed";

            var actions = new List<HealthCheckAction>();

            if (!success)
            {
                actions.Add(new HealthCheckAction("addBlockingRobotsTxtFile", Id)
                {
                    Name = "Add Blocking",
                    Description = "Adds a robots.txt file that blocks access to all files."
                });

                actions.Add(new HealthCheckAction("addStandardLiveRobotsTxtFile", Id)
                {
                    Name = "Add Live",
                    Description = "Adds a standard robots.txt file that grants access to all files and adds sitemap.xml reference."
                });
            }

            statuses.Add(new HealthCheckStatus(message)
            {
                ResultType = success ? StatusResultType.Success : StatusResultType.Error,
                Actions = actions
            });

            if (success)
            {
                try
                {
                    var envStatus = CheckRobotsIsOkForEnvironment();

                    if (envStatus != null)
                    {
                        statuses.Add(envStatus);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error creatings robots.txt file");
                }
            }

            return statuses;
        }

        private HealthCheckStatus? CheckRobotsIsOkForEnvironment()
        {
            string contents = File.ReadAllText(this.robotsPath);

            bool disallow = DisallowRegex.IsMatch(contents);

            if (webHostEnvironment.IsProduction() && disallow)
            {
                return new HealthCheckStatus("It looks like you have disallowed some robots in the live environment. Check your robots.txt file to ensure this is correct.")
                {
                    ResultType = StatusResultType.Warning
                };
            }
            else if ((webHostEnvironment.IsDevelopment() || webHostEnvironment.IsStaging()) && !disallow)
            {
                return new HealthCheckStatus("It looks like you haven't disallowed all robots in the dev/uat environment. Check your robots.txt file.")
                {
                    ResultType = StatusResultType.Error
                };
            }

            return null;
        }

        private HealthCheckStatus AddBlockingRobotsTxtFile()
        {
            const string content = @"User-agent: *
Disallow: /
";

            return WriteRobotsTxtFile(content);
        }

        private HealthCheckStatus AddStandardLiveRobotsTxtFile()
        {
            string content = @"User-agent: *
Allow: /
";
            try
            {
                if (File.Exists(webHostEnvironment.MapPathWebRoot("~/sitemap.xml")) && httpContextAccessor.HttpContext != null)
                {
                    var request = httpContextAccessor.HttpContext.Request;
                    string baseUrl = request.GetBaseUrl();

                    content += Environment.NewLine + "Sitemap: " + baseUrl + "/sitemap.xml" + Environment.NewLine;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, content);

                return new HealthCheckStatus("There was an error adding sitemap.xml to robot.txt")
                {
                    ResultType = StatusResultType.Warning
                };
            }

            return WriteRobotsTxtFile(content);
        }

        private HealthCheckStatus WriteRobotsTxtFile(string content)
        {
            var success = false;
            var message = string.Empty;

            try
            {
                File.WriteAllText(webHostEnvironment.MapPathWebRoot("~/robots.txt"), content);
                success = true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Could not write robots.txt to the root of the site");
            }

            return new HealthCheckStatus(message)
            {
                ResultType = success ? StatusResultType.Success : StatusResultType.Error,
                Actions = []
            };
        }

        [GeneratedRegex(@".*(disallow:(\s*)/).*", RegexOptions.IgnoreCase, "en-GB")]
        private static partial Regex RobotsRegex();
    }
}
