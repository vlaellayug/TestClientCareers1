namespace Ph.BasePackage.Configuration
{
    public sealed class DatabaseFileSetting
    {
        public required string Id { get; set; }

        public char Env { get; set; }

        public required string FileName { get; set; }

        public string? ContentType { get; set; }

        public long ContentLength { get; set; }

        public required string Sha256Hash { get; set; }

        public required byte[] Content { get; set; }
    }
}
