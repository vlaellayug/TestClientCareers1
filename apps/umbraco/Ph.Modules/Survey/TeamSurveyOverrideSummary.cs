using Ph.Modules.Teams;

namespace Ph.Modules.Survey
{
    public class TeamSurveyOverrideSummary
    {
        private readonly TeamSurveyOverride teamSurveyOverride;

        public TeamSurveyOverrideSummary(TeamSurveyOverride teamSurveyOverride)
        {
            this.teamSurveyOverride = teamSurveyOverride;
        }

        public Guid Id => this.teamSurveyOverride.Key;
        public string Name => this.teamSurveyOverride.Name;

        public IEnumerable<TeamSummary> Teams => this.teamSurveyOverride.Teams;

        public SurveySection[] Sections => this.teamSurveyOverride.Sections;
    }
}
