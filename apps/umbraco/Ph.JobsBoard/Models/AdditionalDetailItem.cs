using Ph.JobsBoard.Api.Models;

namespace Ph.JobsBoard.Models
{
    /// <summary>
    /// Represents a labelled detail field rendered in the job's "Additional Details" section.
    /// </summary>
    public sealed class AdditionalDetailItem
    {
        /// <summary>
        /// Display label for the field (e.g. "Category", "Salary"), already localised for the request culture.
        /// </summary>
        public string FieldName { get; set; } = string.Empty;

        /// <summary>
        /// Discriminator telling the frontend how to render <see cref="Value"/>.
        /// Reuses the shared <see cref="FieldDisplayFormat"/> used by the job display metadata.
        /// </summary>
        public FieldDisplayFormat FieldType { get; set; } = FieldDisplayFormat.String;

        /// <summary>
        /// The value payload; shape depends on <see cref="FieldType"/>
        /// </summary>
        public object? Value { get; set; }
    }
}
