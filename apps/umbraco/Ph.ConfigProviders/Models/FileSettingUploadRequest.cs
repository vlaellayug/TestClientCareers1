namespace Ph.ConfigProviders.Models
{
    public sealed class FileSettingUploadRequest
    {
        public string Id { get; set; } = string.Empty;

        public string? Environment { get; set; }

        public char Env { get; set; } = 'A';

        public int UserId { get; set; } = -1;

        public bool Deletable { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string? ContentType { get; set; }

        public string ContentBase64 { get; set; } = string.Empty;
    }
}
