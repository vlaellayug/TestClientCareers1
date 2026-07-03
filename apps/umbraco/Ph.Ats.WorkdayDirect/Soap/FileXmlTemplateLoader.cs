using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Umbraco.Cms.Core.Extensions;

namespace Ph.Ats.WorkdayDirect.Soap
{
    /// <summary>
    /// Used to load XML templates from the file system.
    /// </summary>
    public sealed class FileXmlTemplateLoader : IXmlTemplateLoader
    {
        private readonly IWebHostEnvironment environment;
        private readonly string templateRootPath;

        public FileXmlTemplateLoader(IWebHostEnvironment env, IOptions<WorkdayConfig> config)
        {
            this.environment = env;
            this.templateRootPath = environment.MapPathContentRoot(config.Value.XmlTemplatesRootPath);
        }

        public Task<string> LoadXmlTemplateAsync(string folderName, string templateName, CancellationToken ct = default)
        {
            string path = Path.Combine(templateRootPath, folderName, templateName);

            return File.ReadAllTextAsync(path, ct);
        }
    }
}
