namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Attribute to mark a model property as being "serialisable" to <see cref="MultipartFormDataContent"/>
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true)]
    public class PostBodyAttribute : Attribute
    {
        /// <summary>
        /// Instantiates with no name
        /// </summary>
        public PostBodyAttribute()
        {
            Name = string.Empty;
        }

        /// <summary>
        /// Instantiates the attribute with the property name
        /// </summary>
        /// <param name="name">The name</param>
        public PostBodyAttribute(string name)
        {
            Name = name;
        }

        /// <summary>
        /// Gets or sets the property name
        /// </summary>
        public virtual string Name { get; set; }
    }
}