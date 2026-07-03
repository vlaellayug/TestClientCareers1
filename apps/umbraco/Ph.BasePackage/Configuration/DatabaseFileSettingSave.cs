namespace Ph.BasePackage.Configuration
{
    public sealed class DatabaseFileSettingSave
    {
        public string Id { get; set; } = string.Empty;

        public char Env { get; set; } = 'A';

        public string? Environment { get; set; }

        public int UserId { get; set; } = -1;

        public bool Deletable { get; set; } = true;

        public string FileName { get; set; } = string.Empty;

        public string? ContentType { get; set; }

        public byte[] Content { get; set; } = [];
    }
}
