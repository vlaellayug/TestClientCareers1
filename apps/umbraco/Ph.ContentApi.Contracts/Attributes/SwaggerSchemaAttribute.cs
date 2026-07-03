namespace Ph.ContentApi.Contracts.Attributes
{
    /// <summary>
    /// Marks a class for inclusion in Swagger/OpenAPI schema generation.
    /// Classes decorated with this attribute will be automatically discovered by
    /// the Content API Swagger document filter and included in the API documentation
    /// with full property information, required fields, and type definitions.
    ///
    /// This attribute does NOT affect runtime serialization. Runtime processing is handled
    /// by the Content API project type processor, which processes classes
    /// based on assembly membership (Ph.Modules or Ph.BasePackage), not this attribute.
    ///
    /// <para><strong>When to use:</strong></para>
    /// <list type="bullet">
    /// <item>API response models that clients need to understand</item>
    /// <item>Data transfer objects used in API endpoints</item>
    /// <item>Complex types referenced by other schema-documented classes</item>
    /// <item>Classes that need to appear in Swagger documentation</item>
    /// </list>
    ///
    /// <para><strong>When NOT to use:</strong></para>
    /// <list type="bullet">
    /// <item>Block types (inherit from BlockBase) - automatically included in schema</item>
    /// <item>Element types (inherit from ElementBase) - automatically included in schema</item>
    /// <item>Internal/private classes not exposed in APIs</item>
    /// <item>Classes only used server-side without client interaction</item>
    /// <item>Simple primitive wrappers or utility classes</item>
    /// </list>
    /// </summary>
    /// <example>
    /// <code>
    /// [SwaggerSchema]
    /// public class RichTextValue
    /// {
    ///     public string Markup { get; set; } = string.Empty;
    ///     public IEnumerable&lt;ApiBlockItem&gt; Blocks { get; set; } = [];
    /// }
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Class)]
    public class SwaggerSchemaAttribute : Attribute
    {
    }
}
