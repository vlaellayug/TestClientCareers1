using System.Reflection;
using Ph.ContentApi.Processing.Diagnostics;

namespace Ph.ContentApi.Processing
{
    /// <summary>
    /// Pipeline for processing property values through a chain of value processors.
    /// </summary>
    public class PropertySerializationPipeline : IValueProcessorContext
    {
        private readonly IEnumerable<IValueProcessor> processors;
        private readonly ProcessorUsageTracker? usageTracker;

        public PropertySerializationPipeline(IEnumerable<IValueProcessor> processors, ProcessorUsageTracker? usageTracker = null)
        {
            this.processors = processors;
            this.usageTracker = usageTracker;
        }

        /// <inheritdoc />
        public async Task<object?> ProcessValueAsync(object? value, PropertyInfo? propertyInfo = null)
        {
            if (value == null) return null;

            foreach (var processor in this.processors)
            {
                if (processor.CanHandle(value))
                {
                    this.usageTracker?.RecordUsage(propertyInfo?.Name, value.GetType(), processor.GetType().Name);
                    return await processor.ProcessAsync(value, this, propertyInfo);
                }
            }

            return null;
        }
    }
}