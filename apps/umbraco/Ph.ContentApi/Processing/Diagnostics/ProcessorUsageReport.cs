namespace Ph.ContentApi.Processing.Diagnostics
{
    /// <summary>
    /// Represents a registered processor in the pipeline.
    /// </summary>
    public class ProcessorRegistryEntry
    {
        public int Priority { get; set; }
        public string Processor { get; set; } = string.Empty;
        public string Handles { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents usage statistics for a property-processor combination.
    /// </summary>
    public class ProcessorUsageEntry
    {
        public string PropertyName { get; set; } = string.Empty;
        public string PropertyType { get; set; } = string.Empty;
        public string Processor { get; set; } = string.Empty;
        public int HitCount { get; set; }
        public DateTime LastSeen { get; set; }
    }

    /// <summary>
    /// Summary statistics for processor usage.
    /// </summary>
    public class ProcessorUsageSummary
    {
        public int TotalProcessed { get; set; }
        public int UniqueProperties { get; set; }
    }

    /// <summary>
    /// Complete report combining registry and runtime statistics.
    /// </summary>
    public class ProcessorUsageReport
    {
        public string Environment { get; set; } = string.Empty;
        public DateTime GeneratedAt { get; set; }
        public List<ProcessorRegistryEntry> RegisteredProcessors { get; set; } = new();
        public List<ProcessorUsageEntry> PropertyUsage { get; set; } = new();
        public ProcessorUsageSummary Summary { get; set; } = new();
    }
}
