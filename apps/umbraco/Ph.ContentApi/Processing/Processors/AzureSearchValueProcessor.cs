using System.Reflection;
using Ph.Jobs.Contracts;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Processes types from the Ph.Azure.Search assembly (JobLocation, JobTeam, etc.).
    /// Returns the objects as-is, allowing the JSON serializer to handle them directly
    /// with their configured JsonConverter attributes (e.g., MicrosoftSpatialGeoJsonConverter).
    /// </summary>
    public class AzureSearchValueProcessor : BaseValueProcessor
    {
        private static readonly Assembly AzureSearchAssembly = typeof(AzureJobLocation).Assembly;

        protected override bool CanHandleSingleValue(object value, Type valueType)
        {
            return valueType.Assembly == AzureSearchAssembly;
        }

        protected override Task<object?> ProcessSingleValueAsync(
            object value,
            IValueProcessorContext context,
            PropertyInfo? propertyInfo)
        {
            // Return the object as-is - let the JSON serializer handle it
            // This preserves JsonConverter attributes like MicrosoftSpatialGeoJsonConverter
            return Task.FromResult<object?>(value);
        }
    }
}
