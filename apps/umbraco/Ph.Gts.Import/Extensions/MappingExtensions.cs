using Ph.Gts.Api.Extensions;
using Ph.Import.Core.Models;

namespace Ph.Gts.Import.Extensions
{
    public static class MappingExtensions
    {
        /// <summary>
        /// Maps a GTS job to a dashboard vacancy model
        /// </summary>
        /// <param name="j">The GTS Job</param>
        /// <returns>A vacancy to be displayed in the dashboard</returns>
        public static DashboardVacancy ToDashboardVacancy(this Google.Cloud.Talent.V4.Job j)
        {
            return new DashboardVacancy()
            {
                Id = j.Name,
                AtsId = j.OriginalId(),
                Reference = j.OriginalId(),
                DisplayDate = j.ToDisplayDate(),
                Team = j.Department,
                Title = j.Title,
                UpdateDate = j.PostingUpdateTime?.ToDateTime(),
                Url = j.Url().Url,
                Location = j.Addresses != null ? string.Join(" / ", j.Addresses) : string.Empty
            };
        }

        /// <summary>
        /// Maps a collection of GTS jobs to dashboard vacancies for use in the dashboard
        /// </summary>
        /// <param name="jobs">The GTS jobs</param>
        /// <returns>The mapped dashboard vacancies</returns>
        public static IEnumerable<DashboardVacancy> ToDashboardVacancies(this IEnumerable<Google.Cloud.Talent.V4.Job> jobs)
        {
            return jobs?.Select(j => j.ToDashboardVacancy()) ?? [];
        }

        private static DateTime? ToDisplayDate(this Google.Cloud.Talent.V4.Job j)
        {
            if (j.PostingPublishTime != null)
            {
                return j.PostingPublishTime.ToDateTime();
            }
            else if (j.PostingCreateTime != null)
            {
                return j.PostingCreateTime.ToDateTime();
            }

            return null;
        }
    }
}
