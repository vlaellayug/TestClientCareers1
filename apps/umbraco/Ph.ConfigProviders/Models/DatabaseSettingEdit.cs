namespace Ph.ConfigProviders.Models
{
    /// <summary>
    /// Model for a setting when being edited
    /// </summary>
    public sealed class DatabaseSettingEdit
    {
        public DatabaseSettingEdit()
        {
        }

        public string Id { get; set; } = string.Empty;

        public string? Value { get; set; }

        public char Env { get; set; } = 'A';

        public bool Deletable { get; set; } = true;

        public string? Environment { get; set; }

        public int UserId { get; set; } = -1;

        public string UserLogin { get; set; } = string.Empty;

        public string UserName { get; set; } = string.Empty;

        public DateTime Updated { get; set; }

        public string ValueType { get; set; } = "Text";

        public string? FileName { get; set; }

        public string? ContentType { get; set; }

        public long? ContentLength { get; set; }

        public string? Sha256Hash { get; set; }
    }
}
