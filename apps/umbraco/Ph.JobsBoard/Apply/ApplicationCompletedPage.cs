using System.Text.Json.Serialization;
using Ph.BasePackage.Core;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Apply
{
    [PublishedModel("applicationCompleted")]
    public sealed class ApplicationCompletedPage : StandardContentWithBlocksModelBase
    {
        public ApplicationCompletedPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        private string? _successHeading;
        private IHtmlEncodedString? _successMessage;

        /// <summary>
        /// Gets the heading
        /// </summary>
        public string? SuccessHeading
        {
            get => _successHeading ?? this.Value<string>("successHeading", fallback: Fallback.ToLanguage);
            set => _successHeading = value;
        }

        /// <summary>
        /// Gets the message shown when there is a successful application
        /// </summary>
        public IHtmlEncodedString? SuccessMessage
        {
            get => _successMessage ?? this.Value<IHtmlEncodedString>("successMessage", fallback: Fallback.ToLanguage);
            set => _successMessage = value;
        }

        /// <summary>
        /// Gets any error message that may have occurred
        /// </summary>
        [JsonIgnore]
        public IHtmlEncodedString? ErrorMessage { get; set; }

        /// <summary>
        /// Gets any raw error text
        /// </summary>
        [JsonIgnore]
        public string? ErrorText { get; set; }

        /// <summary>
        /// Gets the application data
        /// </summary>
        [JsonIgnore]
        public IApplyData? ApplicationData { get; set; }
    }
}
