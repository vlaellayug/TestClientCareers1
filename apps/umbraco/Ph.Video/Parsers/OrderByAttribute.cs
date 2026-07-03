namespace Ph.Video.Parsers
{
    /// <summary>
    /// Customer attribute that can be added to a parser to define the order they are checked in. Lowest first.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class OrderByAttribute : Attribute
    {
        /// <summary>
        /// Defines the order parsers are checked in
        /// </summary>
        /// <param name="order">The order number. Lowest checked first.</param>
        public OrderByAttribute(int order)
        {
            this.Order = order;
        }

        /// <summary>
        /// Gets the order number
        /// </summary>
        public int Order { get; private set; }
    }
}
