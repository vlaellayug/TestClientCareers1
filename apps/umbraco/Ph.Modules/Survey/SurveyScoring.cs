using Ph.ContentApi.Contracts.Attributes;

namespace Ph.Modules.Survey
{
    [SwaggerSchema]
    public sealed class SurveyScoring
    {
        public SurveyScoring(SurveySection[] sections, SurveyResultsModel? results)
        {
            this.MaxScore = sections.SelectMany(s => s.Questions ?? [])
            .Sum(static (SurveyQuestion q) =>
            {
                static int valueSelector(SurveyAnswerOption o) => o.Value;
                return q.Options?.Max(valueSelector) ?? 0;
            });

            this.Thresholds = new SurveyScoringThreshold
            {
                Excellent = results?.Excellent?.ScoreThreshold ?? 0,
                Good = results?.Good?.ScoreThreshold ?? 0,
                Fair = results?.Fair?.ScoreThreshold ?? 0,
            };
        }

        public int MaxScore { get; private set; }

        public SurveyScoringThreshold? Thresholds { get; set; }
    }

    public sealed class SurveyScoringThreshold
    {
        public int Excellent { get; set; }
        public int Good { get; set; }
        public int Fair { get; set; }
    }
}
