namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents a custom attribute
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class BlockListAliasAttribute : Attribute
    {
        /// <summary>
        /// Instantiates the attribute with the element property alias
        /// </summary>
        /// <param name="alias">The element property alias</param>
        public BlockListAliasAttribute(string alias)
        {
            this.Alias = alias ?? throw new ArgumentNullException(nameof(alias));
        }

        /// <summary>
        /// Gets the element alias to be used in Block List in Umbraco
        /// </summary>
        public virtual string Alias { get; set; }
    }
}
