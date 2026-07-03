using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Ph.BasePackage.Resolvers
{
    /// <summary>
    /// Custom JSON type info resolver that only includes properties decorated with <see cref="JsonPropertyNameAttribute"/>.
    /// </summary>
    public sealed class OnlyJsonPropertyNameResolver : DefaultJsonTypeInfoResolver
    {
        public override JsonTypeInfo GetTypeInfo(Type type, JsonSerializerOptions options)
        {
            var typeInfo = base.GetTypeInfo(type, options);

            if (typeInfo.Kind == JsonTypeInfoKind.Object)
            {
                var toRemove = typeInfo.Properties
                    .Where(p =>
                        p.AttributeProvider?
                            .GetCustomAttributes(typeof(JsonPropertyNameAttribute), inherit: true)
                            .Length != 0 != true)
                    .ToList();

                foreach (var prop in toRemove)
                {
                    typeInfo.Properties.Remove(prop);
                }
            }

            return typeInfo;
        }
    }
}
