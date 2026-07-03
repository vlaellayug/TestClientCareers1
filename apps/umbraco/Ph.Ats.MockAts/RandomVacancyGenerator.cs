using System.Text;
using Ph.Ats.MockAts.Models;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;

namespace Ph.Ats.MockAts
{
    /// <summary>
    /// Used to generate random vacancy objects
    /// </summary>
    public static class RandomVacancyGenerator
    {
        /// <summary>
        /// Generates a single random vacancy
        /// </summary>
        /// <returns>A dummy vacancy</returns>
        public static FakeVacancy GetRandomVacancy(Random rnd, JobTitle? jobTitle = null, bool noPrefix = false, string companyName = "We")
        {
            var teams = RandomData.Teams.RandomElement(rnd)?.AsEnumerableOfOne() ?? [];

            if (rnd.Next(0, 8) == 1)
            {
                teams = teams.Concat(RandomData.Teams.RandomElement(rnd)?.AsEnumerableOfOne() ?? []).Distinct();
            }

            var firstTeam = teams.FirstOrDefault() ?? RandomData.Teams.First();

            jobTitle ??= firstTeam.Titles.RandomElement(rnd) ?? new JobTitle("No Name", []);

            string title = jobTitle.Name;
            string type = RandomData.JobTypes.RandomElement(rnd) ?? string.Empty;

            var country = RandomData.Countries.RandomElement(rnd) ?? new Country();

            var locCount = rnd.Next(1, 3);
            var locations = new List<FakeLocation>(locCount);

            for (int i = 0; i < locCount; i++)
            {
                var region = country.Regions.RandomElement(rnd) ?? new Region();
                var city = region.Cities.RandomElement(rnd) ?? new City();

                if (!locations.Select(x => x.City).Contains(city.Name))
                {
                    locations.Add(new FakeLocation()
                    {
                        City = city.Name,
                        Region = region.Name,
                        Country = country.Name,
                        Point = city.Lat.HasValue && city.Lng.HasValue ? new LatLng(city.Lat.Value, city.Lng.Value) : null
                    });
                }
            }

            string id = GetId(rnd);

            var createDate = RandomData.BaseDate.AddHours(rnd.Next(-4320, 0));

            var teamList = teams.ToList();

            var vacancy = new FakeVacancy()
            {
                Id = id,
                CreateDate = createDate,
                Title = title,
                Teams = teamList.Select(t => new FakeTeam { Name = t!.Name, SubTeam = t.GetRandomSubTeam(rnd) }).ToArray(),
                Locations = locations.ToArray(),
                Type = type,
                DueDate = RandomData.BaseDate.AddHours(rnd.Next(168, 4320)),
                UpdateDate = createDate.AddHours(rnd.Next(1, 72)),
                Description = RandomData.GenerateJobDescription(firstTeam, jobTitle, locations, rnd, companyName),
                Description_Es = rnd.Next(0, 3) == 1 ? RandomData.GenerateJobDescription(firstTeam, jobTitle, locations, rnd, companyName) : null,
                AdditionalDescription = rnd.Next(0, 10) == 1 ? RandomData.GenerateJobDescription(firstTeam, jobTitle, locations, rnd, companyName) : null,
                ApplicationUrl = $"https://www.example.com/application/?id={id}"
            };

            if (rnd.Next(0, 3) == 1)
            {
                string currency = "";

                if (locations.Any(x => x.Country == "United States"))
                {
                    currency = "USD";
                }
                else if (locations.Any(x => x.Country == "United Kingdom"))
                {
                    currency = "GBP";
                }
                else if (locations.Any(x => x.Country == "Canada"))
                {
                    currency = "CAD";
                }

                var min = Math.Ceiling(rnd.NextDouble(18000, 80000));
                var max = Math.Ceiling(rnd.NextDouble(min, min + rnd.Next(20000)));

                if (rnd.Next(0, 2) == 1)
                {
                    vacancy.Salary = new Salary()
                    {
                        Currency = currency,
                        MaxValue = max,
                        MinValue = min,
                        Period = "yearly"
                    };
                }
                else
                {
                    vacancy.Salary = new Salary()
                    {
                        Currency = currency,
                        MinValue = min,
                        Period = "yearly"
                    };
                }
            }

            if (noPrefix != true)
            {
                if (rnd.Next(0, 3) == 1)
                {
                    vacancy.Title = RandomData.JobLevelPrefixes.RandomElement(rnd) + " " + title;
                }

                if (rnd.Next(0, 20) == 1)
                {
                    var wpSuffix = RandomData.WorkPatternSuffixes.RandomElement(rnd);
                    if (wpSuffix != default)
                    {
                        vacancy.Title += wpSuffix.Suffix;
                        vacancy.WorkPattern = wpSuffix.WorkPattern;
                    }
                }
                else if (rnd.Next(0, 20) == 1)
                {
                    vacancy.Title += RandomData.JobSuffixes.RandomElement(rnd);
                }
            }

            vacancy.WorkPattern ??= RandomData.WorkPattern.RandomElement(rnd);

            vacancy.Division = RandomData.Divisions.RandomElement(rnd);

            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateRandom(rnd);

            return vacancy;
        }

        private static string GetId(Random rnd)
        {
            return BasePackage.Helpers.AzureDocumentHelper.EnsureValidAzureKey(Convert.ToBase64String(Encoding.UTF8.GetBytes(rnd.Next(100000, int.MaxValue).ToString())).Replace("=", "") + (char)rnd.Next(65, 90));
        }

        /// <summary>
        /// Generates a list of random vacancies up to a given number
        /// </summary>
        /// <param name="num">The number of vacancies to create</param>
        /// <param name="seed">The random seed</param>
        /// <returns>A list of vacancies</returns>
        public static IEnumerable<FakeVacancy> GetRandomVacancies(int num, Random seed, string companyName = "We")
        {
            if (num < 1)
            {
                num = 1;
            }

            for (int i = 0; i < num; i++)
            {
                yield return GetRandomVacancy(seed, companyName: companyName);
            }
        }
    }
}
