using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Ph.BasePackage.Configuration;
using Ph.Cognition.Captioning;
using Ph.Cognition.Translation.Services;
using Ph.OpenAI.Models;
using Ph.OpenAI.Services;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.Cognition.Services
{
    /// <summary>
    /// Service for classifying media. In this case, adding alt text to images using OpenAI image captioning and Microsoft translation services.
    /// </summary>
    public sealed class MediaClassifierService
    {
        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly IMediaService mediaService;
        private readonly ILocalizationService localizationService;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IOptions<ImagingConfig> imagingConfigOptions;
        private readonly IOptions<MediaCaptioningConfig> mediaCaptioningConfig;
        private readonly IOpenAIImageCaptionService imageCaptionService;
        private readonly MicrosoftTranslationService translationService;
        private readonly ILogger<MediaClassifierService> logger;
        private readonly IScopeProvider scopeProvider;
        private readonly Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment;
        private readonly IOptions<FeaturesConfig> featureConfig;
        private string? _culture;
        private IEnumerable<ILanguage>? _languages;

        public MediaClassifierService(IUmbracoContextFactory umbracoContextFactory, IMediaService mediaService, ILocalizationService localizationService, IWebHostEnvironment webHostEnvironment,
            IOptions<ImagingConfig> imagingConfigOptions, IOptions<MediaCaptioningConfig> mediaCaptioningConfig, IOpenAIImageCaptionService imageCaptionService, MicrosoftTranslationService translationService,
            ILogger<MediaClassifierService> logger, IScopeProvider scopeProvider, Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment, IOptions<FeaturesConfig> featureConfig)
        {
            this.umbracoContextFactory = umbracoContextFactory;
            this.mediaService = mediaService;
            this.localizationService = localizationService;
            this.webHostEnvironment = webHostEnvironment;
            this.imagingConfigOptions = imagingConfigOptions;
            this.mediaCaptioningConfig = mediaCaptioningConfig;
            this.imageCaptionService = imageCaptionService;
            this.translationService = translationService;
            this.logger = logger;
            this.scopeProvider = scopeProvider;
            this.hostingEnvironment = hostingEnvironment;
            this.featureConfig = featureConfig;
        }

        /// <summary>
        /// Gets the default culture for the site eg. en_US or en
        /// </summary>
        private string GetDefaultCulture()
        {
            _culture ??= localizationService.GetDefaultLanguageIsoCode();
            return _culture;
        }

        /// <summary>
        /// Gets all supported languages
        /// </summary>
        private IEnumerable<ILanguage> GetLanguages()
        {
            _languages ??= localizationService.GetAllLanguages().ToList();
            return _languages;
        }

        /// <summary>
        /// Adds alt text to all images missing them and also translates it to all configured languages
        /// </summary>
        /// <returns>A response with details</returns>
        public async Task<MediaClassifierResponse> AddAltTextDescriptionsToMedia(CancellationToken cancellationToken = default)
        {
            string altTextPropertyName = imagingConfigOptions.Value.AltTextAlias;

            var response = new MediaClassifierResponse();
            var stopwatch = Stopwatch.StartNew();
            int transactionsPerMinute = Math.Max(1, mediaCaptioningConfig.Value.RequestsPerMinute);

            var mediaMap = GetImagesToAddAltTextTo(altTextPropertyName);

            response.TotalMedia = mediaMap.Count;

            var transactionDelay = TimeSpan.FromSeconds(60d / transactionsPerMinute);

            logger.LogInformation("Add AltText Descriptions To Media called for {count} media items...", mediaMap.Count);

            foreach (var imageMapping in mediaMap)
            {
                if (imageMapping.Key.Url != null && imageMapping.Value != null)
                {
                    try
                    {
                        var result = await ClassifyImage(imageMapping.Key.Url, imageMapping.Value, true, transactionDelay, cancellationToken);

                        response.Errors += result.Errors;
                        response.MediaUpdated += result.MediaUpdated;
                        response.Warnings += result.Warnings;
                    }
                    catch (OperationCanceledException ex)
                    {
                        logger.LogWarning(ex, "Cancelled classifying image at image {id}: {url}", imageMapping.Key.Id, imageMapping.Key.Url);
                        throw;
                    }
                    catch (Exception ex)
                    {
                        response.Errors++;
                        logger.LogError(ex, "Error classifying image {id}: {url}", imageMapping.Key.Id, imageMapping.Key.Url);
                    }
                }
                else
                {
                    logger.LogWarning("The image {id}: {url} has no URL and/or mapped image", imageMapping.Key.Id, imageMapping.Key.Url);
                    response.Warnings++;
                }
            }

            stopwatch.Stop();
            response.TimeTaken = stopwatch.Elapsed;

            logger.LogInformation("Alt Text Classifier finished in {time}. Updated {updated} media items.", response.TimeTaken, response.MediaUpdated);

            return response;
        }

        /// <summary>
        /// Adds alt text to an image
        /// </summary>
        /// <param name="url">The URL of the image</param>
        /// <param name="image">The image to classify</param>
        /// <param name="save">Whether to call save on the Media</param>
        /// <param name="delay">Optional delay to add after calling service</param>
        /// <returns>A response with details</returns>
        public async Task<MediaClassifierResponse> ClassifyImage(Uri url, IMedia image, bool save, TimeSpan? delay = null, CancellationToken cancellationToken = default)
        {
            var response = new MediaClassifierResponse();

            var languages = GetLanguages();

            var altTextJson = image.GetValue<string>(imagingConfigOptions.Value.AltTextAlias);

            List<MultiLanguageTextboxData> multilingualData;

            if (string.IsNullOrEmpty(altTextJson))
            {
                multilingualData = GetEmptyMultiLanguageTextbox(languages);
            }
            else
            {
                multilingualData = JsonConvert.DeserializeObject<List<MultiLanguageTextboxData>>(altTextJson) ?? [];
                AugmentMultiLanguageTextbox(multilingualData, languages);
            }

            if (multilingualData.All(x => !string.IsNullOrEmpty(x.Text)))
            {
                return response;
            }

            string culture = GetDefaultCulture();

            var defaultLanguage = multilingualData.FirstOrDefault(x => x.Culture.InvariantEquals(culture))
                ?? multilingualData.FirstOrDefault();

            if (defaultLanguage != null)
            {
                bool changed = false;

                if (string.IsNullOrEmpty(defaultLanguage.Text))
                {
                    var transactionDelay = delay ?? TimeSpan.Zero;

                    defaultLanguage.Text = await GetCaptionFromImage(url, transactionDelay, cancellationToken);

                    changed = !string.IsNullOrEmpty(defaultLanguage.Text);
                }

                if (string.IsNullOrEmpty(defaultLanguage.Text))
                {
                    logger.LogWarning("The Image {id}: {url} had no default text to save or translate from", image.Id, url);
                    response.Warnings++;
                    return response;
                }

                if (featureConfig.Value.MediaTranslator)
                {
                    changed |= await TranslateData(multilingualData, defaultLanguage.Text, defaultLanguage.Culture ?? culture, cancellationToken);
                }
                else
                {
                    logger.LogDebug("Media Translator is disabled, so not translating alt text for {id}: {url}", image.Id, url);
                }

                if (changed)
                {
                    try
                    {
                        UpdateMedia(image, multilingualData, imagingConfigOptions.Value.AltTextAlias, save);
                        response.MediaUpdated++;
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error updating Alt Text for Media Image {id}: {url}", image.Id, url);
                        response.Errors++;
                    }
                }
            }
            else
            {
                logger.LogWarning("The Image {id}: {url} had no default language", image.Id, url);
                response.Warnings++;
            }

            return response;
        }

        /// <summary>
        /// Gets all the images from the Media section and maps them to their equivalent IMedia
        /// </summary>
        /// <param name="altTextPropertyName">The alt text property alias</param>
        /// <returns>A mapping</returns>
        public Dictionary<MediaImage, IMedia?> GetImagesToAddAltTextTo(string altTextPropertyName)
        {
            var useOverride = webHostEnvironment.IsDevelopment() && imagingConfigOptions.Value.EnableOverrideLink && !string.IsNullOrEmpty(imagingConfigOptions.Value.OverrideLink);

            Uri baseUri = useOverride ? new Uri(imagingConfigOptions.Value.OverrideLink ?? "https://localhost") : hostingEnvironment.ApplicationMainUrl;

            using (var ctx = umbracoContextFactory.EnsureUmbracoContext())
            {
                var images = ctx.UmbracoContext.Media?.GetAtRoot().SelectMany(x => x.DescendantsOrSelf())
                 .Where(x => x.IsDocumentType(Umbraco.Cms.Core.Constants.Conventions.MediaTypes.Image) && x.HasProperty(altTextPropertyName))
                 .Select(m => new MediaImage()
                 {
                     Id = m.Id,
                     Key = m.Key,
                     Url = useOverride ? new Uri(baseUri, m.Url(culture: null, mode: UrlMode.Relative)) : new Uri(m.Url(culture: null, mode: UrlMode.Absolute))
                 })
                  ?? [];

                var mediaIds = images.Select(x => x.Key);
                var mediaItems = mediaService.GetByIds(mediaIds).ToDictionary(m => m.Id);

                return images.ToDictionary(x => x, x => mediaItems.GetValueOrDefault(x.Id));
            }
        }

        /// <summary>
        /// Uses OpenAI to get a caption from an image at a URL.
        /// </summary>
        /// <param name="url">The image URL (must be publicly accessible)</param>
        /// <param name="transactionDelay">The delay to wait after the call to avoid rate limit issues</param>
        /// <param name="cancellationToken">A cancellation token</param>
        /// <returns>The image caption (or empty string if it fails)</returns>
        private async Task<string> GetCaptionFromImage(Uri url, TimeSpan transactionDelay, CancellationToken cancellationToken)
        {
            var stopwatch = Stopwatch.StartNew();
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, mediaCaptioningConfig.Value.TimeoutSeconds)));

            try
            {
                var result = await imageCaptionService.GenerateCaptionAsync(new ImageCaptionRequest
                {
                    DetailLevel = mediaCaptioningConfig.Value.DetailLevel,
                    ImageUrl = url,
                    MaxOutputTokens = mediaCaptioningConfig.Value.MaxOutputTokens,
                    Model = mediaCaptioningConfig.Value.Model,
                    Prompt = mediaCaptioningConfig.Value.Prompt
                }, cancellationToken: timeoutCts.Token);

                if (result.Success && !string.IsNullOrEmpty(result.Caption))
                {
                    logger.LogDebug("OpenAI generated caption for image {url} with {length} characters", url, result.Caption.Length);

                    return result.Caption;
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("Image caption generation timed out for image {url}", url);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Image caption generation error for image {url}: {message}", url, ex.Message);
            }
            finally
            {
                stopwatch.Stop();

                if (transactionDelay > TimeSpan.Zero)
                {
                    var remainingDelay = transactionDelay - stopwatch.Elapsed;
                    if (remainingDelay > TimeSpan.Zero)
                    {
                        await Task.Delay(remainingDelay.Add(TimeSpan.FromMilliseconds(500)), cancellationToken);
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Gets any empty collection of multi-language text boxes with the ISO culture code populated for each configured language
        /// </summary>
        /// <param name="languages">The current languages</param>
        /// <returns>A list of multi-language text boxes</returns>
        public static List<MultiLanguageTextboxData> GetEmptyMultiLanguageTextbox(IEnumerable<ILanguage> languages)
        {
            return languages.Select(x => new MultiLanguageTextboxData { Culture = x.IsoCode, Text = string.Empty }).ToList();
        }

        /// <summary>
        /// Takes an existing collection of multi-language text boxes and adds any missing ISO culture codes so we have one for every configured language
        /// </summary>
        /// <param name="existing">The existing list of boxes</param>
        /// <param name="languages">The current languages</param>
        public static void AugmentMultiLanguageTextbox(List<MultiLanguageTextboxData> existing, IEnumerable<ILanguage> languages)
        {
            var existingCultures = existing.Select(x => x.Culture).Where(x => !string.IsNullOrWhiteSpace(x)).ToHashSet(StringComparer.OrdinalIgnoreCase);

            var culturesToAdd = languages.Select(x => x.IsoCode).Where(x => !existingCultures.Contains(x));

            existing.AddRange(culturesToAdd.Select(culture => new MultiLanguageTextboxData { Culture = culture, Text = string.Empty }));
        }

        /// <summary>
        /// Uses MS Translate service to translate alt text of empty values based on the given caption
        /// </summary>
        /// <param name="data">The alt text data</param>
        /// <param name="caption">The English caption to translate from</param>
        /// <param name="cancellationToken">A cancellation token</param>
        /// <returns>The text box data translated</returns>
        private async Task<bool> TranslateData(List<MultiLanguageTextboxData> data, string caption, string sourceCulture, CancellationToken cancellationToken)
        {
            bool changed = false;
            string normalizedSourceCulture = NormalizeTranslationCulture(sourceCulture);

            foreach (var langBox in data.Where(x => string.IsNullOrEmpty(x.Text)))
            {
                string normalizedTargetCulture = NormalizeTranslationCulture(langBox.Culture);

                if (string.IsNullOrEmpty(normalizedTargetCulture) || normalizedTargetCulture.InvariantEquals(normalizedSourceCulture))
                {
                    langBox.Text = caption;
                    changed = true;
                    continue;
                }

                var response = await translationService.TranslateAsync(caption, normalizedTargetCulture, normalizedSourceCulture, cancellationToken);

                if (response.Success && response.Model != null)
                {
                    string translated = response.Model.FirstOrDefault()?.Translations.FirstOrDefault()?.Text ?? caption;
                    langBox.Text = translated;
                    changed = true;

                    logger.LogInformation("Translated image caption to {culture} with {length} characters", langBox.Culture, translated.Length);
                }
                else
                {
                    logger.LogWarning("Failed to translate image caption from {sourceCulture} to {culture}: {message}", normalizedSourceCulture, langBox.Culture, response.ErrorMessage);
                    langBox.Text = caption;
                    changed = true;
                }

                await Task.Delay(100, cancellationToken);
            }

            return changed;
        }

        private static string NormalizeTranslationCulture(string? culture)
        {
            if (string.IsNullOrWhiteSpace(culture))
            {
                return string.Empty;
            }

            string normalized = culture.Trim().Replace('_', '-');
            int separatorIndex = normalized.IndexOf('-');

            if (separatorIndex > 0)
            {
                normalized = normalized[..separatorIndex];
            }

            return normalized.ToLowerInvariant();
        }

        /// <summary>
        /// Updates the media with the populated alt text values and saves it
        /// </summary>
        /// <param name="media">The media to update</param>
        /// <param name="data">The text box alt text to update with</param>
        /// <param name="altTextPropertyName">The alt text property alias</param>
        /// <param name="save">Whether to call save after updating</param>
        private void UpdateMedia(IMedia media, List<MultiLanguageTextboxData> data, string altTextPropertyName, bool save)
        {
            var json = JsonConvert.SerializeObject(data, Formatting.None);

            media.SetValue(altTextPropertyName, json);

            if (save)
            {
                using var scope = scopeProvider.CreateScope();
                using var _ = scope.Notifications.Suppress();
                mediaService.Save(media);
                scope.Complete();
            }
        }

        /// <summary>
        /// Represents an image in Umbraco
        /// </summary>
        public class MediaImage
        {
            public int Id { get; set; }

            public Guid Key { get; set; }

            public Uri? Url { get; set; }

            public override string ToString() => $"{Id}: {Key}: {Url}";
        }

        /// <summary>
        /// Represents multi language text box data.
        /// </summary>
        public class MultiLanguageTextboxData
        {
            /// <summary>
            /// Gets or sets the culture.
            /// </summary>
            [JsonProperty("culture")]
            public string? Culture { get; set; }

            /// <summary>
            /// Gets or sets the text.
            /// </summary>
            [JsonProperty("text")]
            public string? Text { get; set; }

            public override string ToString() => $"{Culture}: {Text}";
        }
    }
}
