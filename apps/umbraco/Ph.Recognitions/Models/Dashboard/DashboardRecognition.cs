using System.Text.Json.Serialization;

namespace Ph.Recognitions.Models.Dashboard
{
    public class DashboardRecognition : Recognition
    {
        public string CreatedDateFormatted => CreatedDate.ToString();

        [JsonPropertyName("approvedAt")]
        public string ApprovedAt => ApprovedDateUtc.HasValue ? ApprovedDateUtc.Value.ToString() + " UTC" : "N/A";

        [JsonPropertyName("updatedAt")]
        public string UpdatedAt => UpdatedDateUtc.HasValue ? UpdatedDateUtc.Value.ToString() + " UTC" : "N/A";

        [JsonPropertyName("approve")]
        public bool Approve => ApprovedDateUtc.HasValue;

        [JsonPropertyName("emailSentAt")]
        public string EmailSentAt => EmailSentDate.HasValue ? EmailSentDate.Value.ToString() + " UTC" : "N/A";

        [JsonPropertyName("emailSent")]
        public bool EmailSent => EmailSentDate.HasValue;
    }
}
