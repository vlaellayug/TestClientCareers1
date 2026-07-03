using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;
using Ph.EasyApply.Helpers;

namespace Ph.EasyApply.GenericApi.Services
{
    /// <summary>
    /// Default implementation of <see cref="IApplicationApiOrchestrator"/> responsible for orchestrating
    /// application form operations by delegating to appropriate adapters and sources based on configuration.
    /// This class acts as a facade, abstracting the underlying provider-specific implementations.
    /// </summary>
    public sealed class ApplicationApiOrchestrator : IApplicationApiOrchestrator
    {
        /// <summary>
        /// A read-only dictionary caching <see cref="IApplicationProviderAdapter"/> instances,
        /// keyed by their <see cref="ApplicationFormProvider"/>. This allows for efficient retrieval of the correct adapter for a given provider.
        /// </summary>
        private readonly Dictionary<ApplicationFormProvider, IApplicationProviderAdapter> adapters;

        /// <summary>
        /// A read-only dictionary caching <see cref="IApplicationFormSource"/> instances,
        /// keyed by their <see cref="ApplicationFormProvider"/>. This allows for efficient retrieval of the correct data source for a given provider.
        /// </summary>
        private readonly Dictionary<ApplicationFormProvider, IApplicationFormSource> sources;
        private readonly IApplicationFormContentProvider contentProvider;
        private readonly IApplicationFormDiskCacheService formDiskCacheService;
        private readonly IDefaultLanguageService defaultLanguageService;

        /// <summary>
        /// Configuration settings related to application features, including feature flags
        /// and the currently configured application form provider.
        /// </summary>
        private readonly FeaturesConfig featureConfig;

        /// <summary>
        /// Gets the global apply configuration
        /// </summary>
        private readonly ApplicationFormRenderOptions formRenderOptions;

        /// <summary>
        /// Initializes a new instance of the <see cref="ApplicationApiOrchestrator"/> class.
        /// </summary>
        /// <param name="adapters">A collection of all registered <see cref="IApplicationProviderAdapter"/> implementations.</param>
        /// <param name="sources">A collection of all registered <see cref="IApplicationFormSource"/> implementations.</param>
        /// <param name="featureConfig">The application's feature configuration, wrapped in <see cref="IOptions{TOptions}"/>.</param>
        public ApplicationApiOrchestrator(IEnumerable<IApplicationProviderAdapter> adapters, IEnumerable<IApplicationFormSource> sources, IApplicationFormContentProvider contentProvider,
            IApplicationFormDiskCacheService formDiskCacheService, IDefaultLanguageService defaultLanguageService, IOptions<FeaturesConfig> featureConfig, IOptions<ApplyConfig> applyConfig)
        {
            // Group adapters by their provider and create a dictionary.
            // If multiple adapters are registered for the same provider, ToDictionary(..., x => x.Last()) ensures
            // that the last registered adapter for that provider is used, effectively allowing for overrides.
            this.adapters = adapters
                .GroupBy(x => x.Provider)
                .ToDictionary(x => x.Key, x => x.Last());

            // Group sources by their provider and create a dictionary, similar to adapters.
            // This ensures that the last registered source for a given provider is used.
            this.sources = sources
                .GroupBy(x => x.Provider)
                .ToDictionary(x => x.Key, x => x.Last());

            this.contentProvider = contentProvider;
            this.formDiskCacheService = formDiskCacheService;
            this.defaultLanguageService = defaultLanguageService;

            // Extract the current configuration settings.
            this.featureConfig = featureConfig.Value;
            var config = applyConfig.Value;
            formRenderOptions = new ApplicationFormRenderOptions
            {
                SchemaVersion = config.SchemaVersion,
                FormType = config.ApplyFormType
            };
        }

