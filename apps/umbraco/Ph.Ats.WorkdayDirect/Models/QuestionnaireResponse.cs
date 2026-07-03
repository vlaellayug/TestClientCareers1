using System.Text.Json.Serialization;

namespace Ph.Ats.WorkdayDirect.Models
{
    public sealed class AnswerAttachment
    {
        [JsonPropertyName("ID")]
        public string? ID { get; set; }

        [JsonPropertyName("Filename")]
        public required string Filename { get; set; }

        [JsonPropertyName("File_Content")]
        public required string FileContent { get; set; }

        [JsonPropertyName("Mime_Type_Reference")]
        public string? MimeTypeReference { get; set; }

        [JsonPropertyName("Comment")]
        public string? Comment { get; set; }
    }

    public sealed class AttachmentAnswerDatum
    {
        [JsonPropertyName("Answer_Attachment")]
        public AnswerAttachment? AnswerAttachment { get; set; }
    }

    public sealed class MultipleChoiceAnswerDatum
    {
        [JsonPropertyName("Multiple_Choice_Answer_Reference")]
        public required string MultipleChoiceAnswerReference { get; set; }

        [JsonPropertyName("Multiple_Choice_Answer_Text")]
        public string? MultipleChoiceAnswerText { get; set; }

        public override string ToString() => $"{MultipleChoiceAnswerReference}: {MultipleChoiceAnswerText}";
    }

    public sealed class QuestionnaireAnswerDatum
    {
        [JsonPropertyName("Question_Order")]
        public required string QuestionOrder { get; set; }

        [JsonPropertyName("Multiple_Choice_Answer_Data")]
        public List<MultipleChoiceAnswerDatum>? MultipleChoiceAnswerData { get; set; }

        [JsonPropertyName("Answer_Date")]
        public string? AnswerDate { get; set; }

        [JsonPropertyName("Answer_Numeric")]
        public int? AnswerNumeric { get; set; }

        [JsonPropertyName("Answer_Text")]
        public string? AnswerText { get; set; }

        [JsonPropertyName("Attachment_Answer_Data")]
        public List<AttachmentAnswerDatum>? AttachmentAnswerData { get; set; }

        public override string ToString() => $"({QuestionOrder}) {AnswerText} {AnswerNumeric} {AnswerDate} {String.Join(", ", MultipleChoiceAnswerData ?? [])}";
    }

    public sealed class CandidateQuestionnaireResponse
    {
        [JsonPropertyName("QuestionnaireId")]
        public required string QuestionnaireId { get; set; }

        [JsonPropertyName("Questionnaire_Answer_Data")]
        public List<QuestionnaireAnswerDatum> QuestionnaireAnswerData { get; set; } = [];

        public override string ToString() => QuestionnaireId;
    }
}
