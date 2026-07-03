using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Cognition.Translation.Models;
using Ph.Rest;

namespace Ph.Cognition.Translation.Services
{
    /// <summary>
    /// Uses Microsoft Cognitive Services to translate content from one language to another
    /// </summary>
    public sealed class MicrosoftTranslationService
    {
        private readonly AzureTranslateRestService restService;
        private readonly TranslationConfig config;

        public MicrosoftTranslationService(AzureTranslateRestService restService, IOptions<TranslationConfig> config)
        {
            this.restService = restService ?? throw new ArgumentNullException(nameof(restService));
            this.config = config.Value ?? throw new ArgumentNullException(nameof(config));
        }

        /// <summary>
        /// Translates the list of text requests from the current language to the target language denoted by the <paramref name="to"/> parameter.
        /// </summary>
        /// <param name="requests">One or more text strings to translate (maxiumum 100)</param>
        /// <param name="to">The language code to translate to</param>
        /// <param name="from">The optional language code to translate from. If left blank uses auto-detection.</param>
        /// <param name="suggestedFrom">Specifies a fallback language if the language of the input text can't be identified. Language autodetection is applied when the from parameter is omitted. If detection fails, the suggestedFrom language will be assumed.</param>
        /// <returns>A deserialised response, wrapped in a wrapper</returns>
        public async Task<ResponseWrapper<IEnumerable<TranslationResult>>> TranslateTextAsync(IEnumerable<TranslationRequest> requests, string to, string? from = null, string? suggestedFrom = null, CancellationToken cancellationToken = default)
        {
            var options = new TranslationOptions()
            {
                From = from,
                SuggestedFrom = suggestedFrom,
                TextType = TextType.Plain
            };

            return await TranslateAsync(requests, to, options, cancellationToken);
        }

        /// <summary>
        /// Translates the list of HTML requests from the current language to the target language denoted by the <paramref name="to"/> parameter.
        /// </summary>
        /// <param name="requests">One or more HTML strings to translate. The HTML must be well-formed.</param>
        /// <param name="to">The language code to translate to</param>
        /// <param name="from">The optional language code to translate from. If left blank uses auto-detection.</param>
        /// <param name="suggestedFrom">Specifies a fallback language if the language of the input text can't be identified. Language autodetection is applied when the from parameter is omitted. If detection fails, the suggestedFrom language will be assumed.</param>
        /// <returns>A deserialised response, wrapped in a wrapper</returns>
        public async Task<ResponseWrapper<IEnumerable<TranslationResult>>> TranslateHtmlAsync(IEnumerable<TranslationRequest> requests, string to, string? from = null, string? suggestedFrom = null, CancellationToken cancellationToken = default)
        {
            var options = new TranslationOptions()
            {
                From = from,
                SuggestedFrom = suggestedFrom,
                TextType = TextType.Html
            };

            return await TranslateAsync(requests, to, options, cancellationToken);
        }

        /// <summary>
        /// Translates a single text request from the current language to the target language denoted by the <paramref name="to"/> parameter.
        /// </summary>
        /// <param name="request">A text string to translate</param>
        /// <param name="to">The language code to translate to</param>
        /// <param name="from">The optional language code to translate from. If left blank uses auto-detection.</param>
        /// <param name="suggestedFrom">Specifies a fallback language if the language of the input text can't be identified. Language autodetection is applied when the from parameter is omitted. If detection fails, the suggestedFrom language will be assumed.</param>
        public async Task<ResponseWrapper<IEnumerable<TranslationResult>>> TranslateTextAsync(TranslationRequest request, string to, string? from = null, string? suggestedFrom = null, CancellationToken cancellationToken = default)
        {
            var options = new TranslationOptions()
            {
                From = from,
                SuggestedFrom = suggestedFrom,
                TextType = TextType.Plain
            };

            return await TranslateAsync(request, to, options, cancellationToken);
        }

