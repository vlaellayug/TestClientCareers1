using Ph.BasePackage.Extensions;

namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Represents an adviser response that is split into scored parts
    /// </summary>
    public sealed class AdviserScoreResponse
    {
        public AdviserScoreResponse()
        {
        }

        public AdviserScoreResponse(string feedback)
        {
            this.Feedback = feedback;
        }

        public string Score { get; set; } = string.Empty;

        public string Feedback { get; set; } = string.Empty;

        public string Advice { get; set; } = string.Empty;

        public static AdviserScoreResponse ParseResponse(string? text)
        {
            var response = new AdviserScoreResponse();

            if (text == null)
            {
                response.Score = "N/A";
                response.Feedback = "Sorry, I'm not able to complete your request at the moment...";
                return response;
            };

            var items = text.SplitOnNewLines().ToArray();

            int cnt = 0;

            foreach (var item in items)
            {
                var result = item[(item.IndexOf(':') + 2)..];

                switch (cnt++)
                {
                    case 0: response.Score = result; break;
                    case 1: response.Feedback = result; break;
                    case 2: response.Advice = result; break;
                }
            }

            return response;
        }
    }
}
