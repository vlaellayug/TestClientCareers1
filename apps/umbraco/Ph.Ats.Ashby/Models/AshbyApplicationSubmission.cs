namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// The complete output of the Ashby submission mapper: one application form payload plus
    /// zero-or-more survey payloads (different endpoint, different shape).
    /// </summary>
    public sealed record AshbyApplicationSubmission(
        AshbyApplicationFormPayload ApplicationForm,
        IReadOnlyList<AshbySurveyPayload> Surveys);

    /// <summary>
    /// The application form payload sent to <c>applicationForm.submit</c> as multipart/form-data.
    /// </summary>
    public sealed record AshbyApplicationFormPayload(
        string JobPostingId,
        string ApplicationFormJson,
        IReadOnlyList<AshbyFileUploadPart> FileParts);

    /// <summary>
    /// One file part within a multipart application-form submission.
    /// </summary>
    public sealed record AshbyFileUploadPart(
        string PartName,
        string FileName,
        string ContentType,
        byte[] Bytes);

    /// <summary>
    /// One survey payload sent to <c>surveySubmission.create</c> after the application has been submitted.
    /// </summary>
    public sealed record AshbySurveyPayload(
        string SurveyFormDefinitionId,
        string SubmittedValuesJson);
}