        /// <summary>
        /// Asynchronously retrieves an application form for a specific job and language.
        /// This method orchestrates fetching raw form data from the configured source and then
        /// transforming it into a structured response using the configured adapter.
        /// </summary>
        /// <param name="jobId">The unique identifier of the job for which to retrieve the application form.</param>
        /// <param name="languageCode">The preferred language code for the form (e.g., "en-US"). Can be null or empty.</param>
        /// <param name="ct">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation, yielding an <see cref="ApplicationFormResponse"/>.</returns>
        /// <exception cref="InvalidOperationException">Thrown if application forms are disabled or no provider is configured.</exception>
        /// <exception cref="NotSupportedException">Thrown if no adapter or source is registered for the configured provider.</exception>
        public async Task<ApplicationFormResponse> GetFormAsync(string jobId, string? languageCode, CancellationToken ct)
        {
            // Resolve the incoming language to a configured site language before using it as a cache key.
            var normalizedLanguageCode = defaultLanguageService.GetCultureFromHeaderOrDefault(languageCode);
            // Determine the required application form provider based on feature configuration.
            var provider = GetRequiredProvider();
            // Retrieve the specific data source implementation for the determined provider.
            var source = GetRequiredSource(provider);

            var cached = await formDiskCacheService.GetAsync(jobId, normalizedLanguageCode, ct);
            if (cached is not null)
            {
                return cached;
            }

            var contentTask = contentProvider.GetContentAsync(new ApplicationFormContentRequest
            {
                Provider = provider,
                LanguageCode = normalizedLanguageCode
            }, ct);

            Task<ApplicationFormSourceData> sourceDataTask;
            try
            {
                sourceDataTask = source.GetFormSourceDataAsync(new ApplicationFormSourceRequest
                {
                    JobId = jobId,
                    LanguageCode = normalizedLanguageCode
                }, ct);

                await Task.WhenAll(contentTask, sourceDataTask);
            }
            catch (KeyNotFoundException ex)
            {
                var notFoundContent = await contentTask;
                throw new ApplicationJobNotFoundException(ex.Message, BuildJobNotFoundContent(notFoundContent), ex);
            }

            var content = await contentTask;
            var sourceData = await sourceDataTask;

            // Use the provider-specific adapter to transform the raw source data into the final ApplicationFormResponse.
            var response = await GetRequiredAdapter(provider).GetFormAsync(sourceData, content, formRenderOptions, ct);
            await formDiskCacheService.SetAsync(jobId, normalizedLanguageCode, response, ct);

            return response;
        }

        private static ApplicationJobNotFoundDto BuildJobNotFoundContent(ApplicationFormContentDto content)
        {
            return new ApplicationJobNotFoundDto
            {
                Heading = content.JobNotFoundHeading,
                MessageHtml = content.JobNotFoundMessageHtml
            };
        }

        /// <summary>
        /// Asynchronously resolves a lookup request for a specific application form field.
        /// This delegates the lookup operation to the configured application provider adapter.
        /// </summary>
        /// <param name="sourceKey">The key identifying the lookup source or field.</param>
        /// <param name="request">The <see cref="ApplicationLookupRequest"/> containing lookup criteria.</param>
        /// <param name="languageCode">The preferred language code for the lookup results.</param>
        /// <param name="ct">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation, yielding an <see cref="ApplicationLookupResponse"/>.</returns>
        /// <exception cref="InvalidOperationException">Thrown if application forms are disabled or no provider is configured.</exception>
        /// <exception cref="NotSupportedException">Thrown if no adapter is registered for the configured provider.</exception>
        public Task<ApplicationLookupResponse> ResolveLookupAsync(string sourceKey, ApplicationLookupRequest request, string? languageCode, CancellationToken ct) =>
            // Get the required provider and its corresponding adapter, then delegate the lookup request.
            GetRequiredAdapter(GetRequiredProvider()).ResolveLookupAsync(sourceKey, request, LanguageHelper.NormalizeLanguageCode(languageCode), ct);

        /// <summary>
        /// Asynchronously validates an application form field or section.
        /// This delegates the validation operation to the configured application provider adapter.
        /// </summary>
        /// <param name="validatorKey">The key identifying the specific validator to use.</param>
        /// <param name="request">The <see cref="ApplicationValidationRequest"/> containing data to validate.</param>
        /// <param name="languageCode">The preferred language code for validation messages.</param>
        /// <param name="ct">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation, yielding an <see cref="ApplicationValidationResponse"/>.</returns>
        /// <exception cref="InvalidOperationException">Thrown if application forms are disabled or no provider is configured.</exception>
        /// <exception cref="NotSupportedException">Thrown if no adapter is registered for the configured provider.</exception>
        public Task<ApplicationValidationResponse> ValidateAsync(string validatorKey, ApplicationValidationRequest request, string? languageCode, CancellationToken ct) =>
            // Get the required provider and its corresponding adapter, then delegate the validation request.
            GetRequiredAdapter(GetRequiredProvider()).ValidateAsync(validatorKey, request, LanguageHelper.NormalizeLanguageCode(languageCode), ct);

        /// <summary>
        /// Asynchronously retrieves the status of an application.
        /// This delegates the status retrieval operation to the configured application provider adapter.
        /// </summary>
        /// <param name="candidateId">The unique identifier of the candidate.</param>
        /// <param name="jobId">The unique identifier of the job the application is for.</param>
        /// <param name="languageCode">The preferred language code for status messages.</param>
        /// <param name="ct">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation, yielding an <see cref="ApplicationStatusResponse"/>.</returns>
        /// <exception cref="InvalidOperationException">Thrown if application forms are disabled or no provider is configured.</exception>
        /// <exception cref="NotSupportedException">Thrown if no adapter is registered for the configured provider.</exception>
        public Task<ApplicationStatusResponse> GetStatusAsync(string candidateId, string jobId, string? languageCode, CancellationToken ct) =>
            // Get the required provider and its corresponding adapter, then delegate the status request.
            GetRequiredAdapter(GetRequiredProvider()).GetStatusAsync(candidateId, jobId, LanguageHelper.NormalizeLanguageCode(languageCode), ct);

