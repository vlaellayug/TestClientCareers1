namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Represents the generic rendering options needed to build the application form contract.
    /// </summary>
    public sealed record ApplicationFormRenderOptions
    {
        /// <summary>
        /// Gets the schema version exposed to the front end.
        /// </summary>
        public string SchemaVersion { get; init; } = "1.0.0";

        /// <summary>
        /// Gets the form type exposed to the front end.
        /// </summary>
        public string FormType { get; init; } = "jobApplication";
    }
}
