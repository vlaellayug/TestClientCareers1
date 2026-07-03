namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents a reference to a Workday field.
    /// </summary>
    public sealed class WorkdayReference
    {
        /// <summary>
        /// The field referenced by this WorkdayReference.
        /// </summary>
        public required WorkdayField Reference { get; set; }

        public required string Name { get; set; }

        public required string DataId { get; set; }

        public required string DataType { get; set; }

        public string? DataDescriptor { get; set; }

        public override string ToString() => $"{Name} ({DataId}) - {DataType} {DataDescriptor}";
    }
}
