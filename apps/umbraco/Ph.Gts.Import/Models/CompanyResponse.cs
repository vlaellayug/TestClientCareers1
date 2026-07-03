namespace Ph.Gts.Import.Models
{
    public class CompanyResponse
    {
        public IEnumerable<CompanyInfo> Companies { get; set; } = Enumerable.Empty<CompanyInfo>();

        public bool HasDefaultCompany { get; set; }
    }
}
