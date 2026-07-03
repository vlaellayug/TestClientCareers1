namespace Ph.ConfigProviders.Models
{
    /// <summary>
    /// Model for a setting when used in a listing
    /// </summary>
    public sealed class DatabaseSettingList
    {
        public DatabaseSettingList(string id, string env, DateTime updated, bool deletable = true, string valueType = "Text", string? fileName = null, string? contentType = null, long? contentLength = null, string? sha256Hash = null)
        {
            this.Id = id;
            this.Env = env;
            this.Updated = updated;
            this.Deletable = deletable;
            this.ValueType = valueType;
            this.FileName = fileName;
            this.ContentType = contentType;
            this.ContentLength = contentLength;
            this.Sha256Hash = sha256Hash;
        }

        public string Id { get; set; } = string.Empty;

        public string Env { get; set; } = string.Empty;

        public DateTime Updated { get; set; }

        public bool Deletable { get; set; } = true;

        public string ValueType { get; set; } = "Text";

        public string? FileName { get; set; }

        public string? ContentType { get; set; }

        public long? ContentLength { get; set; }

        public string? Sha256Hash { get; set; }
    }
}
