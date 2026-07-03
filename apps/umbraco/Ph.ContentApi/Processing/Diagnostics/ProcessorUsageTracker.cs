using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ph.ContentApi.Processing.Diagnostics
{
    /// <summary>
    /// Tracks processor usage statistics for development diagnostics.
    /// Thread-safe singleton that records which processors handle which properties.
    /// In non-Development environments, this class is completely inert with zero overhead.
    /// </summary>
    public class ProcessorUsageTracker
    {
        private readonly bool isEnabled;
        private readonly List<ProcessorRegistryEntry>? registeredProcessors;
        private readonly ConcurrentDictionary<string, ProcessorUsageEntry>? usageStatistics;
        private int totalProcessed;

        public ProcessorUsageTracker(IWebHostEnvironment environment, IEnumerable<IValueProcessor> processors, ILogger<ProcessorUsageTracker> logger)
        {
            this.isEnabled = environment.IsDevelopment();

            // Only allocate tracking structures in Development
            if (!this.isEnabled)
            {
                return;
            }

            this.usageStatistics = new ConcurrentDictionary<string, ProcessorUsageEntry>();
            this.registeredProcessors = BuildRegistry(processors);
        }

        /// <summary>
        /// Gets the list of registered processors in priority order.
        /// </summary>
        public IReadOnlyList<ProcessorRegistryEntry> RegisteredProcessors => this.registeredProcessors ?? [];

        /// <summary>
        /// Indicates whether tracking is enabled (only in Development).
        /// </summary>
        public bool IsEnabled => this.isEnabled;

        /// <summary>
        /// Records a processor usage event. No-op in non-Development environments.
        /// </summary>
        /// <param name="propertyName">Name of the property being processed</param>
        /// <param name="valueType">Type of the value</param>
        /// <param name="processorName">Name of the processor that handled it</param>
        public void RecordUsage(string? propertyName, Type valueType, string processorName)
        {
            if (!this.isEnabled || propertyName == null || this.usageStatistics == null) return;

            var key = $"{propertyName}|{valueType.Name}|{processorName}";
            var typeName = GetFriendlyTypeName(valueType);

            this.usageStatistics.AddOrUpdate(
                key,
                _ => new ProcessorUsageEntry
                {
                    PropertyName = propertyName,
                    PropertyType = typeName,
                    Processor = processorName,
                    HitCount = 1,
                    LastSeen = DateTime.UtcNow
                },
                (_, existing) =>
                {
                    existing.HitCount++;
                    existing.LastSeen = DateTime.UtcNow;
                    return existing;
                });

            Interlocked.Increment(ref this.totalProcessed);
        }

        /// <summary>
        /// Gets the complete usage report.
        /// </summary>
        public ProcessorUsageReport GetReport()
        {
            return new ProcessorUsageReport
            {
                Environment = this.isEnabled ? "Development" : "Production",
                GeneratedAt = DateTime.UtcNow,
                RegisteredProcessors = this.registeredProcessors ?? [],
                PropertyUsage = this.usageStatistics?.Values
                    .OrderBy(u => u.PropertyName)
                    .ThenByDescending(u => u.HitCount)
                    .ToList() ?? [],
                Summary = new ProcessorUsageSummary
                {
                    TotalProcessed = this.totalProcessed,
                    UniqueProperties = this.usageStatistics?.Count ?? 0
                }
            };
        }

        /// <summary>
        /// Clears all runtime statistics. No-op in non-Development environments.
        /// </summary>
        public void ClearStatistics()
        {
            this.usageStatistics?.Clear();
            Interlocked.Exchange(ref this.totalProcessed, 0);
        }

        private static List<ProcessorRegistryEntry> BuildRegistry(IEnumerable<IValueProcessor> processors)
        {
            var registry = new List<ProcessorRegistryEntry>();
            int priority = 1;

            foreach (var processor in processors)
            {
                var processorType = processor.GetType();
                registry.Add(new ProcessorRegistryEntry
                {
                    Priority = priority++,
                    Processor = processorType.Name,
                    Handles = GetHandledTypes(processorType)
                });
            }

            return registry;
        }

        private static string GetHandledTypes(Type processorType)
        {
            // Map processor names to their handled types
            return processorType.Name switch
            {
                "BlockListValueProcessor" => "BlockListModel",
                "RichTextValueProcessor" => "RichTextValue",
                "TypedElementProcessor" => "PublishedElementModel",
                "MediaValueProcessor" => "MediaWithCrops",
                "TypedContentProcessor" => "IPublishedContent",
                "LinkValueProcessor" => "Link",
                "ProjectTypeProcessor" => "Project assembly types",
                "DefaultValueProcessor" => "Primitives & fallback",
                _ => "Unknown"
            };
        }

        private static string GetFriendlyTypeName(Type type)
        {
            if (!type.IsGenericType)
            {
                return type.Name;
            }

            var genericTypeName = type.Name[..type.Name.IndexOf('`')];
            var genericArgs = string.Join(", ", type.GetGenericArguments().Select(GetFriendlyTypeName));
            return $"{genericTypeName}<{genericArgs}>";
        }
    }
}
