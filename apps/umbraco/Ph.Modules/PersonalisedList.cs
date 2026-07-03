namespace Ph.Modules
{
    /// <summary>
    /// Represents a listing that can be personalised
    /// </summary>
    /// <typeparam name="T">The type</typeparam>
    public class PersonalisedList<T>
    {
        /// <summary>
        /// The listing
        /// </summary>
        public List<T> Listing { get; set; } = [];

        /// <summary>
        /// Get whether the list was personalised
        /// </summary>
        public bool IsPersonalised { get; set; }
    }
}
