using Ph.BasePackage.Extensions;

namespace Ph.Ats.MockAts.Models
{
    public class Country
    {
        public string Name { get; set; } = String.Empty;

        public IEnumerable<Region> Regions { get; set; } = [];
    }

    public class Region
    {
        public string Name { get; set; } = String.Empty;

        public IEnumerable<City> Cities { get; set; } = [];
    }

    public class City
    {
        public string Name { get; set; } = String.Empty;

        public double? Lat { get; set; }

        public double? Lng { get; set; }
    }

    public class Team
    {
        public Team(string name)
        {
            this.Name = name;
        }

        public string Name { get; set; }

        public IEnumerable<JobTitle> Titles { get; set; } = [];

        public IEnumerable<string> Keywords { get; set; } = [];

        public IEnumerable<string> SubTeams { get; set; } = [];

        public string GetRandomSubTeam(Random rnd) => SubTeams.Any() && rnd.Next(0, 3) != 0 ? SubTeams.RandomElement(rnd) ?? string.Empty : string.Empty;
    }

    public class JobTitle
    {
        public JobTitle(string name, IEnumerable<string>? keywords = null)
        {
            this.Name = name;
            this.Keywords = keywords ?? [];
        }

        public string Name { get; set; }

        public IEnumerable<string> Keywords { get; set; } = [];
    }
}
