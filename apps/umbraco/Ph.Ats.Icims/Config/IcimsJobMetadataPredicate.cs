namespace Ph.Ats.Icims.Config
{
    /// <summary>
    /// A single predicate evaluated against the resolved job's <c>JobAttributes</c>
    /// dictionary (populated by <c>IcimsDirectApplicationFormSource</c>).
    /// </summary>
    public sealed class IcimsJobMetadataPredicate
    {
        /// <summary>
        /// Attribute key to read from the resolved job. Examples:
        /// <c>primaryCountryCode</c>, <c>employeeClassId</c>, <c>positionTypeId</c>,
        /// <c>hireTypeId</c>.
        /// </summary>
        public required string Attribute { get; set; }

        /// <summary>
        /// Comparison operator. <c>equals</c>, <c>notEquals</c>, <c>in</c>, <c>notIn</c>,
        /// <c>hasValue</c>.
        /// </summary>
        public string Operator { get; set; } = "equals";

        /// <summary>
        /// Single comparison value for <c>equals</c> / <c>notEquals</c>.
        /// </summary>
        public string? Value { get; set; }

        /// <summary>
        /// Multi-value set for <c>in</c> / <c>notIn</c>.
        /// </summary>
        public List<string>? Values { get; set; }
    }
}
