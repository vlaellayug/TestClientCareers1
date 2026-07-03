namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Represents a missing application job with CMS-authored content for the not-found state.
    /// </summary>
    public sealed class ApplicationJobNotFoundException : Exception
    {
        public ApplicationJobNotFoundException(string message, ApplicationJobNotFoundDto? content, Exception? innerException = null)
            : base(message, innerException)
        {
            Content = content;
        }

        public ApplicationJobNotFoundDto? Content { get; }
    }
}
