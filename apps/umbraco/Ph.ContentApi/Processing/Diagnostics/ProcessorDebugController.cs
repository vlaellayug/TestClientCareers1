using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

namespace Ph.ContentApi.Processing.Diagnostics
{
    /// <summary>
    /// Development-only endpoint for viewing processor usage statistics.
    /// </summary>
    [ApiController]
    [Route("api/debug/processors")]
    public class ProcessorDebugController : ControllerBase
    {
        private readonly ProcessorUsageTracker usageTracker;
        private readonly IWebHostEnvironment environment;

        public ProcessorDebugController(ProcessorUsageTracker usageTracker, IWebHostEnvironment environment)
        {
            this.usageTracker = usageTracker;
            this.environment = environment;
        }

        /// <summary>
        /// Gets the processor usage report.
        /// </summary>
        /// <param name="format">Output format: 'json' (default) or 'html'</param>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult GetReport([FromQuery] string format = "json")
        {
            if (!this.environment.IsDevelopment())
            {
                return NotFound();
            }

            var report = this.usageTracker.GetReport();

            if (format.Equals("html", StringComparison.OrdinalIgnoreCase))
            {
                return Content(GenerateHtmlReport(report), "text/html");
            }

            return Ok(report);
        }

        /// <summary>
        /// Clears the runtime usage statistics.
        /// </summary>
        [HttpDelete]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult ClearStatistics()
        {
            if (!this.environment.IsDevelopment())
            {
                return NotFound();
            }

            this.usageTracker.ClearStatistics();
            return NoContent();
        }

        private static string GenerateHtmlReport(ProcessorUsageReport report)
        {
            var sb = new StringBuilder();

            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html><head>");
            sb.AppendLine("<title>Processor Debug Report</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; margin: 40px; background: #f5f5f5; }");
            sb.AppendLine("h1, h2 { color: #333; }");
            sb.AppendLine("table { border-collapse: collapse; width: 100%; margin-bottom: 30px; background: white; box-shadow: 0 1px 3px rgba(0,0,0,0.1); }");
            sb.AppendLine("th, td { border: 1px solid #ddd; padding: 12px 15px; text-align: left; }");
            sb.AppendLine("th { background: #4a5568; color: white; font-weight: 600; }");
            sb.AppendLine("tr:nth-child(even) { background: #f8f9fa; }");
            sb.AppendLine("tr:hover { background: #e2e8f0; }");
            sb.AppendLine(".summary { background: white; padding: 20px; border-radius: 8px; margin-bottom: 30px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); }");
            sb.AppendLine(".summary p { margin: 5px 0; }");
            sb.AppendLine(".actions { margin-bottom: 20px; }");
            sb.AppendLine(".btn { padding: 10px 20px; background: #e53e3e; color: white; border: none; border-radius: 4px; cursor: pointer; }");
            sb.AppendLine(".btn:hover { background: #c53030; }");
            sb.AppendLine("</style>");
            sb.AppendLine("</head><body>");

            sb.AppendLine($"<h1>Processor Debug Report</h1>");
            sb.AppendLine($"<div class='summary'>");
            sb.AppendLine($"<p><strong>Environment:</strong> {report.Environment}</p>");
            sb.AppendLine($"<p><strong>Generated:</strong> {report.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC</p>");
            sb.AppendLine($"<p><strong>Total Processed:</strong> {report.Summary.TotalProcessed}</p>");
            sb.AppendLine($"<p><strong>Unique Properties:</strong> {report.Summary.UniqueProperties}</p>");
            sb.AppendLine("</div>");

            sb.AppendLine("<div class='actions'>");
            sb.AppendLine("<button class='btn' onclick=\"fetch('/api/debug/processors', {method:'DELETE'}).then(()=>location.reload())\">Clear Statistics</button>");
            sb.AppendLine("</div>");

            // Registered Processors Table
            sb.AppendLine("<h2>Registered Processors (Priority Order)</h2>");
            sb.AppendLine("<table>");
            sb.AppendLine("<tr><th>Priority</th><th>Processor</th><th>Handles</th></tr>");
            foreach (var entry in report.RegisteredProcessors)
            {
                sb.AppendLine($"<tr><td>{entry.Priority}</td><td>{entry.Processor}</td><td>{entry.Handles}</td></tr>");
            }
            sb.AppendLine("</table>");

            // Property Usage Table
            sb.AppendLine("<h2>Property Usage</h2>");
            if (report.PropertyUsage.Count == 0)
            {
                sb.AppendLine("<p>No properties have been processed yet. Make some API requests to see usage data.</p>");
            }
            else
            {
                sb.AppendLine("<table>");
                sb.AppendLine("<tr><th>Property Name</th><th>Property Type</th><th>Processor</th><th>Hit Count</th></tr>");
                foreach (var entry in report.PropertyUsage)
                {
                    sb.AppendLine($"<tr><td>{entry.PropertyName}</td><td>{entry.PropertyType}</td><td>{entry.Processor}</td><td>{entry.HitCount}</td></tr>");
                }
                sb.AppendLine("</table>");
            }

            sb.AppendLine("</body></html>");

            return sb.ToString();
        }
    }
}
