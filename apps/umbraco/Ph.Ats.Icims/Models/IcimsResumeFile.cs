namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// A binary CV/resume file extracted from the Easy Apply submission and ready to PATCH
    /// onto an iCIMS candidate via <c>/people/{id}/fields/resume/binary</c>.
    /// </summary>
    public sealed class IcimsResumeFile
    {
        public required byte[] Bytes { get; init; }

        public required string FileName { get; init; }

        public required string ContentType { get; init; }
    }
}
