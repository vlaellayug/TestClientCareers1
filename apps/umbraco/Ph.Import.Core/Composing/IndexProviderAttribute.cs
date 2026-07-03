namespace Ph.Import.Core.Composing
{
    /// <summary>
    /// Used to decorate a class as an index provider.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class IndexProviderAttribute : Attribute
    {
        /// <summary>
        /// The enum value representing the index provider.
        /// </summary>
        public IndexProviderType Provider { get; }

        /// <summary>
        /// Sets the index provider type.
        /// </summary>
        /// <param name="provider">The index provider type.</param>
        public IndexProviderAttribute(IndexProviderType provider)
        {
            Provider = provider;
        }
    }
}
