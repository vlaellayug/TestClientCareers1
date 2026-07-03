namespace Ph.Gts.Import.Models
{
    public class TenantResponse
    {
        public IEnumerable<TenantInfo> Tenants { get; set; } = [];

        public bool HasDefaultTenant { get; set; }
    }
}
