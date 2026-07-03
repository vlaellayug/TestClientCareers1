using Ph.Import.Core.Models;
using Ph.Jobs.Contracts;

namespace Ph.Azure.Import.Extensions
{
    public static class MappingExtensions
    {
        /// <summary>
        /// Maps an Azure job to a dashboard vacancy model
        /// </summary>
        /// <param name="j">The Azure Job</param>
        /// <returns>A vacancy to be displayed in the dashboard</returns>
        public static DashboardVacancy ToVacancy(this AzureJobResult j)
        {
            return new DashboardVacancy()
            {
                Id = j.Id,
                AtsId = !string.IsNullOrEmpty(j.OriginalId) ? j.OriginalId : j.Id,
                Title = j.Title,
                DisplayDate = j.DisplayDate,
                Location = string.Join(AzureJobResult.Delimiter, j.Locations.Select(x => x.City ?? x.Identifier)),
                UpdateDate = j.UpdateDate,
                Reference = j.Reference,
                Team = string.Join(AzureJobResult.Delimiter, j.Teams.Select(x => x.Name)),
                Url = j.Urls.FirstOrDefault()?.Url ?? "#"
            };
        }

        /// <summary>
        /// Maps a collection of Azure jobs to dashboard vacancies for use in the dashboard
        /// </summary>
        /// <param name="jobs">The Azure jobs</param>
        /// <returns>The mapped dashboard vacancies</returns>
        public static IEnumerable<DashboardVacancy> ToVacancies(this IEnumerable<AzureJobResult> jobs)
        {
            return jobs?.Select(j => j.ToVacancy()) ?? Enumerable.Empty<DashboardVacancy>();
        }
    }
}
