using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Represents the Job Alert Settings
    /// </summary>
    /// <remarks>
    /// Most of these are accessed directly in the Job Alert services email builder
    /// </remarks>
    public sealed class JobAlertSettings : PublishedContentModel
    {
        public JobAlertSettings(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the text for the CTA that asks a candidate to sign up
        /// </summary>
        [Required]
        public string SignUpCTA => this.Value<string>("signUpCTA", fallback: Fallback.ToLanguage) ?? string.Empty;

        /// <summary>
        /// Gets the text for the create alert button
        /// </summary>
        [Required]
        public string SignUpButton => this.Value<string>("signUpButton", fallback: Fallback.ToLanguage) ?? "Create Alert";

        /// <summary>
        /// Gets the heading for the sign-up form content shown in modal
        /// </summary>
        [Required]
        public string SignUpFormHeading => this.Value<string>("signUpFormHeading", fallback: Fallback.ToLanguage) ?? string.Empty;

        /// <summary>
        /// Gets the sign-up form content shown in modal
        /// </summary>
        [Required]
        public RichTextValue? SignUpFormContent => this.GetRichText("signUpFormContent");

        /// <summary>
        /// Gets the sign-up form content shown in modal
        /// </summary>
        [Required]
        public RichTextValue? SignUpFormSuccess => this.GetRichText("signUpSuccess");

        /// <summary>
        /// Gets any referrers to add to the job alert URL links
        /// </summary>
        [JsonIgnore]
        public List<KeyValuePair<string, string?>> Referrers => this.Value<List<KeyValuePair<string, string?>>>("referrers") ?? new List<KeyValuePair<string, string?>>();
    }
}