        /// <summary>
        /// Asynchronously submits an application.
        /// This delegates the submission operation to the configured application provider adapter.
        /// </summary>
        /// <param name="request">The <see cref="ApplicationSubmitRequest"/> containing the application data to submit.</param>
        /// <param name="languageCode">The preferred language code for submission responses or errors.</param>
        /// <param name="ct">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation, yielding an <see cref="ApplicationSubmitResponse"/>.</returns>
        /// <exception cref="InvalidOperationException">Thrown if application forms are disabled or no provider is configured.</exception>
        /// <exception cref="NotSupportedException">Thrown if no adapter is registered for the configured provider.</exception>
        public Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct) =>
            // Get the required provider and its corresponding adapter, then delegate the submission request.
            GetRequiredAdapter(GetRequiredProvider()).SubmitAsync(request, LanguageHelper.NormalizeLanguageCode(languageCode), ct);

        /// <summary>
        /// Asynchronously generates the raw provider-specific payload that would be submitted for the supplied application.
        /// </summary>
        /// <param name="request">The <see cref="ApplicationSubmitRequest"/> containing the application data to transform.</param>
        /// <param name="languageCode">The preferred language code for provider-specific payload generation.</param>
        /// <param name="ct">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation, yielding an <see cref="ApplicationRawSubmitPayloadResponse"/>.</returns>
        public Task<ApplicationRawSubmitPayloadResponse> GenerateRawPayloadAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct) =>
            GetRequiredAdapter(GetRequiredProvider()).GenerateRawPayloadAsync(request, LanguageHelper.NormalizeLanguageCode(languageCode), ct);

        /// <summary>
        /// Determines the currently configured application form provider, ensuring it's enabled and valid.
        /// </summary>
        /// <returns>The <see cref="ApplicationFormProvider"/> enum value representing the active provider.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown if application forms are disabled via feature flags or if no valid provider has been configured.
        /// </exception>
        private ApplicationFormProvider GetRequiredProvider()
        {
            // Check if the application forms feature is enabled in the configuration.
            if (!featureConfig.ApplicationForms)
            {
                throw new InvalidOperationException("Application forms are disabled.");
            }

            // Retrieve the configured provider from the feature configuration.
            var provider = featureConfig.ApplicationFormProvider;

            // Ensure a specific provider has been configured and it's not the 'None' default.
            if (provider == ApplicationFormProvider.None)
            {
                throw new InvalidOperationException("No application form provider has been configured.");
            }

            return provider;
        }

        /// <summary>
        /// Retrieves the <see cref="IApplicationProviderAdapter"/> instance for the specified provider.
        /// </summary>
        /// <param name="provider">The <see cref="ApplicationFormProvider"/> for which to get the adapter.</param>
        /// <returns>The <see cref="IApplicationProviderAdapter"/> instance.</returns>
        /// <exception cref="NotSupportedException">Thrown if no adapter has been registered for the given provider.</exception>
        private IApplicationProviderAdapter GetRequiredAdapter(ApplicationFormProvider provider)
        {
            // Attempt to retrieve the adapter from the cached dictionary.
            if (!adapters.TryGetValue(provider, out var adapter))
            {
                // If no adapter is found, it indicates a misconfiguration or missing registration.
                throw new NotSupportedException($"No generic application adapter has been registered for provider '{provider}'.");
            }

            return adapter;
        }

        /// <summary>
        /// Retrieves the <see cref="IApplicationFormSource"/> instance for the specified provider.
        /// </summary>
        /// <param name="provider">The <see cref="ApplicationFormProvider"/> for which to get the source.</param>
        /// <returns>The <see cref="IApplicationFormSource"/> instance.</returns>
        /// <exception cref="NotSupportedException">Thrown if no source has been registered for the given provider.</exception>
        private IApplicationFormSource GetRequiredSource(ApplicationFormProvider provider)
        {
            // Attempt to retrieve the source from the cached dictionary.
            if (!sources.TryGetValue(provider, out var source))
            {
                // If no source is found, it indicates a misconfiguration or missing registration.
                throw new NotSupportedException($"No application form source has been registered for provider '{provider}'.");
            }

            return source;
        }
    }
}
