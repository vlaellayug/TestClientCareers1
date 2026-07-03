using Ph.OpenAI.Models;

namespace Ph.OpenAI.Services
{
    /// <summary>
    /// Generates short captions suitable for alt text.
    /// </summary>
    public interface IOpenAIImageCaptionService
    {
        /// <summary>
        /// Generates a caption for the supplied image.
        /// </summary>
        /// <param name="request">The caption request.</param>
        /// <param name="userId">The Umbraco user ID if applicable.</param>
        /// <param name="cancellationToken">A cancellation token.</param>
        /// <returns>The caption response.</returns>
        Task<ImageCaptionResponse> GenerateCaptionAsync(ImageCaptionRequest request, int userId = -1, CancellationToken cancellationToken = default);
    }
}
