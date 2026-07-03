namespace Ph.Examine.Searcher
{
    /// <summary>
    /// Represents a field in the Examine index that will be searched.
    /// </summary>
    public interface ISearchField
    {
        /// <summary>
        /// Gets the field name to be searched in the Examine index.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets the optional boost value applied. Higher values boost the score of matches against this field.
        /// </summary>
        float? Boost { get; }

        /// <summary>
        /// Gets the optional "fuzziness" of how matches should be applied when searching this field. The higher the number, the more similar the match must be, with lower numbers making matching more fuzzy.
        /// </summary>
        float? Fuzziness { get; }

        /// <summary>
        /// Gets whether to force this field to be searched as an invariant field (without culture) even when a culture is set. Default is false.
        /// </summary>
        bool Invariant { get; }

        /// <summary>
        /// Gets a string representation of the field name.
        /// </summary>
        string ToString();

        /// <summary>
        /// Gets the term modifiers (ie. boost and fuzzines) as a Lucene formatted raw query string.
        /// </summary>
        string ToTermModifier();
    }
}