        /// <summary>
        /// Translates a single HTML request from the current language to the target language denoted by the <paramref name="to"/> parameter.
        /// </summary>
        /// <param name="request">An HTML string to translate. The HTML must be well-formed.</param>
        /// <param name="to">The language code to translate to</param>
        /// <param name="from">The optional language code to translate from. If left blank uses auto-detection.</param>
        /// <param name="suggestedFrom">Specifies a fallback language if the language of the input text can't be identified. Language autodetection is applied when the from parameter is omitted. If detection fails, the suggestedFrom language will be assumed.</param>
        public async Task<ResponseWrapper<IEnumerable<TranslationResult>>> TranslateHtmlAsync(TranslationRequest request, string to, string? from = null, string? suggestedFrom = null, CancellationToken cancellationToken = default)
        {
            var options = new TranslationOptions()
            {
                From = from,
                SuggestedFrom = suggestedFrom,
                TextType = TextType.Html
            };

            return await TranslateAsync(request, to, options, cancellationToken);
        }

        /// <summary>
        /// Translates the list of requests from the current language to the target language denoted by the <paramref name="to"/> parameter.
        /// </summary>
        /// <param name="requests">One or more text or HTML strings to translate (if HTML you must set this in the <paramref name="options"/>). Maximum of 100.</param>
        /// <param name="to">The language code to translate to</param>
        /// <param name="options">Optional translation options</param>
        /// <returns>A deserialised response, wrapped in a wrapper</returns>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="ArgumentNullException"></exception>
        public async Task<ResponseWrapper<IEnumerable<TranslationResult>>> TranslateAsync(IEnumerable<TranslationRequest> requests, string to, TranslationOptions? options = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(to))
            {
                throw new ArgumentException("You must supply the language to translate to", nameof(to));
            }

            ArgumentNullException.ThrowIfNull(requests);

            int requestCount = requests.Count();

            if (requestCount > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(requests), $"The number of requests must be less than 100 - you sent {requestCount}.");
            }

            var qs = new Dictionary<string, StringValues>()
            {
                { "api-version", config.ApiVersion },
                { "to", to }
            };

            if (options != null)
            {
                if (!string.IsNullOrEmpty(options.From))
                {
                    qs.Add("from", options.From);
                }

                if (!string.IsNullOrEmpty(options.SuggestedFrom))
                {
                    qs.Add("suggestedFrom", options.SuggestedFrom);
                }

                if (options.TextType.HasValue)
                {
                    qs.Add("textType", options.TextType.Value.ToString().ToLowerInvariant());
                }
            }

            var response = await restService.Post<IEnumerable<TranslationResult>>("translate", requests, qs, cancellationToken: cancellationToken);

            return response;
        }

        /// <summary>
        /// Translates a single request from the current language to the target language denoted by the <paramref name="to"/> parameter.
        /// </summary>
        /// <param name="request">A string of text or HTML (if HTML you must set this in the <paramref name="options"/>)</param>
        /// <param name="to">The language code to translate to</param>
        /// <param name="options">Optional translation options</param>
        /// <returns>A deserialised response, wrapped in a wrapper</returns>
        public async Task<ResponseWrapper<IEnumerable<TranslationResult>>> TranslateAsync(TranslationRequest request, string to, TranslationOptions? options = null, CancellationToken cancellationToken = default)
        {
            return await TranslateAsync([request], to, options, cancellationToken);
        }

        /// <summary>
        /// Translates a single request from the current language to the target language denoted by the <paramref name="to"/> parameter, optionally specifying the from language.
        /// </summary>
        /// <param name="text">The plain text to translate</param>
        /// <param name="to">The language code to translate to</param>
        /// <param name="from">The optional language to translate from. If not supplied will try and auto-detect this.</param>
        /// <returns>A deserialised response, wrapped in a wrapper</returns>
        public async Task<ResponseWrapper<IEnumerable<TranslationResult>>> TranslateAsync(string text, string to, string? from, CancellationToken cancellationToken = default)
        {
            TranslationOptions? options = null;

            if (!string.IsNullOrEmpty(from))
            {
                options = new TranslationOptions()
                {
                    From = from,
                };
            }

            return await TranslateAsync([new TranslationRequest(text)], to, options, cancellationToken);
        }
    }
}
