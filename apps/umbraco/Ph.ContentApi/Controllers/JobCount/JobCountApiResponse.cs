namespace Ph.ContentApi.Controllers.JobCount
{
    public class JobCountApiResponse
    {
        public IEnumerable<JobCountItem> Items { get; set; } = [];
    }

    public class JobCountItem
    {
        public Guid Id { get; set; }
        public string? Name { get; set; }
        public int Count { get; set; }
    }
}
