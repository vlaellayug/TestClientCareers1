namespace Ph.Ats.Icims.Config
{
    /// <summary>
    /// A single selectable option for an iCIMS listnode-backed select. Both inline
    /// option lists on individual fields and tenant <c>StaticDataSources</c> use this shape.
    /// </summary>
    public sealed class IcimsExtraOptionDefinition
    {
        /// <summary>
        /// iCIMS option id (e.g. <c>C28335</c> for "Regular"). For non-listnode wraps
        /// this is the plain value sent to iCIMS (e.g. <c>"Yes"</c> / <c>"No"</c>).
        /// </summary>
        public required string Value { get; set; }

        /// <summary>
        /// Candidate-facing display label.
        /// </summary>
        public required string Label { get; set; }
    }
}
