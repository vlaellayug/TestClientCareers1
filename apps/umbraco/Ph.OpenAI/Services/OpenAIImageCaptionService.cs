using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using Ph.OpenAI.Extensions;
using Ph.OpenAI.Models;

namespace Ph.OpenAI.Services
{
    /// <summary>
    /// Uses OpenAI to generate short image captions suitable for alt text.
    /// </summary>
    public sealed class OpenAIImageCaptionService : IOpenAIImageCaptionService
    {
        private const string DefaultSystemPrompt = "You write concise, factual HTML alt text for CMS images. Return a single short sentence or phrase only. Do not mention accessibility, do not use markdown or quotes, do not invent details, and do not transcribe incidental text unless it is the main subject.";
        private const string DefaultUserPrompt = "Generate concise alt text for this image.";
        private readonly OpenAIChatClientFactory chatClientFactory;
        private readonly ITokenLogService tokenLogService;
        private readonly ILogger<OpenAIImageCaptionService> logger;

        public OpenAIImageCaptionService(OpenAIChatClientFactory chatClientFactory, ITokenLogService tokenLogService, ILogger<OpenAIImageCaptionService> logger)
        {
            this.chatClientFactory = chatClientFactory;
            this.tokenLogService = tokenLogService;
            this.logger = logger;
        }

        /// <inheritdoc />
        public async Task<ImageCaptionResponse> GenerateCaptionAsync(ImageCaptionRequest request, int userId = -1, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            ImageCaptionResponse response = new();

            try
            {
                var client = chatClientFactory.GetChatClient(request.Model);

                var messages = new ChatMessage[]
                {
                    new SystemChatMessage(DefaultSystemPrompt),
                    new UserChatMessage(
                    [
                        ChatMessageContentPart.CreateTextPart(string.IsNullOrWhiteSpace(request.Prompt) ? DefaultUserPrompt : request.Prompt),
                        ChatMessageContentPart.CreateImagePart(request.ImageUrl, ParseDetailLevel(request.DetailLevel))
                    ])
                };

                var options = new ChatCompletionOptions
                {
                    MaxOutputTokenCount = request.MaxOutputTokens,
                    Temperature = request.Temperature
                };

                var completion = await client.CompleteChatAsync(messages, options, cancellationToken);

                if (completion.Value != null)
                {
                    await tokenLogService.LogCompletionAsync(completion.Value.ToTokenLogEntry(userId));

                    string caption = string.Join(" ", completion.Value.Content.Select(x => x.Text).Where(x => !string.IsNullOrWhiteSpace(x)));
                    caption = ImageCaptionSanitizer.Sanitize(caption);

                    if (!string.IsNullOrWhiteSpace(caption))
                    {
                        response.Caption = caption;
                        response.Success = true;
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "OpenAI image caption generation failed for image {ImageUrl}: {Message}", request.ImageUrl, ex.Message);
            }

            return response;
        }

        private static ChatImageDetailLevel ParseDetailLevel(string? detailLevel)
        {
            return detailLevel?.Trim().ToLowerInvariant() switch
            {
                "high" => ChatImageDetailLevel.High,
                "auto" => ChatImageDetailLevel.Auto,
                _ => ChatImageDetailLevel.Low
            };
        }
    }
}
