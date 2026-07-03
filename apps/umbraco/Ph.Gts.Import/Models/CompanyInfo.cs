namespace Ph.Gts.Import.Models
{
    public class CompanyInfo
    {
        public string ExternalId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string CompanyId { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public bool IsDefault { get; set; }
    }
}
