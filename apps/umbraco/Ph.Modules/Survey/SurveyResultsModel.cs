using Ph.ContentApi.Contracts.Attributes;

namespace Ph.Modules.Survey
{
    [SwaggerSchema]
    public class SurveyResultsModel
    {
        public SurveyResult? Excellent { get; set; }
        public SurveyResult? Good { get; set; }
        public SurveyResult? Fair { get; set; }
        public SurveyResult? Poor { get; set; }
    }
}
