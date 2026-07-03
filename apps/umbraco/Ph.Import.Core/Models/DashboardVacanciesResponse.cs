namespace Ph.Import.Core.Models
{
    public sealed class DashboardVacanciesResponse
    {
        public long TotalCount { get; set; }

        public IEnumerable<DashboardVacancy> Vacancies { get; set; } = Enumerable.Empty<DashboardVacancy>();
    }
}
