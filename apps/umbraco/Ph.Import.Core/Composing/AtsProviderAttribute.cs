namespace Ph.Import.Core.Composing
{
    /// <summary>
    /// Used to decorate a class as an ATS provider
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class AtsProviderAttribute : Attribute
    {
        /// <summary>
        /// The name in config (“Ph:Import:AtsProvider”).
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Sets the name of the ATS provider
        /// </summary>
        /// <param name="name">The ATS provider name</param>
        public AtsProviderAttribute(string name) => Name = name;
    }
}
