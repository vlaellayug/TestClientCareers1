namespace Ph.Cognition.Translation.Models
{
    public sealed class TranslationResponse
    {
        public bool IsSuccess { get; set; }

        public string Message { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;

        public string? From { get; set; }

        public string To { get; set; } = string.Empty;
    }
}
