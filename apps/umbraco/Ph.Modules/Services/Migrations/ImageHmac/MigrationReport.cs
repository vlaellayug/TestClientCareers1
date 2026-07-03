namespace Ph.Modules.Services.Migrations.ImageHmac
{
    /// <summary>
    /// Represents a report when run manually
    /// </summary>
    public sealed class MigrationReport
    {
        public int NodeId { get; set; }
        public string NodeName { get; set; } = string.Empty;
        public bool IsDryRun { get; set; }
        public bool Saved { get; set; }
        public List<ImageChange> Changes { get; set; } = new();
    }

    public sealed class ImageChange
    {
        public string BlockTypeAlias { get; set; } = string.Empty;
        public string PropertyAlias { get; set; } = string.Empty;
        public string OldSrc { get; set; } = string.Empty;
        public string NewSrc { get; set; } = string.Empty;

        public override string ToString()
        {
            return $"Block: {BlockTypeAlias}, Property: {PropertyAlias}, OldSrc: {OldSrc}, NewSrc: {NewSrc}";
        }
    }
}
