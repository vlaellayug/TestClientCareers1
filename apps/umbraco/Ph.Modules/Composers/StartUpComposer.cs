using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Extensions;

namespace Ph.Modules.Composers
{
    /// <summary>
    /// Registers the start-up components that run on application startup
    /// </summary>
    public sealed class StartUpComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Components().Append<RobotsStartUpComponent>();
        }
    }

    /// <summary>
    /// Used to check if a robots.txt exists and, if not, generate one
    /// </summary>
    public sealed class RobotsStartUpComponent : IComponent
    {
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly ILogger<RobotsStartUpComponent> logger;
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly IOptions<WebRoutingSettings> webRoutingSettings;

        public RobotsStartUpComponent(IWebHostEnvironment webHostEnvironment, ILogger<RobotsStartUpComponent> logger, IHttpContextAccessor httpContextAccessor, IOptions<WebRoutingSettings> webRoutingSettings)
        {
            this.webHostEnvironment = webHostEnvironment;
            this.logger = logger;
            this.httpContextAccessor = httpContextAccessor;
            this.webRoutingSettings = webRoutingSettings;
        }

        public void Initialize()
        {
            try
            {
                GenerateRobotsTxtFile();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in application start when attempting to generate the robots.txt file");
            }

            MigratePhDataFolder();
        }

        /// <summary>
        /// Creates the correct robots.txt file if it is missing or not correct for the current hosting environment
        /// </summary>
        private void GenerateRobotsTxtFile()
        {
            var robotsPath = webHostEnvironment.MapPathWebRoot("~/robots.txt");

            if (File.Exists(robotsPath) && IsRobotsCorrectForEnvironment(robotsPath))
            {
                return; // we already have one that is correct
            }
            else
            {
                logger.LogWarning("No robots.txt file detected or existing one is incorrect - we shall attempt to create a new one...");
            }

            string fileToLoadPath = webHostEnvironment.MapPathContentRoot(webHostEnvironment.IsProduction() ? "~/App_Plugins/Robots/Robots_Production.txt" : "~/App_Plugins/Robots/Robots_UAT.txt");

            if (File.Exists(fileToLoadPath))
            {
                var robotsContent = File.ReadAllText(fileToLoadPath);

                if (webHostEnvironment.IsProduction())
                {
                    // Add sitemap.xml 

                    var host = !string.IsNullOrEmpty(webRoutingSettings.Value.UmbracoApplicationUrl) ? webRoutingSettings.Value.UmbracoApplicationUrl : httpContextAccessor.HttpContext?.Request.GetBaseUrl();

                    if (!string.IsNullOrEmpty(host))
                    {
                        robotsContent += $"\n\nsitemap:{host.TrimEnd('/')}/sitemap.xml";
                    }
                }

                File.WriteAllText(robotsPath, robotsContent, Encoding.UTF8);

                logger.LogInformation("Created and written robots.txt file to  {path}", robotsPath);
            }
            else
            {
                logger.LogWarning("Could not load the robots file from {path} - please check it exists!", fileToLoadPath);
            }
        }

        /// <summary>
        /// Checks whether the existing robots.txt file is correct for the environment. This is based off reading the first line and comparing it to the expected value.
        /// </summary>
        /// <param name="robotsPath">The path to the robots file</param>
        /// <returns>True if correct; otherwise false</returns>
        private bool IsRobotsCorrectForEnvironment(string robotsPath)
        {
            string expectedLine = webHostEnvironment.IsProduction() ? "# Production" : "# Development";

            using (var fileStream = new FileStream(robotsPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                using (var readerForFileStream = new StreamReader(fileStream))
                {
                    string? firstLine = readerForFileStream?.ReadLine();

                    if (firstLine != null)
                    {
                        logger.LogInformation("The first line of the existing robots.txt file is '{firstLine}' in environment '{environment}'", firstLine, webHostEnvironment.EnvironmentName);
                        var expected = firstLine.InvariantContains(expectedLine);
                        if (!expected)
                        {
                            logger.LogWarning("The first line doesn't match what we expect for the environment {environment} - we will overwrite...", webHostEnvironment.EnvironmentName);
                        }

                        return expected;
                    }
                }
            }

            return false;
        }

        private void MigratePhDataFolder()
        {
            var oldPath = Path.GetFullPath(webHostEnvironment.MapPathContentRoot(PhConstants.Caching.OldPhDataDirectory));

            var newPath = Path.GetFullPath(webHostEnvironment.MapPathContentRoot(PhConstants.Caching.PhDataDirectory));

            if (Directory.Exists(oldPath) && !Directory.Exists(newPath))
            {
                try
                {
                    Directory.Move(oldPath, newPath);
                    logger.LogInformation("Migrated the PhData directory from {oldPath} to {newPath} successfully.", oldPath, newPath);
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Unable to move the PhData directory from {oldPath} to {newPath}", oldPath, newPath);
                }
            }
        }

        public void Terminate()
        {
        }
    }
}
