using Ph.OpenAI.Services;

namespace Ph.OpenAI
{
    /// <summary>
    /// Configuration for Open AI
    /// </summary>
    public class OpenAIConfig
    {
        public const string ConfigSectionName = "OpenAI";

        /// <summary>
        /// Get the name of the table used to log token usage
        /// </summary>
        public const string TokenLogTableName = "OpenAITokenLog";

        /// <summary>
        /// Gets the API key
        /// </summary>
        public required string ApiKey { get; set; }

        /// <summary>
        /// Gets the default model
        /// </summary>
        public required string DefaultModel { get; set; } = "gpt-4o-mini";

        /// <summary>
        /// Gets the default nano model, used for CV parsing and lightweight tasks
        /// </summary>
        public required string NanoModel { get; set; } = "gpt-4.1-nano";

        /// <summary>
        /// Gets the range of token limit values we can use
        /// </summary>
        public OpenAITokenLimits TokenLimits { get; set; } = new OpenAITokenLimits();

        /// <summary>
        /// Gets the CSS classes that define the content that the meta description is generated from
        /// </summary>
        public string[] MetaCssClasses { get; set; } = ["hero-heading", "lead", "section-intro", "card-body", "rich-text-heading", "cms-content", "intro-heading"];

        /// <summary>
        /// Checks whether it is configured
        /// </summary>
        /// <returns>True if configured; otherwise false</returns>
        public bool IsConfigured() => !string.IsNullOrEmpty(this.ApiKey);
    }
}