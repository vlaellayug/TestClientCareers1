namespace Ph.Gts.Import.Models
{
    public class TenantInfo
    {
        public string ExternalId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string TenantId { get; set; } = string.Empty;

        public string ProjectId { get; set; } = string.Empty;

        public bool IsDefault { get; set; }
    }
}
